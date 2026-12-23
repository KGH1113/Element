namespace Element.Domain.Attempts;

/// <summary>A play that just started.</summary>
internal readonly struct AttemptRun
{
  public AttemptRun(MapId map, AttemptKey key, bool isCounted, float progressAtStart = 0f)
  {
    Map = map;
    Key = key;
    IsCounted = isCounted;
    ProgressAtStart = progressAtStart;
  }

  public MapId Map { get; }
  public AttemptKey Key { get; }

  /// <summary>
  /// False with autoplay or no-fail on, or when another mod's rule skips the play:
  /// it shows the counts and the best but changes neither.
  /// </summary>
  public bool IsCounted { get; }

  /// <summary>The progress the game shows on the start tile, 0 to 1.</summary>
  public float ProgressAtStart { get; }

  /// <summary>The same play, kept out of the count.</summary>
  public AttemptRun Uncounted() => new(Map, Key, false, ProgressAtStart);
}
