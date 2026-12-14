using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Formula;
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
/// The condition's input method, in the keypad's place, as a fork. On top,
/// "if" and beside it one bar holding its true or false: a comparison list,
/// a value, true or false itself. Lines run down from it to the two answers, which
/// stand side by side as tiles ("then", "otherwise"): a color shows as the
/// color, a number as the number, large. Where each line meets its tile, a
/// round mark says which answer is which without a word: ✓ for when it
/// holds, ✕ for when it doesn't. Both ways always look the same; nothing
/// lights up with the values of the moment. Each part is a click into its slot.
/// </summary>
internal sealed class ConditionView : View<FunctionFormViewModel>
{
  private const float Width = KeypadView.Width,
    TileGap = 8,
    TileWidth = (Width - TileGap) / 2,
    // "if" in a column of its own, before the bar.
    WordWidth = 40,
    WordGap = 6,
    BarWidth = Width - WordWidth - WordGap,
    // The fork: a stem down from the middle of the bar, out to the middle of each tile.
    Stem = WordWidth + WordGap + BarWidth / 2,
    LeftDrop = TileWidth / 2,
    RightDrop = Width - TileWidth / 2,
    Stroke = 2;

  // Its sizes follow the place it has: all of the input method's, or what a folded condition leaves under its strip.
  private readonly float _height,
    _question,
    _side,
    _sign,
    _signIcon,
    _fork,
    _bend,
    _mark,
    _markIcon,
    _wordTop,
    _tile,
    _swatch,
    _swatchRadius,
    _radius,
    _between;

  private readonly UiColor _fill = UiPalette.EditorControl;
  private readonly UiColor _accent = UiPalette.SoftAccent;
  private readonly UiColor _muted = UiPalette.Muted;
  private readonly UiColor _bad = UiPalette.Error;
  private readonly UiColor _noEdge = FieldLook.Clear;
  private readonly UiColor _tileHover = UiPalette.Wash(UiPalette.EditorDim, .1f);

  // Both ways alike, plain to see on the dark.
  private readonly UiColor _path = new Color(1, 1, 1, .42f);
  private readonly UiColor _swatchEdge = new Color(1, 1, 1, .28f);

