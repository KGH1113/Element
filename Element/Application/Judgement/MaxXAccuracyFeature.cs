using Element.Application.Overlay;

namespace Element.Application.Judgement;

internal sealed class MaxXAccuracyFeature : IOverlayFeature
{
  private readonly IMaxXAccuracySource _source;
  private readonly IOverlayView<float?> _view;

  // Known until the first move: the game puts the planet on a checkpoint only after the play started.
  private int? _startTile;

  public MaxXAccuracyFeature(IMaxXAccuracySource source, IOverlayView<float?> view)
  {
    _source = source;
    _view = view;
  }

  /// <summary>A play starts on this tile, shown or not.</summary>
  public void BeginRun(int startFloor) => _startTile = startFloor;

  /// <summary>A planet moved, shown or not: from here on the game knows the player's tile.</summary>
  public void LeaveStart() => _startTile = null;

  /// <summary>
  /// A judgment was made. One that moves the planet on waits for the move: read now, it
  /// would count the tile just hit as still to come and jump for a moment.
  /// </summary>
  public void RegisterHit(HitMargin hit)
  {
    if (_source.StaysOnTile(hit))
      Refresh();
  }

  public void Show()
  {
    _view.Show();
    Refresh();
  }

  public void Hide()
  {
    _view.Hide();
  }

  public void Refresh()
  {
    _view.Render(_source.Read(_startTile));
  }

  public void Dispose()
  {
    _view.Dispose();
  }
}
