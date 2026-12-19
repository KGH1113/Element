using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.Ui.Declarative.Controls;
using ElementUI;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// 이전 값: the value it watches and, under it, what it gives. In the editor
/// nothing changes, so that is what the value reads now.
/// </summary>
internal sealed class PreviousView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public PreviousView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 18,
        HAlignment.Center,
        Card(VM.Slot(0), 62, 0, true, Width - 40),
        Text(() => VM.Solid.Value.Length > 0 ? VM.Solid.Value : "-")
          .Font(Font.Body.Sized(24).Bolded())
          .LineLimit(1)
          .TextAlignment(TextAlign.Center)
          .Frame(maxWidth: Width - 40)
          .Named("Previous result")
          .MovingPart(VM, FunctionMotion.Result)
      )
      .Frame(width: Width, height: Height, alignment: Alignment.Center);
}
