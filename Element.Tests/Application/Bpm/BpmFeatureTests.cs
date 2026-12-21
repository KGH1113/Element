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
