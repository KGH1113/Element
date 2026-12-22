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
using T = Element.Presentation.Localization.Strings.Functions;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// One comparison, picked inside a list's row: what it compares, its sign in
/// a round key, what it compares with, large; each a click into it.
/// </summary>
internal sealed class ComparisonView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public ComparisonView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body => Build(VM.Slot(OverlayFunctions.Sign));

  private View Build(FunctionSlotViewModel sign) =>
    HStack(
        spacing: Gap,
        Card(VM.Slot(OverlayFunctions.Left), 88, 0, true, 110),
        Button(
            Switch(
                () => sign.Sign.Value,
                sign =>
                  sign == '~'
                    ? Text(T.Sign.Has).Font(Font.Caption.Sized(13)).Foreground(Accent).LineLimit(1)
                    : Image(ElementIcons.Of(ConditionView.IconOf(sign)), 24).Foreground(sign == '\0' ? Muted : Accent)
              )
              .Frame(width: 48, height: 48),
            () => sign.Enter,
            ButtonStyle.Plain
          )
          .ButtonStyle(new ButtonSurfaceStyle(FieldLook.Chip, 24))
          .Named("Function slot 1")
          .Frame(width: 48, height: 48),
        Card(VM.Slot(OverlayFunctions.Right), 88, 0, true, 110)
      )
      .Frame(width: Width, height: Height);
}
