using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// The child form opens out of a card and returns to that same card.
/// Both directions use the same progress, including a turn halfway through.
/// </summary>
internal sealed class FunctionNesting
{
  private readonly FunctionMotion _motion;
  private readonly State<int> _direction = new(0);
  private OverlayPiece _parent;
  private float _from,
    _x,
    _y,
    _scale;

  public FunctionNesting(FunctionMotion motion) => _motion = motion;

  public bool Entering
  {
    [Pure]
    get => _direction.Value > 0;
  }

  public bool Leaving
  {
    [Pure]
    get => _direction.Value < 0;
  }

  public bool Start(bool entering, OverlayPiece parent, int slot)
  {
    float from = entering ? 0 : 1;
    if (parent == _parent && _motion.Running && (entering ? Leaving : Entering))
      from = Amount;
    if (entering)
    {
      if (!_motion.TryFrame(new SlotIdentity(parent, slot), out Frame card))
        return false;
      _parent = parent;
      _x = card.X + (card.Width - KeypadView.Width) * .5f;
      _y = card.Y + (card.Height - KeypadView.MethodHeight) * .5f;
      _scale = Mathf.Clamp(Mathf.Min(card.Width / KeypadView.Width, card.Height / KeypadView.MethodHeight), .2f, .78f);
    }
    else if (_parent != parent || parent == null)
      return false;
    _from = from;
    _direction.Value = entering ? 1 : -1;
    return true;
  }

  public void Stop(bool forget)
  {
    _direction.Value = 0;
    if (forget)
      _parent = null;
  }

  private float Amount
  {
    [Pure]
    get => Mathf.LerpUnclamped(_from, Entering ? 1 : 0, _motion.Progress.Value);
  }

  public float Scale
  {
    [Pure]
    get => Mathf.LerpUnclamped(_scale, 1, Amount);
  }

  public float X
  {
    [Pure]
    get => _x * (1 - Amount);
  }

  public float Y
  {
    [Pure]
    get => _y * (1 - Amount);
  }

  public float ParentOpacity
  {
    [Pure]
    get => 1 - Mathf.SmoothStep(0, 1, Amount * 1.95f);
  }

  public float ChildOpacity
  {
    [Pure]
    get => Mathf.SmoothStep(0, 1, (Amount - .12f) * 2);
  }
}