  /// <param name="height">How tall a place it has; lower than the input method's whole place, it is drawn smaller.</param>
  public ConditionView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm)
  {
    bool small = height < KeypadView.MethodHeight;
    _height = height;
    _side = small ? 34 : 40;
    _question = _side;
    _wordTop = small ? 5 : 7;
    _sign = small ? 36 : 44;
    _signIcon = small ? 21 : 26;
    // Room on each way, under its bend, for the mark that says which answer it leads to.
    _fork = small ? 28 : 34;
    _bend = small ? 7 : 9;
    _mark = small ? 16 : 20;
    _markIcon = small ? 10 : 12;
    _tile = height - _question - _fork;
    _swatch = small ? 36 : 46;
    _swatchRadius = small ? 11 : 14;
    _radius = small ? 14 : 16;
    _between = small ? 6 : 8;
  }

  public override View Body =>
    VStack(spacing: 0, Question(), Fork(), Answers())
      // "No" is a shake, not a sentence.
      .Offset(x: () => VM.Shake.X)
      .Frame(width: Width, height: _height, alignment: Alignment.Top);

  // What it tests: "if", then the bar holding it, as the condition opened up around a slot has them.
  private View Question() =>
    HStack(
        spacing: WordGap,
        Text(FormulaWords.Current.ConditionStart)
          .Font(Font.Caption.Sized(12))
          .Foreground(_muted)
          .LineLimit(1)
          .Frame(width: WordWidth, alignment: Alignment.Center),
        Side(VM.Slot(OverlayFunctions.Test)).Frame(width: BarWidth, height: _side)
      )
      .Frame(width: Width, height: _question);

  // A part's word, small in its top left corner: "if", "then", "otherwise".
  private View Corner(string word) =>
    Text(word)
      .Font(Font.Caption.Sized(12))
      .Foreground(_muted)
      .LineLimit(1)
      .Padding(new Insets(_wordTop, 12, 0, 0))
      .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity, alignment: Alignment.TopLeading)
      .AllowsHitTesting(false);

  private View Side(FunctionSlotViewModel slot) =>
    Button(Held(slot, BarWidth - 24).Frame(maxWidth: float.PositiveInfinity, height: _side), () => slot.Enter, ButtonStyle.Plain)
      .ButtonStyle(new ButtonSurfaceStyle(_fill, FunctionParts.Radius, hovered: _tileHover))
      .Overlay(
        RoundedRectangle(FunctionParts.Radius)
          .Stroke(
            () =>
              slot.Bad.Value ? _bad
              : slot.Picked.Value ? _accent
              : _noEdge,
            FieldLook.Edge
          )
          .AllowsHitTesting(false)
      )
      .Named("Condition slot " + slot.Slot)
      .Matched(slot)
      .Frame(maxWidth: float.PositiveInfinity, height: _side);

  /// <summary>The icon a comparison is drawn as; the comparison type's mark for none.</summary>
  public static UiIconKind IconOf(char sign) =>
    sign switch
    {
      '<' => UiIconKind.Less,
      '≤' => UiIconKind.LessOrSame,
      '=' => UiIconKind.Same,
      '≠' => UiIconKind.NotSame,
      '≥' => UiIconKind.MoreOrSame,
      '>' => UiIconKind.More,
      _ => UiIconKind.CompareType,
    };

  // The lines from the bar to the answers, both alike, and on each a mark: ✓ to the answer when it holds, ✕ to the other.
  private View Fork() =>
    ZStack(
        Alignment.TopLeading,
        Line(Stem, 0, Stem, _bend, Stroke, _path),
        Line(LeftDrop, _bend, RightDrop, _bend, Stroke, _path),
        Line(LeftDrop, _bend, LeftDrop, _fork, Stroke, _path),
        Line(RightDrop, _bend, RightDrop, _fork, Stroke, _path),
        Mark(LeftDrop, UiIconKind.Check, "Condition mark true"),
        Mark(RightDrop, UiIconKind.Close, "Condition mark false")
      )
      .Frame(width: Width, height: _fork, alignment: Alignment.TopLeading);

  // A round mark on a way, under its bend, clear of the tile it leads to.
  private View Mark(float drop, UiIconKind icon, string name) =>
    Image(ElementIcons.Of(icon), _markIcon)
      .Foreground(Colors.Foreground)
      .Frame(width: _mark, height: _mark)
      .Background(FieldLook.Chip, _mark / 2)
      .Overlay(Circle().Stroke(_path, FieldLook.Edge))
      .Named(name)
      .Offset(x: drop - _mark / 2, y: _bend + (_fork - _bend - _mark) / 2);

  // A straight line, upright or level, from one point to another: its ends are square, so corners meet.
  private static View Line(float x, float y, float toX, float toY, float width, UiColor color)
  {
    float half = width / 2;
    return Rectangle()
      .Fill(color)
      .Frame(width: toX - x + width, height: toY - y + width)
      .Offset(x: x - half, y: y - half);
  }

  private View Answers() =>
    HStack(spacing: TileGap, Tile(VM.Slot(OverlayFunctions.Then)), Tile(VM.Slot(OverlayFunctions.Otherwise)))
      .Frame(width: Width, height: _tile);

  // An answer: its word in the corner, what it gives in the middle.
  private View Tile(FunctionSlotViewModel slot) =>
    Button(
        ZStack(
            // Its corner says which answer it is: empty, only its type's mark in the middle.
            Held(slot, TileWidth - 60, FunctionParts.EmptyName.Beside),
            Corner(slot.Slot == OverlayFunctions.Then ? FormulaWords.Current.Then : FormulaWords.Current.Otherwise)
          )
          .Frame(maxWidth: float.PositiveInfinity, height: _tile),
        () => slot.Enter,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(_fill, _radius, hovered: _tileHover))
      .Overlay(
        RoundedRectangle(_radius)
          .Stroke(
            () =>
              slot.Bad.Value ? _bad
              : slot.Picked.Value ? _accent
              : _noEdge,
            FieldLook.Edge
          )
          .AllowsHitTesting(false)
      )
      .Named("Condition slot " + slot.Slot)
      .Matched(slot)
      .Frame(maxWidth: float.PositiveInfinity, height: _tile);

  // What a slot holds: nothing yet (its mark, and its name unless said beside it), pills, one large number or word,
  // or one color.
  private View Held(FunctionSlotViewModel slot, float widest, FunctionParts.EmptyName empty = FunctionParts.EmptyName.AsRoomAllows) =>
    FunctionParts.Held(slot, widest, _swatch, _swatchRadius, _between, empty: empty);
}
