using ElementUI;
using UnityEngine;
using static ElementUI.UI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>Places the live control at its moving edges. Measurement always reserves its final space.</summary>
internal sealed class FunctionMotionView : View<FunctionMotion>
{
  private readonly FunctionSlotViewModel _slot;
  private readonly int _part;
  private readonly View _content;

  private FunctionMotionView(View content, FunctionSlotViewModel slot, int part)
    : base(slot.Form.Shapes)
  {
    _content = content;
    _slot = slot;
    _part = part;
  }

  public static View Move(View content, FunctionSlotViewModel slot, int part)
  {
    FunctionMotion shapes = slot.Form?.Shapes;
    if (shapes == null)
      return content;
    return new FunctionMotionView(content, slot, part);
  }

  public static View Reveal(View content, FunctionFormViewModel form, int part) =>
    Move(
      (part == FunctionMotion.Heading ? content : content.ClipShape(Rectangle())).Opacity(() =>
        Mathf.SmoothStep(0, 1, (form.Shapes.Expansion.Value - .08f) * 1.7f)
      ),
      form.Slot(0),
      part
    );

  public override View Body => _content;

  protected override void OnMount()
  {
    base.OnMount();
    Follow(() => VM.Time, _ => InvalidatePlacement());
    Follow(() => _slot.Identity.Value, _ => InvalidatePlacement());
  }

  protected override void OnActiveChanged(bool active)
  {
    if (active)
      InvalidatePlacement();
  }

  protected override void Place(Frame frame)
  {
    SlotIdentity identity = new(_slot.Identity.Value.Function, _part);
    base.Place(VM.Draw(identity, frame, _slot.Form.In.Value));
  }
}
