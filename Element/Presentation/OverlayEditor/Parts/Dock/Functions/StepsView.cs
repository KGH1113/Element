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

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// 범위에 따라: the value on top; under it each step's answer side by side, and a
/// track under them with a bound between each two. A key adds a step.
/// </summary>
internal sealed class StepsView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public StepsView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(spacing: 10, HAlignment.Center, Pill(VM.Slot(0)), Switch(() => VM.Slots.Value.Length, count => Steps(VM, count)))
      .Frame(width: Width, height: Height);

  /// <summary>How tall <see cref="Steps"/> is with answers <paramref name="tile"/> tall.</summary>
  internal static float StepsHeight(float tile) => tile + 6 + 46;

  /// <summary>
  /// The answers side by side, <paramref name="tile"/> tall, over the track with
  /// its bounds; what the dock is in is outlined in the highlight color.
  /// </summary>
  internal static View Steps(FunctionFormViewModel vm, int count, float tile = 64)
  {
    int answers = count / 2;
    bool more = vm.CanGrow.Value;
    float add = more ? 34 : 0;
    float row = Width - add - (more ? Gap : 0);
    float each = (row - Gap * (answers - 1)) / answers;
    // The key that adds a step only while one more can go: no empty place is kept for it.
    View[] tiles = new View[answers + (more ? 1 : 0)];
    for (int i = 0; i < answers; i++)
      tiles[i] = Ringed(vm, Card(vm.Slot(1 + 2 * i), tile, each, false, each - 12, tile < 50 ? 17 : 22), 1 + 2 * i, Radius);
    if (more)
      tiles[answers] = Add(vm, add, tile);
    View[] track = new View[answers + (answers - 1) * 2];
    int at = 0;
    for (int i = 0; i < answers; i++)
      track[at++] = Rectangle().Fill(Color.Lerp(Track.Literal, Color.white, .1f * i)).Frame(width: each + (i == 0 || i == answers - 1 ? Gap / 2 : Gap), height: 8);
    View[] bounds = new View[answers - 1];
    for (int i = 0; i < answers - 1; i++)
    {
      float x = (each + Gap) * (i + 1) - Gap / 2;
      bounds[i] = VStack(spacing: 3, HAlignment.Center, Capsule().Fill(Color.white * .85f).Frame(width: 2, height: 14), Ringed(vm, Box(vm.Slot(2 + 2 * i), 46, 26), 2 + 2 * i, 9))
        .Offset(x: x - 23, y: -3);
    }
    View[] under = new View[bounds.Length + 1];
    under[0] = Capsule().Fill(Track).Frame(width: row, height: 8);
    for (int i = 0; i < bounds.Length; i++)
      under[i + 1] = bounds[i];
    return VStack(
        spacing: 6,
        HAlignment.Leading,
        HStack(spacing: Gap, tiles).Frame(width: Width, height: tile, alignment: Alignment.Leading),
        ZStack(Alignment.TopLeading, under).Frame(width: row, height: 46, alignment: Alignment.TopLeading)
      )
      .Frame(width: Width, alignment: Alignment.Leading);
  }
}
