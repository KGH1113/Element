using Element.Application.Overlay;
using Element.Domain.Overlay.Values;

namespace Element.Presentation.Overlay.Values;

internal sealed class BestValues : IOverlayView<float?>
{
  private readonly OverlayValues _values;

  public BestValues(OverlayValues values)
  {
    _values = values;
  }

  public void Show() { }

  public void Hide()
  {
    _values.Clear(OverlayValueId.BestProgress);
  }

  public void Render(float? best)
  {
    // Unknown has no number, so formulas that use it show nothing, as the attempts do.
    if (best.HasValue)
      _values.SetNumber(OverlayValueId.BestProgress, best.Value * 100f);
    else
      _values.Set(OverlayValueId.BestProgress, "-");
  }

  public void Dispose() { }
}
