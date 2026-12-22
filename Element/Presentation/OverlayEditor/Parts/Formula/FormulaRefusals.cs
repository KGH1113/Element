using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using ElementUI;
using T = Element.Presentation.Localization.Strings.Functions;

namespace Element.Presentation.OverlayEditor.Parts.Formula;

/// <summary>The names the dock gives types and a function's slots.</summary>
internal static class FormulaRefusals
{
  /// <summary>A type as the dock names it: a number, text, a color and so on.</summary>
  public static string TypeName(OverlayValueType type) =>
    type switch
    {
      OverlayValueType.Number => T.TypeName.Number,
      OverlayValueType.Text => T.TypeName.Text,
      OverlayValueType.Color => T.TypeName.Color,
      OverlayValueType.Bool => T.TypeName.Truth,
      OverlayValueType.Compare => T.TypeName.Sign,
      OverlayValueType.Point => T.TypeName.Point,
      OverlayValueType.Image => T.TypeName.Image,
      OverlayValueType.Paint => T.TypeName.Paint,
      OverlayValueType.Font => T.TypeName.Font,
      OverlayValueType.Comparable => T.TypeName.Comparable,
      OverlayValueType.Time => T.TypeName.Time,
      OverlayValueType.Key => T.TypeName.Key,
      OverlayValueType.List => T.TypeName.List,
      _ => T.TypeName.Any,
    };

  /// <summary>Slot <paramref name="slot"/> of <paramref name="owner"/> as the dock names it.</summary>
  public static string SlotName(OverlayPiece owner, int slot) => FunctionNames.SlotName(owner, slot);
}
