using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// 포함: the list under its slot, its items in [ ] with the ones that are
/// the value it looks for lit; under them the value's slot and the answer,
/// ✓ or ✕, marked as a condition's are.
/// </summary>
internal sealed class HasView : View<FunctionFormViewModel>
{
  private const float Mark = 62;
  private readonly float Height;

  // The highlight color as it is now: the dock is made again when it changes.
  private readonly UiColor _accent = UiPalette.SoftAccent;
  private readonly UiColor _ring = FunctionParts.Line;

  public HasView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 14,
        HAlignment.Center,
        Card(VM.Slot(0), 62, 0, true, Width - 40),
        ListParts.Strip(VM, false).MovingPart(VM, FunctionMotion.Preview),
        HStack(
          spacing: 12,
          Card(VM.Slot(1), 62, Width - Mark - 12, true, Width - Mark - 40),
          Answer().MovingPart(VM, FunctionMotion.Result)
        )
      )
      .Frame(width: Width, height: Height, alignment: Alignment.Center);

  // ✓ while the list holds it, ✕ while it doesn't, an empty ring while that isn't known.
  private View Answer() =>
    ZStack(
        If(
          () => VM.Holds.Value == 1,
          () => Image(ElementIcons.Of(UiIconKind.Check), 26).Foreground(UiPalette.Foreground)
        ),
        If(
          () => VM.Holds.Value == 0,
          () => Image(ElementIcons.Of(UiIconKind.Close), 22).Foreground(UiPalette.Foreground)
        )
      )
      .Frame(width: Mark, height: Mark)
      .Background(Circle().Fill(() => VM.Holds.Value == 1 ? Lit : FieldLook.Chip).Named("Holds answer"))
      .Overlay(Circle().Stroke(() => VM.Holds.Value == 1 ? _accent : _ring, FieldLook.Edge).AllowsHitTesting(false));
}
