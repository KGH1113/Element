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
/// 여러 번 쓰기: the words as they come out; under them the words, ×, and how many times.
/// </summary>
internal sealed class RepView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public RepView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 12,
        HAlignment.Center,
        Text(() => VM.Solid.Value)
          .Font(Font.Body.Sized(24).Bolded())
          .LineLimit(1)
          .Frame(width: Width, height: 56)
          .Background(UiPalette.Wash(UiPalette.EditorDim, .04f), Radius),
        HStack(
          spacing: Gap,
          Card(VM.Slot(0), 62, 90, true, 60),
          Text("×").Font(Font.Body.Sized(16)).Foreground(Muted),
          Card(VM.Slot(1), 62, 0, true, 170)
        )
      )
      .Frame(width: Width, height: Height);
}

}
