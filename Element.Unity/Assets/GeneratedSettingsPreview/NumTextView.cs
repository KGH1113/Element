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

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions
{

/// <summary>
/// 숫자 쓰기: what it writes now, the zeros it pads with faint before the
/// number; under it the number, how many digits, and whether commas go in.
/// </summary>
internal sealed class NumTextView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public NumTextView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 12,
        HAlignment.Center,
        Preview(),
        HStack(
          spacing: Gap,
          Card(VM.Slot(0), 62, 0, true, 130),
          Card(VM.Slot(1), 62, 84, true, 60),
          Card(VM.Slot(2), 62, 84, true, 60)
        )
      )
      .Frame(width: Width, height: Height);

  private View Preview() =>
    HStack(
        spacing: 0,
        Text(() => VM.Faint.Value).Font(Font.Body.Sized(28).Bolded()).Foreground(Faint).LineLimit(1),
        Text(() => VM.Solid.Value).Font(Font.Body.Sized(28).Bolded()).LineLimit(1)
      )
      .Frame(width: Width, height: 64)
      .Background(UiPalette.Wash(UiPalette.EditorDim, .04f), Radius);
}

}
