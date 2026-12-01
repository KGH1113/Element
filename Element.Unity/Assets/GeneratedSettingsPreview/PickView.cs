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

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions
{

/// <summary>
/// 골라 쓰기: the number on top; under it the answers as tiles numbered from
/// 0, the last one also for every number past it; a key adds an answer.
/// </summary>
internal sealed class PickView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public PickView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(spacing: 10, HAlignment.Center, Pill(VM.Slot(0)), Switch(() => VM.Slots.Value.Length, count => Tiles(count)))
      .Frame(width: Width, height: Height);

  private View Tiles(int count)
  {
    int answers = count - 1;
    int columns = 4;
    int rows = (answers + (VM.CanGrow.Value ? 1 : 0) + columns - 1) / columns;
    float tile = (Width - Gap * (columns - 1)) / columns,
      height = rows > 2 ? 44 : 64;
    View[] tiles = new View[answers + 1];
    for (int i = 0; i < answers; i++)
    {
      FunctionSlotViewModel slot = VM.Slot(1 + i);
      string number = i == answers - 1 ? i + "+" : i.ToString();
      tiles[i] = ZStack(
        Card(slot, height, tile, false, tile - 12, 20),
        Text(number).Font(Font.Caption.Sized(10)).Foreground(Muted).Padding(new Insets(5, 7, 0, 0)).Frame(width: tile, height: height, alignment: Alignment.TopLeading).AllowsHitTesting(false)
      );
    }
    tiles[answers] = Add(VM, tile, height);
    return Grid(columns, Gap, tiles).Frame(width: Width);
  }
}

}
