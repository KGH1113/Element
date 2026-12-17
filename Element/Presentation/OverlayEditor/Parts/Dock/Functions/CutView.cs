using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// 글자 자르기: the words as they come out, the part a cut drops faint after
/// a line where it cuts; under it the words and how many letters stay.
/// </summary>
internal sealed class CutView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public CutView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 12,
        HAlignment.Center,
        Preview().MovingPart(VM, FunctionMotion.Preview),
        HStack(spacing: Gap, Card(VM.Slot(0), 62, 0, true, 170), Card(VM.Slot(1), 62, 96, true, 70))
      )
      .Frame(width: Width, height: Height);

  private View Preview() =>
    HStack(
        spacing: 2,
        Text(() => VM.Solid.Value).Font(Font.Body.Sized(18).Bolded()).LineLimit(1),
        If(() => VM.Faint.Value.Length > 0, () => Capsule().Fill(UiPalette.SoftAccent).Frame(width: 2, height: 24)),
        Text(() => VM.Faint.Value).Font(Font.Body.Sized(18).Bolded()).Foreground(Faint).LineLimit(1),
        Spacer()
      )
      .Padding(new Insets(0, 14, 0, 14))
      .Frame(width: Width, height: 56)
      .Background(UiPalette.Wash(UiPalette.EditorDim, .04f), Radius);
}
