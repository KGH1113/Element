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
/// 범위 제한: one bar between two walls, its knob where the value stands and
/// never past them; the value under it. The two ends and the value are slots.
/// </summary>
internal sealed class ClampView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public ClampView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 12,
        HAlignment.Center,
        HStack(
          spacing: 6,
          Box(VM.Slot(1)),
          Wall(),
          Bar(BarWidth, () => VM.Knob.Value, Track),
          Wall(),
          Box(VM.Slot(2))
        ),
        Pill(VM.Slot(0))
      )
      .Frame(width: Width, height: Height);

  private const float BarWidth = Width - 2 * 46 - 2 * 3 - 4 * 6;

  private static View Wall() => Capsule().Fill(Color.white * .82f).Frame(width: 3, height: 22);
}
