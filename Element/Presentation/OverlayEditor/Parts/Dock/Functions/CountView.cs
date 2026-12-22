using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.Ui.Declarative.Controls;
using ElementUI;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;
using T = Element.Presentation.Localization.Strings.Functions;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>개수: the list under its slot, its items numbered in [ ], and how many large under them.</summary>
internal sealed class CountView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public CountView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 16,
        HAlignment.Center,
        Card(VM.Slot(0), 62, 0, true, Width - 40),
        ListParts.Strip(VM, true).MovingPart(VM, FunctionMotion.Preview),
        HStack(
            spacing: 4,
            Text(() => VM.Solid.Value.Length > 0 ? VM.Solid.Value : "-")
              .Font(Font.Body.Sized(34).Bolded())
              .LineLimit(1)
              .Named("Count result"),
            Text(() => VM.Solid.Value == "1" ? T.Items.One : T.Items.Many)
              .Font(Font.Caption.Sized(14))
              .Foreground(Muted)
              .LineLimit(1)
          )
          .MovingPart(VM, FunctionMotion.Result)
      )
      .Frame(width: Width, height: Height, alignment: Alignment.Center);
}
