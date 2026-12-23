using Element.Application.Overlay;
using Element.Domain.Overlay.Values;

namespace Element.Presentation.Overlay.Values;

internal sealed class MaxXAccuracyValues : IOverlayView<float?>
{
  private readonly OverlayValues _values;

  public MaxXAccuracyValues(OverlayValues values)
  {
    _values = values;
  }

  public void Show() { }

  public void Hide()
  {
    _values.Clear(OverlayValueId.MaxAccuracy);
  }

  public void Render(float? accuracy)
  {
    if (accuracy.HasValue)
      _values.SetNumber(OverlayValueId.MaxAccuracy, accuracy.Value * 100f);
    else
      _values.Clear(OverlayValueId.MaxAccuracy);
  }

  public void Dispose() { }
}
