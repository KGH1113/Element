using Element.Domain.Bpm;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.Bpm;

/// <summary>Current BPM and KPS read pseudo chords and streams as JipperResourcePack does.</summary>
internal static class PseudoChordTests
{
  private const double Tolerance = 0.000001;

  [Suite("current BPM is the tile the planet is on, to the next one")]
  public static void CurrentBpmIsTheTileThePlanetIsOn()
  {
    BpmTiles tiles = new(150d, 180d, 45d, 180d);

    BpmSnapshot snapshot = BpmCalculator.Calculate(tiles.ReadingAt(1, 150d), out int heldThrough);

    Equal(150d, snapshot.TileBpm, Tolerance);
    Equal(600d, snapshot.CurrentBpm, Tolerance);
    Equal(10d, snapshot.KeysPerSecond, Tolerance);
    Equal(-1, heldThrough);
  }

  [Suite("a short tile and the one after it are one pseudo chord")]
  public static void AShortTileAndTheOneAfterItAreOneChord()
  {
    BpmTiles tiles = new(300d, 180d, 15d, 165d, 180d, 180d);

    BpmSnapshot snapshot = BpmCalculator.Calculate(tiles.ReadingAt(1, 300d), out int heldThrough);

    Equal(300d, snapshot.CurrentBpm, Tolerance);
    Equal(10d, snapshot.KeysPerSecond, Tolerance);
    Equal(2, heldThrough);
  }

  [Suite("below 200 BPM nothing is a pseudo chord")]
  public static void Below200BpmNothingIsAChord()
  {
    BpmTiles tiles = new(150d, 180d, 15d, 165d, 180d);

    BpmSnapshot snapshot = BpmCalculator.Calculate(tiles.ReadingAt(1, 150d), out int heldThrough);

    Equal(1800d, snapshot.CurrentBpm, Tolerance);
    Equal(30d, snapshot.KeysPerSecond, Tolerance);
    Equal(-1, heldThrough);
  }

  [Suite("a mid-spin inside a pseudo chord is not a key")]
  public static void AMidSpinInsideAChordIsNotAKey()
  {
    BpmTiles tiles = new(300d, 180d, 15d, BpmTiles.MidSpin, 165d, 180d);

    PseudoChord chord = PseudoChordDetector.Detect(tiles, 1, 300d, 1d);

    Check(chord.IsChord, "the short tile and the one after the mid-spin should be a chord");
    Equal(2, chord.Keys);
    Equal(3, chord.HeldThrough);
  }

  [Suite("a pseudo chord on the last tiles counts one beat after the last")]
  public static void AChordOnTheLastTiles()
  {
    BpmTiles tiles = new(300d, 180d, 15d, 165d);

    PseudoChord chord = PseudoChordDetector.Detect(tiles, 1, 300d, 1d);

    Equal(2, chord.Keys);
    Equal(60d / (15d / 180d * 0.2d + 0.2d), chord.Bpm, Tolerance);
  }

  [Suite("a run of equally short tiles is a stream, held to its end")]
  public static void ARunOfEquallyShortTilesIsAStream()
  {
    BpmTiles tiles = new(300d, 180d, 15d, 15d, 15d, 15d, 180d, 180d);

    BpmSnapshot snapshot = BpmCalculator.Calculate(tiles.ReadingAt(1, 300d), out int heldThrough);

    Equal(3600d, snapshot.CurrentBpm, Tolerance);
    Equal(60d, snapshot.KeysPerSecond, Tolerance);
    Equal(4, heldThrough);
  }

  [Suite("from 600 BPM a 90 degree tile starts a pseudo chord, three in a row do not")]
  public static void From600BpmA90DegreeTileStartsAChord()
  {
    BpmTiles single = new(600d, 180d, 90d, 180d, 180d);
    PseudoChord chord = PseudoChordDetector.Detect(single, 1, 600d, 1d);
    Check(chord.IsChord, "a 90 degree tile and the one after it should be a chord at 600 BPM");
    Equal(2, chord.Keys);

    BpmTiles row = new(600d, 180d, 90d, 90d, 90d, 180d);
    Check(!PseudoChordDetector.Detect(row, 1, 600d, 1d).IsChord, "three 90 degree tiles should be a stream");

    Check(
      !PseudoChordDetector.Detect(single, 1, 599d, 1d).IsChord,
      "below 600 BPM a 90 degree tile should stand alone"
    );
  }

  [Suite("pitch speeds up a pseudo chord's BPM")]
  public static void PitchSpeedsUpAChord()
  {
    BpmTiles tiles = new(300d, 180d, 15d, 165d, 180d);

    PseudoChord chord = PseudoChordDetector.Detect(tiles, 1, 300d, 1.5d);

    Equal(450d, chord.Bpm, Tolerance);
  }
}
