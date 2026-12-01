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
/// 최소 · 최대: two keys over it turn one into the other; under them the
/// numbers it chooses from, side by side, and a key for one more.
/// </summary>
internal sealed class MinMaxView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public MinMaxView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 12,
        HAlignment.Center,
        Family(VM),
        Switch(() => VM.Slots.Value.Length, count => Numbers(count))
      )
      .Frame(width: Width, height: Height);

  private View Numbers(int count)
  {
    bool more = count < 8;
    float add = more ? 40 : 0;
    float each = (Width - add - Gap * (count - (more ? 0 : 1))) / count;
    View[] cards = new View[count + 1];
    for (int i = 0; i < count; i++)
      cards[i] = Card(VM.Slot(i), CardHeight, each, false, each - 16);
    cards[count] = more ? Add(VM, add, CardHeight) : null;
    return HStack(spacing: Gap, cards).Frame(width: Width, height: CardHeight);
  }

  private const float CardHeight = 72;
}

}
