using System;
using System.IO;
using System.Threading;
using Element.Updates;

namespace Element.Infrastructure.Storage;

/// <summary>
/// One book of play records in a file at the mod root, which updates leave alone.
/// The book is encoded on the caller's thread and written on a worker, so a
/// slow disk never stalls the game; back-to-back saves write only the latest.
/// </summary>
internal sealed class RecordFile<TBook>
  where TBook : class, new()
{
  private static readonly TimeSpan FlushTimeout = TimeSpan.FromSeconds(3);

  private readonly string _path;
  private readonly string _name;
  private readonly Func<TBook, byte[]> _encode;
  private readonly Func<byte[], TBook> _decode;
  private readonly RecordFileWords _words;
  private readonly Action<string, Exception> _logError;
  private readonly Action<string> _logWarning;
  private readonly object _gate = new();
  private byte[] _pending;
  private bool _writing;
  private bool _readOnly;

  public RecordFile(
    string path,
    Func<TBook, byte[]> encode,
    Func<byte[], TBook> decode,
    RecordFileWords words,
    Action<string, Exception> logError,
    Action<string> logWarning
  )
  {
    _path = path;
    _name = Path.GetFileName(path);
    _encode = encode;
    _decode = decode;
    _words = words;
    _logError = logError ?? ((_, _) => { });
    _logWarning = logWarning ?? (_ => { });
  }

  public TBook Load()
  {
    if (!File.Exists(_path))
      return new TBook();
    try
    {
      return _decode(File.ReadAllBytes(_path));
    }
    catch (Exception exception)
    {
      string kept = SetAside();
      _logError(
        kept != null
          ? _name + " could not be read, so " + _words.StartsOver + ". The old file is kept as " + kept
          : _name + " could not be read or copied aside, so " + _words.NotSaved + " until the game restarts",
        exception
      );
      return new TBook();
    }
  }

  public void Save(TBook book)
  {
    if (_readOnly)
      return;
    byte[] data = _encode(book);
    lock (_gate)
    {
      _pending = data;
      if (_writing)
        return;
      _writing = true;
    }
    ThreadPool.QueueUserWorkItem(_ => WritePending());
  }

  public void Flush()
  {
    DateTime deadline = DateTime.UtcNow + FlushTimeout;
    lock (_gate)
    {
      while (_writing)
      {
        TimeSpan left = deadline - DateTime.UtcNow;
        if (left <= TimeSpan.Zero || !Monitor.Wait(_gate, left))
        {
          _logWarning(_words.LateSave);
          return;
        }
      }
    }
  }

  private void WritePending()
  {
    while (true)
    {
      byte[] data;
      lock (_gate)
      {
        data = _pending;
        _pending = null;
        if (data == null)
        {
          _writing = false;
          Monitor.PulseAll(_gate);
          return;
        }
      }
      try
      {
        AtomicFile.WriteAllBytes(_path, data);
      }
      catch (Exception exception)
      {
        _logError("Save " + _name, exception);
      }
    }
  }

  // Keeps an unreadable file so the next save cannot overwrite the old records;
  // without a copy, saving stays off.
  private string SetAside()
  {
    string kept = _path + ".broken";
    try
    {
      File.Copy(_path, kept, true);
      return Path.GetFileName(kept);
    }
    catch (Exception)
    {
      _readOnly = true;
      return null;
    }
  }
}
