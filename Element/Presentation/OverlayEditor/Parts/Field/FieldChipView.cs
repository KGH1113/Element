using Element.Presentation.Overlay.Elements;
using Element.Presentation.Ui.Declarative.Controls;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Field;

/// <summary>
/// One chip in a field row: its mark, swatch or letters and what it says; an
/// operator as its plain sign. Where a value stands on its own (a
/// condition's input method) it is the larger pill a value is on the line,
/// its mark on a tile.
/// </summary>
internal sealed class FieldChipView : View<FieldChip>
{
  public const float Height = 22,
    LargeHeight = 26;

  private static readonly UiColor Fill = FieldLook.Mini;

  private readonly bool _large;
  private readonly float _widest;
  private readonly float _scale;

  /// <param name="large">A value standing on its own: the pill a value is on the line.</param>
  /// <param name="widest">The widest its words may be before they are cut short; 0 for as wide as they are.</param>
  /// <param name="scale">How much bigger than in the property column it is drawn, where the words around it are bigger.</param>
  public FieldChipView(ItemSlot<FieldChip> slot, bool large = false, float widest = 0, float scale = 1)
    : base(slot)
  {
    _large = large;
    _widest = widest;
    _scale = scale;
  }

  /// <summary>A size of the property column's, <paramref name="scale"/> times as big, in whole pixels.</summary>
  public static float Scaled(float size, float scale) => scale == 1 ? size : Mathf.Round(size * scale);

  private float S(float size) => Scaled(size, _scale);

  // A value read at decimals of its own says how many, quietly, after its name; nothing otherwise.
  private static View Digits(FieldChip chip, float size) =>
    chip.Digits.Length == 0
      ? null
      : Text(chip.Digits).Font(Font.Caption.Sized(size)).Foreground(Colors.Muted).LineLimit(1);

  public override View Body
  {
    get
    {
      FieldChip chip = VM;
      if (chip.Operator)
        return Text(chip.Label).Font(Font.Body.Sized(S(15))).Foreground(Colors.Muted).LineLimit(1);
      if (chip.Muted)
        return Text(chip.Label).Font(Font.Caption.Sized(S(13))).Foreground(Colors.Muted).LineLimit(1);
      if (chip.Bare)
        return Text(chip.Label)
          .Font(Font.Caption.Sized(S(12)))
          .LineLimit(1)
          .Padding(0, S(9))
          .Frame(height: S(Height))
          .Background(Fill, S(Height) / 2);
      // A chip is drawn once: its gradient is read as it was given.
      OverlayResolvedGradient gradient = chip.Gradient;
      if (_large)
      {
        View mark =
          gradient != null ? new SwatchDot(() => Color.white, () => gradient).Frame(width: S(13), height: S(13))
          : chip.HasSwatch ? TypeMarks.Swatch(chip.Swatch, S(12))
          : chip.Glyph != null ? TypeMarks.Mark(chip.Glyph, S(16))
          : chip.Function ? TypeMarks.FunctionMark(chip.Type, S(16))
          : TypeMarks.Mark(chip.Type, S(16));
        View words = chip.Blank ? BlankWords.Box(S(13)) : Text(chip.Label).Font(Font.Caption.Sized(S(13))).LineLimit(1);
        if (_widest > 0 && !chip.Blank)
          words = words.Frame(maxWidth: _widest);
        return HStack(spacing: S(5), mark, words, Digits(chip, S(11.5f)))
          .Padding(new Insets(0, S(6), 0, S(10)))
          .Frame(height: S(LargeHeight))
          .Background(FieldLook.Chip, S(LargeHeight) / 2);
      }
      View lead =
        gradient != null ? new SwatchDot(() => Color.white, () => gradient).Frame(width: S(13), height: S(13))
        : chip.HasSwatch ? TypeMarks.Swatch(chip.Swatch, S(12))
        : chip.Glyph != null ? TypeMarks.Letter(chip.Glyph, S(14))
        : chip.Function ? TypeMarks.FunctionLetter(chip.Type, S(14))
        : TypeMarks.Letter(chip.Type, S(14));
      // A pill, its mark only the glyph: the row's own mark already has the tile.
      return HStack(
          spacing: S(3),
          lead,
          chip.Blank ? BlankWords.Box(S(12)) : Text(chip.Label).Font(Font.Caption.Sized(S(12))).LineLimit(1),
          Digits(chip, S(10.5f))
        )
        .Padding(new Insets(0, S(5), 0, S(9)))
        .Frame(height: S(Height))
        .Background(Fill, S(Height) / 2);
    }
  }
}
