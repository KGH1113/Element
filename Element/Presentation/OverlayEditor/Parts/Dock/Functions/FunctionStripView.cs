using Element.Domain.Overlay.Functions;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// The function the dock is inside of, folded into one strip over the input
/// method: a round key back out, then its slots in a row, the one being
/// filled lit. A condition's two answers wear ✓ and ✕ as on its fork; a
/// comparison list shows its rows. A click on another slot goes straight
/// there; the key unfolds the function again.
/// </summary>
internal sealed class FunctionStripView : View<FunctionFormViewModel>
{
  /// <summary>How tall the strip is, and what it keeps clear under it.</summary>
  public const float Height = 40,
    Gap = 8;

  private const float Width = KeypadView.Width,
    Pad = 6,
    Between = 4,
    Key = 28,
    KeyAfter = 2,
    // A slot that isn't the one being filled reads quieter.
    Quiet = .62f;

  private readonly UiColor _fill = UiPalette.EditorControl;
  private readonly UiColor _live = Color.Lerp(UiPalette.EditorControl, UiPalette.SoftAccent, .17f);
  private readonly UiColor _accent = UiPalette.SoftAccent;
  private readonly UiColor _bad = UiPalette.Error;
  private readonly UiColor _noEdge = FieldLook.Clear;
  private readonly UiColor _hover = new Color(1, 1, 1, .06f);
  private readonly UiColor _keyHover = UiPalette.Wash(UiPalette.EditorDim, .21f);
  private readonly UiColor _swatchEdge = new Color(1, 1, 1, .3f);

  public FunctionStripView(FunctionFormViewModel vm)
    : base(vm) { }

  /// <summary>How wide each of <paramref name="count"/> slots is on the strip.</summary>
  public static float CellWidth(int count) =>
    count <= 0 ? 0 : (Width - Pad * 2 - Key - KeyAfter - Between * count) / count;

  /// <summary>
  /// Where slot <paramref name="slot"/> of <paramref name="count"/> stands
  /// on the strip, from its left edge to the slot's middle: what is in the
  /// slot grows out of there. A condition's answer (<paramref name="marked"/>)
  /// stands after its mark.
  /// </summary>
  public static float CenterOf(int slot, int count, bool marked = false)
  {
    float cell = CellWidth(count);
    float left = Pad + Key + KeyAfter + Between + slot * (cell + Between);
    return marked ? left + MarkSize + MarkGap + (cell - MarkSize - MarkGap) / 2 : left + cell / 2;
  }

  public override View Body =>
    Switch(() => VM.Slots.Value.Length, count => Row(count))
      .Frame(width: Width, height: Height)
      .Background(_fill, 13)
      // "No" is a shake, not a sentence.
      .Offset(x: () => VM.Shake.X)
      .Named("Function strip");

  private View Row(int count)
  {
    float cell = CellWidth(count);
    View[] cells = new View[count + 1];
    cells[0] = Back();
    for (int i = 0; i < count; i++)
      cells[i + 1] = Cell(VM.Slot(i), cell);
    return HStack(spacing: Between, cells)
      .Padding(0, Pad)
      .Frame(width: Width, height: Height, alignment: Alignment.Leading);
  }

  // Back out: the function unfolds.
  private View Back() =>
    Button(
        Image(ElementIcons.Of(UiIconKind.Back), 14).Foreground(Colors.Foreground).Frame(width: Key, height: Key),
        () => VM.Leave,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(FieldLook.Chip, Key / 2, hovered: _keyHover))
      .Named("Function back")
      .Frame(width: Key, height: Key)
      .Padding(new Insets(0, 0, 0, KeyAfter));

  // One slot on the strip: lit while it is the one being filled, a click away otherwise. A condition's
  // answers have their ✓ or ✕ just before them, outside the cell, as on the unfolded fork.
  private View Cell(FunctionSlotViewModel slot, float width) =>
    Switch(
      () => VM.Key.Value == OverlayFunctions.If && slot.Slot >= OverlayFunctions.Then,
      marked =>
        marked
          ? HStack(spacing: MarkGap, Mark(slot), Slot(slot, width - MarkSize - MarkGap))
            .Frame(width: width, height: Key)
          : Slot(slot, width)
    );

  private const float MarkSize = 9,
    MarkGap = 2;

  private View Slot(FunctionSlotViewModel slot, float width) =>
    Button(
        Held(slot, width).Opacity(() => VM.In.Value == slot.Slot ? 1f : Quiet).Frame(width: width, height: Key),
        () => slot.Enter,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => VM.In.Value == slot.Slot ? _live : _noEdge, 9, hovered: _hover))
      .Overlay(
        RoundedRectangle(9)
          .Stroke(() => Edge(slot.Bad.Value, VM.In.Value == slot.Slot), FieldLook.Edge)
          .AllowsHitTesting(false)
      )
      .Named("Function strip slot " + slot.Slot)
      .Matched(slot)
      .Frame(width: width, height: Key);

  private static View Mark(FunctionSlotViewModel slot) =>
    Image(ElementIcons.Of(slot.Slot == OverlayFunctions.Then ? UiIconKind.Check : UiIconKind.Close), MarkSize)
      .Foreground(Colors.Foreground)
      .Named(slot.Slot == OverlayFunctions.Then ? "Condition strip mark true" : "Condition strip mark false");

  // What a slot holds in the room a strip has: its color, a short word, or the mark of what it holds.
  private View Held(FunctionSlotViewModel slot, float width) =>
    Switch(
      () => slot.Look.Value,
      look =>
        look switch
        {
          SlotLook.Color => RoundedRectangle(5)
            .Fill(() => slot.Swatch.Value)
            .Frame(width: 16, height: 16)
            .Overlay(RoundedRectangle(5).Stroke(() => _swatchEdge, 1)),
          SlotLook.Big => Text(() => slot.Big.Value)
            .Font(Font.Caption.Sized(11.5f).Bolded())
            .LineLimit(1)
            .Frame(maxWidth: width - 6),
          SlotLook.Chips => HStack(
            spacing: 3,
            Switch(
              () => slot.LeadBlank.Value,
              blank =>
                blank
                  ? BlankWords.Box(11.5f)
                  : Switch(
                    () => slot.LeadFunction.Value,
                    function =>
                      function
                        ? width <= 56
                          ? Image(ElementIcons.Of(UiIconKind.Function), 14).Foreground(Colors.Foreground)
                          : Switch(() => slot.Lead.Value, type => TypeMarks.FunctionLetter(type, 12))
                        : Switch(() => slot.Lead.Value, type => TypeMarks.Letter(type, 12))
                  )
            ),
            If(
              () => width > 56,
              () =>
                Text(() => slot.Brief.Value).Font(Font.Caption.Sized(11.5f)).LineLimit(1).Frame(maxWidth: width - 24)
            )
          ),
          _ => Switch(() => slot.Type.Value, type => TypeMarks.Letter(type, 12)).Opacity(.7f),
        }
    );

  [Pure]
  private UiColor Edge(bool bad, bool here) =>
    bad ? _bad
    : here ? _accent
    : _noEdge;
}
