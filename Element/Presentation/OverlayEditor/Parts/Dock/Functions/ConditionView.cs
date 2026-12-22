using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Font = ElementUI.Font;
using T = Element.Presentation.Localization.Strings.Functions;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// The condition's input method, in the keypad's place, as a fork. On top,
/// compare the two inputs using the sign between them. The two answers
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
    Stem = Width / 2,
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

  /// <param name="height">How tall a place it has; lower than the input method's whole place, it is drawn smaller.</param>
  public ConditionView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm)
  {
    bool small = height < KeypadView.MethodHeight;
    _height = height;
    _side = small ? 52 : 66;
    _question = _side;
    _wordTop = small ? 5 : 7;
    _sign = small ? 36 : 44;
    _signIcon = small ? 21 : 26;
    // Room on each way, under its bend, for the mark that says which answer it leads to.
    _fork = small ? 28 : 34;
    _tile = height - _question - _fork;
    _swatch = small ? 36 : 46;
    _swatchRadius = small ? 11 : 14;
    _radius = small ? 14 : 16;
    _between = small ? 6 : 8;
  }

  public override View Body =>
    VStack(spacing: 0, Question(), Fork(VM, _fork), Answers())
      // "No" is a shake, not a sentence.
      .Offset(x: () => VM.Shake.X)
      .Frame(width: Width, height: _height, alignment: Alignment.Top);

  private View Question()
  {
    float side = (Width - _sign - 2 * TileGap) / 2;
    FunctionSlotViewModel sign = VM.Slot(OverlayFunctions.Sign);
    return HStack(
        spacing: TileGap,
        Side(VM.Slot(OverlayFunctions.Left), side),
        Button(
            Switch(
                () => sign.Sign.Value,
                op =>
                  op == '~'
                    ? Text(T.Sign.Has).Font(Font.Caption.Sized(12)).Foreground(_accent)
                    : Image(ElementIcons.Of(IconOf(op)), _signIcon).Foreground(_accent)
              )
              .Frame(width: _sign, height: _sign),
            () => sign.Enter,
            ButtonStyle.Plain
          )
          .ButtonStyle(new ButtonSurfaceStyle(FieldLook.Chip, _sign / 2, hovered: _tileHover))
          .Overlay(
            Circle()
              .Stroke(
                () =>
                  sign.Bad.Value ? _bad
                  : sign.Picked.Value ? _accent
                  : _noEdge,
                FieldLook.Edge
              )
              .AllowsHitTesting(false)
          )
          .Named("Condition slot " + OverlayFunctions.Sign)
          .Matched(sign)
          .Frame(width: _sign, height: _sign),
        Side(VM.Slot(OverlayFunctions.Right), side)
      )
      .Frame(width: Width, height: _question);
  }

  // A part's word, small in its top left corner: "if", "then", "otherwise".
  private View Corner(string word) =>
    Text(word)
      .Font(Font.Caption.Sized(12))
      .Foreground(_muted)
      .LineLimit(1)
      .Padding(new Insets(_wordTop, 12, 0, 0))
      .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity, alignment: Alignment.TopLeading)
      .AllowsHitTesting(false);

  private View Side(FunctionSlotViewModel slot, float width) =>
    Button(Held(slot, width - 20).Frame(width: width, height: _side), () => slot.Enter, ButtonStyle.Plain)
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
      .Overlay(ReturningCaption(slot))
      .Named("Condition slot " + slot.Slot)
      .Matched(slot)
      .Frame(width: width, height: _side);

  private View ReturningCaption(FunctionSlotViewModel slot) =>
    If(
      () => VM.Shapes != null && VM.Shapes.Closing.Value && slot.Look.Value != SlotLook.Empty,
      () => FunctionParts.Corner(() => slot.Name.Value).Opacity(() => VM.Shapes.Expansion.Value)
    );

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

  // The same paths join the answers in both layouts. In the low row the
  // legs retract to the bend and the marks come to rest on the crossbar.
  internal static View Fork(FunctionFormViewModel vm, float height)
  {
    bool flat = height == FlatFork;
    float bend =
      flat ? height / 2
      : height < 34 ? 7
      : 9;
    float mark = height < 34 ? 16 : 20;
    float markY = flat ? 0 : bend + (height - bend - mark) / 2;
    return ZStack(
        Alignment.TopLeading,
        Path(FunctionMotion.Stem, Stem, flat ? bend : 0, Stem, bend),
        Path(FunctionMotion.Fork, LeftDrop, bend, RightDrop, bend),
        Path(FunctionMotion.LeftDrop, LeftDrop, bend, LeftDrop, flat ? bend : height),
        Path(FunctionMotion.RightDrop, RightDrop, bend, RightDrop, flat ? bend : height),
        Mark(FunctionMotion.Check, LeftDrop, UiIconKind.Check, "Condition mark true"),
        Mark(FunctionMotion.Cross, RightDrop, UiIconKind.Close, "Condition mark false")
      )
      .Frame(width: Width, height: height, alignment: Alignment.TopLeading)
      .AllowsHitTesting(false);

    View Path(int part, float x, float y, float toX, float toY) =>
      Rectangle()
        .Fill(FunctionParts.Line)
        .MovingPart(vm, part)
        .Frame(width: toX - x + Stroke, height: flat && part != FunctionMotion.Fork ? 0 : toY - y + Stroke)
        .Padding(new Insets(y - Stroke / 2, x - Stroke / 2, 0, 0));

    View Mark(int part, float x, UiIconKind icon, string name) =>
      Image(ElementIcons.Of(icon), mark * .6f)
        .Foreground(Colors.Foreground)
        .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity)
        .Background(FieldLook.Chip, mark / 2)
        .Overlay(Circle().Stroke(FunctionParts.Line, FieldLook.Edge))
        .Named(name)
        .MovingPart(vm, part)
        .Frame(width: mark, height: mark)
        .Padding(new Insets(markY, x - mark / 2, 0, 0));
  }

  internal const float FlatFork = 16;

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
          .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity),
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
  private View Held(
    FunctionSlotViewModel slot,
    float widest,
    FunctionParts.EmptyName empty = FunctionParts.EmptyName.AsRoomAllows
  )
  {
    View content = FunctionParts.Held(slot, widest, _swatch, _swatchRadius, _between, empty: empty);
    FunctionMotion motion = VM.Shapes;
    if (motion != null)
      return content.Offset(y: () => motion.Expansion.Value * 7);
    return content;
  }
}
