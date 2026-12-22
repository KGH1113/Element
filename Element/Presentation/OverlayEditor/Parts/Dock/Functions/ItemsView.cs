using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.Ui.Declarative.Controls;
using ElementUI;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;
using T = Element.Presentation.Localization.Strings.Functions;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// 리스트: its items in [ ], one after another and wrapping when long, each
/// numbered, a click into it (its own type's input method) and taken out by
/// its ×; a key at the end adds one, and how many there are stands under.
/// Items of any type stand side by side in one list.
/// </summary>
internal sealed class ItemsView : View<FunctionFormViewModel>
{
  private const float ItemHeight = 40;
  private readonly float Height;

  public ItemsView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 14,
        HAlignment.Center,
        HStack(
          spacing: 6,
          ListParts.Bracket("[").Named("List open"),
          Switch(() => VM.Slots.Value.Length, count => Items(count)),
          ListParts.Bracket("]")
        ),
        Text(() => T.Items.Count(VM.Slots.Value.Length))
          .Font(Font.Caption.Sized(13))
          .Foreground(Muted)
          .LineLimit(1)
          .Named("List count")
      )
      .Frame(width: Width, height: Height, alignment: Alignment.Center);

  private View Items(int count)
  {
    View[] items = new View[count + 1];
    for (int i = 0; i < count; i++)
      items[i] = Item(VM.Slot(i), ItemHeight, 150);
    items[count] = Add(VM, ItemHeight, ItemHeight);
    return Flow(10, items).Frame(maxWidth: Width - 64);
  }
}
