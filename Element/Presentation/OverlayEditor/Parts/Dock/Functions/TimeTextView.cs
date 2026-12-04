using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.Ui.Declarative.Controls;
using ElementUI;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// 시각 쓰기: the time it writes, under its slot, as three boxes (hours,
/// minutes, seconds) and the words they make, "07:21:09".
/// </summary>
internal sealed class TimeTextView : View<FunctionFormViewModel>
{
  private const float Box = 90;
  private readonly float Height;

  public TimeTextView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 16,
        HAlignment.Center,
        Card(VM.Slot(0), 62, 0, true, Width - 40),
        HStack(
          spacing: 6,
          Part(0, L("시", "h")),
          Colon(),
          Part(1, L("분", "m")),
          Colon(),
          Part(2, L("초", "s"))
        ),
        Text(() => VM.Solid.Value.Length > 0 ? "\"" + VM.Solid.Value + "\"" : "")
          .Font(Font.Caption.Sized(13))
          .Foreground(Muted)
          .LineLimit(1)
          .Named("Time written")
      )
      .Frame(width: Width, height: Height, alignment: Alignment.Center);

  // One of the three: its two digits large, what it counts small under them.
  private View Part(int index, string unit) =>
    VStack(
        spacing: 4,
        HAlignment.Center,
        Text(() => VM.Clock.Value[index]).Font(Font.Body.Sized(38).Bolded()).LineLimit(1).Named("Time part " + index),
        Text(unit).Font(Font.Caption.Sized(12)).Foreground(Muted).LineLimit(1)
      )
      .Frame(width: Box, height: Box)
      .Background(Fill, Radius);

  private static View Colon() => Text(":").Font(Font.Body.Sized(30).Bolded()).Foreground(Faint).LineLimit(1);
}
