using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// A function that gives one plain answer (시각 쓰기, 포함, 개수, 방금 바뀜):
/// what it gives now, large, over a card for each of its slots.
/// </summary>
internal sealed class ResultView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public ResultView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 12,
        HAlignment.Center,
        Text(() => VM.Solid.Value)
          .Font(Font.Body.Sized(30).Bolded())
          .LineLimit(1)
          .TextAlignment(TextAlign.Center)
          .Frame(width: Width, height: 64)
          .Background(UiPalette.Wash(UiPalette.EditorDim, .04f), Radius),
        Switch(() => VM.Slots.Value.Length, count => Cards(count))
      )
      .Frame(width: Width, height: Height, alignment: Alignment.Top);

  private View Cards(int count)
  {
    View[] cards = new View[count];
    for (int i = 0; i < count; i++)
      cards[i] = Card(VM.Slot(i), 62, 0, true, Width - 40);
    return VStack(spacing: Gap, cards);
  }
}
