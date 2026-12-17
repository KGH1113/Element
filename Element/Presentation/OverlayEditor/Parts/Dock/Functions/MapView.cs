using Element.Domain.Overlay.Functions;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// 범위 바꾸기: on top the range the value moves through, its knob where the
/// value stands; under it the range it is brought to, its knob at the same
/// place. The four ends and the value are slots.
/// </summary>
internal sealed class MapView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public MapView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 10,
        HAlignment.Center,
        HStack(
          spacing: Gap,
          Box(VM.Slot(1)),
          Bar(BarWidth, VM.Knob, Track).MovingPart(VM, FunctionMotion.Bar(1)),
          Box(VM.Slot(2))
        ),
        Pill(VM.Slot(0)),
        Text("↓").Font(Font.Body.Sized(15)).Foreground(Muted).MovingPart(VM, FunctionMotion.Direction),
        HStack(
          spacing: Gap,
          Box(VM.Slot(3)),
          Bar(BarWidth, VM.Knob, Lifted).MovingPart(VM, FunctionMotion.Bar(3)),
          Box(VM.Slot(4))
        )
      )
      .Frame(width: Width, height: Height);

  private const float BarWidth = Width - 2 * 46 - 2 * Gap;

  private static readonly UiColor Lifted = UiPalette.Wash(UiPalette.EditorDim, .24f);
}
