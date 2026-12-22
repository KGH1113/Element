using System;
using System.IO;
using Element.Application.Attempts;
using Element.Domain.Attempts;

namespace Element.Infrastructure.Storage;

/// <summary>Keeps attempts in Attempts.dat (<see cref="RecordFile{TBook}"/>).</summary>
internal sealed class AttemptFileStore : IAttemptStore
{
  public const string FileName = "Attempts.dat";

  private readonly RecordFile<AttemptBook> _file;

  public AttemptFileStore(string directory, Action<string, Exception> logError, Action<string> logWarning)
  {
    _file = new RecordFile<AttemptBook>(
      Path.Combine(directory, FileName),
      AttemptBookCodec.Encode,
      AttemptBookCodec.Decode,
      new RecordFileWords(
        "attempts count from zero",
        "attempts are not saved",
        "Attempt counts were still saving when the mod stopped; the last play may not be counted."
      ),
      logError,
      logWarning
    );
  }

  public AttemptBook Load() => _file.Load();

  public void Save(AttemptBook book) => _file.Save(book);

  public void Flush() => _file.Flush();
}
