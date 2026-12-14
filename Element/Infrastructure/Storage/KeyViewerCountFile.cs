using System;
using System.Collections.Generic;
using System.IO;
using Element.Application.KeyViewer;
using Newtonsoft.Json;

namespace Element.Infrastructure.Storage;

/// <summary>Save press totals beside Settings.xml every 30 seconds and on exit.</summary>
internal sealed class KeyViewerCountFile : IDisposable
{
  private readonly string _path;
  private readonly System.Threading.Timer _timer;
  private readonly object _writer = new();
  private readonly Action<string, Exception> _error;
  private long _saved;

  public KeyViewerCountFile(string directory, Action<string, Exception> error)
  {
    _path = Path.Combine(directory, "KeyViewerCounts.json");
    _error = error;
    try
    {
      if (File.Exists(_path))
        Counts = new KeyViewerCounts(
          JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, int>>>(File.ReadAllText(_path))
        );
    }
    catch (Exception ex)
    {
      _error("Read key viewer counts", ex);
    }
    Counts ??= new KeyViewerCounts();
    _timer = new System.Threading.Timer(_ => Save(), null, 30000, 30000);
  }

  public KeyViewerCounts Counts { get; }

  private void Save()
  {
    lock (_writer)
    {
      var snapshot = Counts.ChangesSince(_saved, out long version);
      if (snapshot == null)
        return;
      try
      {
        string temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonConvert.SerializeObject(snapshot));
        if (File.Exists(_path))
          File.Replace(temporary, _path, null);
        else
          File.Move(temporary, _path);
        _saved = version;
      }
      catch (Exception ex)
      {
        _error("Save key viewer counts", ex);
      }
    }
  }

  public void Dispose()
  {
    _timer.Dispose();
    Save();
  }
}
