using Element.Application.Overlay;
using Element.Domain.Bpm;

namespace Element.Application.Bpm;

internal sealed class BpmFeature : IOverlayFeature
{
  private readonly IBpmSource _reader;
  private readonly IOverlayView<BpmSnapshot> _view;

  // Through this tile the values stay as a pseudo chord's or a stream's first tile showed them.
  private int _heldThrough = -1;
  private int _lastTile = -1;

  public BpmFeature(IBpmSource reader, IOverlayView<BpmSnapshot> view)
  {
    _reader = reader;
    _view = view;
  }

  public void Show()
  {
    _view.Show();
    _heldThrough = -1;
    Refresh();
  }

  public void Hide()
  {
    _view.Hide();
  }

  public void Refresh() => Refresh(_reader.Read());

  /// <summary>Follows the tile of <paramref name="reading"/>, which the game may not call current yet.</summary>
  public void Refresh(in BpmReading reading)
  {
    if (!reading.IsValid)
      return;

    // A restart or a checkpoint goes back: nothing ahead is held any more.
    if (reading.TileIndex < _lastTile)
      _heldThrough = -1;
    _lastTile = reading.TileIndex;
    if (reading.TileIndex <= _heldThrough)
      return;

    BpmSnapshot snapshot = BpmCalculator.Calculate(reading, out int heldThrough);
    if (!snapshot.IsValid)
      return;

    _heldThrough = heldThrough;
    _view.Render(snapshot);
  }

  public void Dispose()
  {
    _view.Dispose();
  }
}
