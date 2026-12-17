using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;

namespace Element.Presentation.Overlay.Values;

// The same expression can be read by several render passes in one frame.
// All of them see the pulse. Starting a level only replaces the baseline.
internal sealed class ChangeWatch
{
  private readonly OverlayVariable _input;
  private readonly OverlayDatum _before = new();
  private readonly OverlayDatum _after = new();
  private int _frame = -1;
  private int _settles = -1;
  private long _stamp;
  private bool _changed;

  public ChangeWatch(OverlayVariable input) => _input = input;

  public bool Read(OverlayValues values, int frame)
  {
    if (_frame == frame && _settles == values.Settles && _stamp == values.Stamp)
      return _changed;
    bool baseline = _settles != values.Settles;
    if (baseline || _frame != frame)
      _changed = false;
    if (_input.IsSingleValue(out OverlayValueId id) && _input[0].Digits < 0)
      _changed |= !baseline && values.StampOf(id) > _stamp;
    else
    {
      if (!OverlayVariableEvaluator.TryDatum(_input, values, _after))
        _after.Clear();
      _changed |= !baseline && !_before.SameAs(_after);
      _before.CopyFrom(_after);
    }
    _stamp = values.Stamp;
    _settles = values.Settles;
    _frame = frame;
    return _changed;
  }
}
