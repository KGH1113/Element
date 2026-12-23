namespace Element.Infrastructure.Storage;

/// <summary>What the log says when a record file has trouble, each as the end or the whole of a sentence.</summary>
internal readonly struct RecordFileWords
{
  /// <param name="startsOver">After "X could not be read, so": "attempts count from zero".</param>
  /// <param name="notSaved">After "X could not be read or copied aside, so": "attempts are not saved".</param>
  /// <param name="lateSave">The whole warning for a save still running when the mod stopped.</param>
  public RecordFileWords(string startsOver, string notSaved, string lateSave)
  {
    StartsOver = startsOver;
    NotSaved = notSaved;
    LateSave = lateSave;
  }

  public string StartsOver { get; }
  public string NotSaved { get; }
  public string LateSave { get; }
}
