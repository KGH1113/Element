using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.Parts.Formula;

/// <summary>The names the dock gives types and a function's slots.</summary>
internal static class FormulaRefusals
{
  /// <summary>A type as the dock names it: 숫자, 글자, 색 and so on.</summary>
  public static string TypeName(OverlayValueType type) =>
    type switch
    {
      OverlayValueType.Number => L("숫자", "a number"),
      OverlayValueType.Text => L("글자", "words"),
      OverlayValueType.Color => L("색", "a color"),
      OverlayValueType.Bool => L("참·거짓", "true or false"),
      OverlayValueType.Compare => L("비교 기호", "a comparison"),
      OverlayValueType.Point => L("자리", "a point"),
      OverlayValueType.Image => L("이미지", "an image"),
      OverlayValueType.Paint => L("색·이미지", "a color or an image"),
      OverlayValueType.Font => L("글꼴", "a font"),
      OverlayValueType.Comparable => L("비교할 값", "something to compare"),
      OverlayValueType.Time => L("시각", "a time"),
      OverlayValueType.Key => L("키", "a key"),
      OverlayValueType.List => L("리스트", "a list"),
      _ => L("아무거나", "anything"),
    };

  /// <summary>Slot <paramref name="slot"/> of <paramref name="owner"/> as the dock names it.</summary>
  public static string SlotName(OverlayPiece owner, int slot) => FunctionNames.SlotName(owner, slot);
}
