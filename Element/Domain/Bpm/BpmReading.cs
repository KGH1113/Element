namespace Element.Domain.Bpm;

/// <summary>What the game says about the tile the planet is on.</summary>
internal readonly struct BpmReading
{
  public BpmReading(
    int tileIndex,
    double baseBpm,
    double pitch,
    double planetSpeed,
    double entryTime,
    double? nextEntryTime,
    ITileTimings tiles
  )
  {
    IsValid = true;
    TileIndex = tileIndex;
    BaseBpm = baseBpm;
    Pitch = pitch;
    PlanetSpeed = planetSpeed;
    EntryTime = entryTime;
    NextEntryTime = nextEntryTime;
    Tiles = tiles;
  }

  public bool IsValid { get; }
  public int TileIndex { get; }
  public double BaseBpm { get; }
  public double Pitch { get; }
  public double PlanetSpeed { get; }

  /// <summary>When the planet landed on this tile, in seconds of the song at pitch 1.</summary>
  public double EntryTime { get; }

  /// <summary>When it lands on the next tile; null on the last one.</summary>
  public double? NextEntryTime { get; }

  /// <summary>The level's tiles; null where pseudo chords are not looked for.</summary>
  public ITileTimings Tiles { get; }
}
