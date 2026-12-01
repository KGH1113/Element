using System;
using Element.Domain.Bpm;

namespace Element.Tests.Domain.Bpm;

/// <summary>A level of tiles at one BPM, written as the degrees each tile turns (0 for a mid-spin).</summary>
internal sealed class BpmTiles : ITileTimings
{
  public const double MidSpin = -1d;

  private readonly TileTiming[] _tiles;

  public BpmTiles(double bpm, params double[] degrees)
  {
    _tiles = new TileTiming[degrees.Length];
    double entryTime = 0d;
    for (int i = 0; i < degrees.Length; i++)
    {
      bool midSpin = degrees[i] == MidSpin;
      double angle = midSpin ? 0d : Radians(degrees[i]);
      _tiles[i] = new TileTiming(angle, midSpin, 1f, entryTime);
      entryTime += angle / Math.PI * 60d / bpm;
    }
  }

  public int Count => _tiles.Length;

  public TileTiming this[int index] => _tiles[index];

  /// <summary>The game's 90° is not exactly a quarter of a turn; written 90 here, it is the game's.</summary>
  private static double Radians(double degrees) =>
    degrees == 90d ? PseudoChordDetector.QuarterTurn : degrees * Math.PI / 180d;

  public BpmReading ReadingAt(int tile, double bpm) =>
    new(tile, bpm, 1d, 1d, _tiles[tile].EntryTime, tile + 1 < _tiles.Length ? _tiles[tile + 1].EntryTime : null, this);
}
