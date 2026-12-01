namespace Element.Domain.Bpm;

/// <summary>One tile of the level, as far as BPM needs it.</summary>
internal readonly struct TileTiming
{
  public TileTiming(double angleLength, bool isMidSpin, float speed, double entryTime)
  {
    AngleLength = angleLength;
    IsMidSpin = isMidSpin;
    Speed = speed;
    EntryTime = entryTime;
  }

  /// <summary>How far the planet turns on this tile, in radians.</summary>
  public double AngleLength { get; }

  public bool IsMidSpin { get; }

  /// <summary>The planets' speed on this tile, as the game keeps it.</summary>
  public float Speed { get; }

  /// <summary>When the planet lands on this tile, in seconds of the song at pitch 1.</summary>
  public double EntryTime { get; }
}
