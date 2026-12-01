using Element.Domain.Overlay.Functions;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions
{

/// <summary>
/// 반올림 · 버림 · 올림: three keys turn it into another; under them its
/// value written to four decimals, solid as far as it keeps and faint
/// after, as a value's own decimals are chosen; the value under that. The
/// written number is its decimals' slot.
/// </summary>
internal sealed class RoundView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public RoundView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body => Build(VM.Slot(1));

  private View Build(FunctionSlotViewModel decimals) =>
    VStack(
        spacing: 12,
        HAlignment.Center,
        Family(VM),
        Button(
            HStack(
                spacing: 2,
                Text(() => VM.Solid.Value).Font(Font.Body.Sized(34)).LineLimit(1),
                Text(() => VM.Faint.Value).Font(Font.Body.Sized(34)).Foreground(Faint).LineLimit(1)
              )
              .Frame(width: Width, height: 72),
            () => decimals.Enter,
            ButtonStyle.Plain
          )
          .ButtonStyle(new ButtonSurfaceStyle(Fill, Radius, hovered: Hover))
          .Named("Function slot 1")
          .Frame(width: Width, height: 72),
        Pill(VM.Slot(0))
      )
      .Frame(width: Width, height: Height);
}

}
