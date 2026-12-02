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
/// 자릿수: three keys round it one of three ways (반올림 · 버림 · 올림); under
/// them what it writes now, the zeros it pads with faint before the number;
/// under that its four slots as cards: the value across the place, then its
/// decimals, how many whole digits it is padded to, and commas.
/// </summary>
internal sealed class RoundView : View<FunctionFormViewModel>
{
  private const float CardHeight = 58;

  private readonly float Height;

  public RoundView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 12,
        HAlignment.Center,
        Family(VM),
        Written(),
        VStack(
          spacing: Gap,
          Card(VM.Slot(OverlayFunctions.DigitsValue), CardHeight, Width, true, Width - 24),
          HStack(
            spacing: Gap,
            Card(VM.Slot(OverlayFunctions.DigitsDecimals), CardHeight, 0, true, 80),
            Card(VM.Slot(OverlayFunctions.DigitsWhole), CardHeight, 0, true, 80),
            Card(VM.Slot(OverlayFunctions.DigitsCommas), CardHeight, 0, true, 80)
          )
        )
      )
      .Frame(width: Width, height: Height);

  // What it writes now, large: the padding faint before the number.
  private View Written() =>
    HStack(
        spacing: 0,
        Text(() => VM.Faint.Value).Font(Font.Body.Sized(30).Bolded()).Foreground(Faint).LineLimit(1),
        Text(() => VM.Solid.Value).Font(Font.Body.Sized(30).Bolded()).LineLimit(1).Named("Function written")
      )
      .Frame(width: Width, height: 64)
      .Background(UiPalette.Wash(UiPalette.EditorDim, .04f), Radius);
}
