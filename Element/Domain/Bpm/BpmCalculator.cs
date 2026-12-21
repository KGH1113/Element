namespace Element.Domain.Bpm;

internal static class BpmCalculator
{
  /// <param name="heldThrough">
  /// The last tile the values should stay through (a pseudo chord or a stream starts
  /// here); -1 for none.
  /// </param>
  public static BpmSnapshot Calculate(in BpmReading reading, out int heldThrough)
  {
    heldThrough = -1;
    double tileBpm = reading.BaseBpm * reading.Pitch * reading.PlanetSpeed;
    if (!IsFinite(tileBpm))
      return BpmSnapshot.Empty;

    PseudoChord chord =
      reading.Tiles == null
        ? PseudoChord.None
        : PseudoChordDetector.Detect(reading.Tiles, reading.TileIndex, tileBpm, reading.Pitch);

    double currentBpm;
    double keysPerSecond;
    if (chord.IsChord)
    {
      currentBpm = chord.Bpm;
      keysPerSecond = chord.Bpm / 60d * chord.Keys;
    }
    else
    {
      currentBpm = tileBpm;
      if (reading.NextEntryTime.HasValue)
      {
        double duration = reading.NextEntryTime.Value - reading.EntryTime;
        if (duration > 0d)
          currentBpm = 60d / duration * reading.Pitch;
      }
      keysPerSecond = currentBpm / 60d;
    }

    if (!IsFinite(currentBpm) || !IsFinite(keysPerSecond))
      return BpmSnapshot.Empty;

    heldThrough = chord.HeldThrough;
    return new BpmSnapshot(tileBpm, currentBpm, keysPerSecond);
  }

  private static bool IsFinite(double value)
  {
    return !double.IsNaN(value) && !double.IsInfinity(value);
  }
}
