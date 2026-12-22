using System;
using System.IO;
using Element.Application.Attempts;
using Element.Domain.Attempts;

namespace Element.Infrastructure.Storage;

/// <summary>
/// Keeps best progress in Bests.dat (<see cref="RecordFile{TBook}"/>). Apart from Attempts.dat,
/// because an older Element sets a newer Attempts.dat aside and counts from zero.
/// </summary>
internal sealed class BestFileStore : IBestStore
{
  public const string FileName = "Bests.dat";

  private readonly RecordFile<BestBook> _file;

  public BestFileStore(string directory, Action<string, Exception> logError, Action<string> logWarning)
  {
    _file = new RecordFile<BestBook>(
      Path.Combine(directory, FileName),
      BestBookCodec.Encode,
      BestBookCodec.Decode,
      new RecordFileWords(
        "best progress starts over",
        "best progress is not saved",
        "Best progress was still saving when the mod stopped; the last record may not be kept."
      ),
      logError,
      logWarning
    );
  }

  public BestBook Load() => _file.Load();

  public void Save(BestBook book) => _file.Save(book);

  public void Flush() => _file.Flush();
}
