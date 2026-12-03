using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using ElementUI;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// 리스트: its items one under another, each a click into it and taken out
/// by its ×; a key at the end adds one. Items of any type stand side by
/// side in one list.
/// </summary>
internal sealed class ItemsView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public ItemsView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 8,
        HAlignment.Center,
        Switch(() => VM.Slots.Value.Length, count => Items(count)),
        Add(VM, Width, 30)
      )
      .Frame(width: Width, height: Height, alignment: Alignment.Top);

  private View Items(int count)
  {
    View[] rows = new View[count];
    float height = count > 5 ? 34 : 42;
    for (int i = 0; i < count; i++)
      rows[i] = Card(VM.Slot(i), height, Width, false, Width - 40, 0, 26);
    return ScrollView(VStack(spacing: 6, rows)).Frame(width: Width, maxHeight: Height - 38);
  }
}
