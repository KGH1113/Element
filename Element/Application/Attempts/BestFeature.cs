using Element.Application.Overlay;

namespace Element.Application.Attempts;

/// <summary>Best progress on the overlay; it can rise on every tile, so it redraws apart from the attempts.</summary>
internal sealed class BestFeature : IOverlayFeature
{
  private readonly IBestSource _source;
  private readonly IOverlayView<float?> _view;

  public BestFeature(IBestSource source, IOverlayView<float?> view)
  {
    _source = source;
    _view = view;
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
    _view.Render(_source.Read());
  }

  public void Dispose()
  {
    _view.Dispose();
  }
}
