using System.Collections.Generic;
using Element.Application.Bpm;
using Element.Application.Overlay;
using Element.Domain.Bpm;
using Element.Tests.Domain.Bpm;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Application.Bpm;

/// <summary>BPM values hold through a pseudo chord or a stream, as JipperResourcePack's do.</summary>
internal static class BpmFeatureTests
{
  [Suite("BPM values stay through a pseudo chord, then follow the next tile")]
  public static void ValuesStayThroughAPseudoChord()
  {
    BpmTiles tiles = new(300d, 180d, 15d, 165d, 180d, 180d);
    Source source = new();
    View view = new();
    BpmFeature feature = new(source, view);

    source.Reading = tiles.ReadingAt(0, 300d);
    feature.Show();
    source.Reading = tiles.ReadingAt(1, 300d);
    feature.Refresh();
    source.Reading = tiles.ReadingAt(2, 300d);
    feature.Refresh();
    Equal(2, view.Rendered.Count);
    Equal(10d, view.Rendered[1].KeysPerSecond, 0.000001);

    source.Reading = tiles.ReadingAt(3, 300d);
    feature.Refresh();
    Equal(3, view.Rendered.Count);
    Equal(5d, view.Rendered[2].KeysPerSecond, 0.000001);
  }

  [Suite("going back to an earlier tile lets go of what BPM held")]
  public static void GoingBackLetsGoOfWhatWasHeld()
  {
    BpmTiles tiles = new(300d, 180d, 15d, 15d, 15d, 15d, 180d, 180d);
    Source source = new();
    View view = new();
    BpmFeature feature = new(source, view);

    source.Reading = tiles.ReadingAt(1, 300d);
    feature.Show();
    source.Reading = tiles.ReadingAt(2, 300d);
    feature.Refresh();
    Equal(1, view.Rendered.Count);

    source.Reading = tiles.ReadingAt(0, 300d);
    feature.Refresh();
    source.Reading = tiles.ReadingAt(1, 300d);
    feature.Refresh();
    Equal(3, view.Rendered.Count);
  }

  [Suite("BPM and KPS follow the tile landed on while the game still calls the one before current")]
  public static void ValuesFollowTheLandedTile()
  {
    BpmTiles tiles = new(300d, 180d, 90d, 180d, 15d, 165d, 180d, 180d);
    // As in a replay or a render: the game's current tile never catches up during the hit.
    Source source = new() { Reading = tiles.ReadingAt(0, 300d) };
    View view = new();
    BpmFeature feature = new(source, view);
    feature.Show();
    Equal(300d, view.Rendered[0].CurrentBpm, 0.000001);

    feature.Refresh(tiles.ReadingAt(1, 300d));
    Equal(2, view.Rendered.Count);
    Equal(300d, view.Rendered[1].TileBpm, 0.000001);
    Equal(600d, view.Rendered[1].CurrentBpm, 0.0001);
    Equal(10d, view.Rendered[1].KeysPerSecond, 0.0001);

    // A speed change shows in the tile's BPM too.
    feature.Refresh(tiles.ReadingAt(2, 150d));
    Equal(150d, view.Rendered[2].TileBpm, 0.000001);

    // The pseudo chord on tiles 3 and 4 holds its values through its last key, then lets go.
    feature.Refresh(tiles.ReadingAt(3, 300d));
    Equal(4, view.Rendered.Count);
    Equal(10d, view.Rendered[3].KeysPerSecond, 0.000001);
    feature.Refresh(tiles.ReadingAt(4, 300d));
    Equal(4, view.Rendered.Count);
    feature.Refresh(tiles.ReadingAt(5, 300d));
    Equal(5, view.Rendered.Count);
    Equal(5d, view.Rendered[4].KeysPerSecond, 0.000001);
  }

  [Suite("a landing that says nothing leaves BPM as it was")]
  public static void AnInvalidLandingChangesNothing()
  {
    BpmTiles tiles = new(300d, 180d, 180d);
    View view = new();
    BpmFeature feature = new(new Source { Reading = tiles.ReadingAt(0, 300d) }, view);
    feature.Show();

    feature.Refresh(default(BpmReading));
    Equal(1, view.Rendered.Count);
  }

  private sealed class Source : IBpmSource
  {
    public BpmReading Reading { get; set; }

    public BpmReading Read() => Reading;
  }

  private sealed class View : IOverlayView<BpmSnapshot>
  {
    public List<BpmSnapshot> Rendered { get; } = new();

    public void Show() { }

    public void Hide() { }

    public void Render(BpmSnapshot snapshot) => Rendered.Add(snapshot);

    public void Dispose() { }
  }
}
