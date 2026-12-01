using System;

namespace Element.Domain.Bpm;

/// <summary>
/// Finds pseudo chords the way JipperResourcePack's BPM does (its CheckPseudo), so
/// the same tiles read the same. From 200 BPM, the current tile and the ones after
/// it are one chord until together they turn past 30° (60° from 400 BPM); the tile
/// that passes it is the chord's last key. From 600 BPM a first tile of 90° does not
/// end it alone. A run of equally short tiles at one speed is a stream, not a chord,
/// and so is a row of three 90° tiles.
/// </summary>
internal static class PseudoChordDetector
{
  private const double MinimumBpm = 200d;
  private const double WideBpm = 400d;
  private const double QuarterTurnBpm = 600d;
  private const double NarrowAngle = 0.5236;
  private const double WideAngle = 1.0472;
  private const double Tolerance = 0.00000000000001;

  /// <summary>A 90° tile's angle as JipperResourcePack compares it.</summary>
  public const double QuarterTurn = 1.57079642638564;

  public static PseudoChord Detect(ITileTimings tiles, int current, double tileBpm, double pitch)
  {
    int count = tiles.Count;
    if (tileBpm < MinimumBpm || current < 0 || current >= count)
      return PseudoChord.None;

    double maxAngle = tileBpm < WideBpm ? NarrowAngle : WideAngle;
    double turned = 0d;
    int last = current;
    int midSpins = 0;
    while (last + 1 < count)
    {
      TileTiming tile = tiles[last];
      if (tile.IsMidSpin)
      {
        last++;
        midSpins++;
        continue;
      }

      double angle = tile.AngleLength;
      turned += angle;
      if (turned > maxAngle && (tileBpm < QuarterTurnBpm || turned - angle > Tolerance || !IsQuarterTurn(angle)))
      {
        double previous = last > 0 ? tiles[last - 1].AngleLength : 0d;
        if (angle < maxAngle && Math.Abs(angle - previous) < Tolerance)
          return PseudoChord.Run(EndOfRun(tiles, last));
        break;
      }
      last++;
    }

    // JipperResourcePack then also counts 90° tiles backwards, but that count
    // never changes its answer, so only the forward one is kept.
    if (IsQuarterTurn(tiles[current].AngleLength) && QuarterTurnsAhead(tiles, current) >= 3)
      return PseudoChord.None;

    int keys = last - current + 1 - midSpins;
    if (keys <= 1)
      return PseudoChord.None;

    double seconds =
      last + 1 < count
        ? tiles[last + 1].EntryTime - tiles[current].EntryTime
        : tiles[last].EntryTime - tiles[current].EntryTime + 60d / tileBpm;
    return PseudoChord.Chord(keys, 60d / seconds * pitch, last);
  }

  private static int EndOfRun(ITileTimings tiles, int first)
  {
    float speed = tiles[first].Speed;
    int next = first;
    do
    {
      next++;
    } while (
      next < tiles.Count
      && Math.Abs(tiles[next].AngleLength - tiles[next - 1].AngleLength) < Tolerance
      && Math.Abs(speed - tiles[next].Speed) < Tolerance
    );
    return next - 1;
  }

  private static int QuarterTurnsAhead(ITileTimings tiles, int current)
  {
    int count = tiles.Count;
    int index = tiles[current].IsMidSpin ? current + 1 : current;
    int quarterTurns = 0;
    while (quarterTurns < 3 && index < count && IsQuarterTurn(tiles[index].AngleLength))
    {
      quarterTurns++;
      index++;
      if (index < count && tiles[index].IsMidSpin)
        index++;
    }
    return quarterTurns;
  }

  private static bool IsQuarterTurn(double angle) => Math.Abs(angle - QuarterTurn) < Tolerance;
}
