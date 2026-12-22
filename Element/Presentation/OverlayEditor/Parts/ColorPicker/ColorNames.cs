using Element.Configuration.Overlay;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Localization;
using T = Element.Presentation.Localization.Strings.Colors;

namespace Element.Presentation.OverlayEditor.Parts.ColorPicker;

/// <summary>What a color row holds, in a word: Condition, Value, Highlight, Gradient, or its HEX.</summary>
internal static class ColorNames
{
  public static string Describe(OverlayColorSettings color)
  {
    if (color == null)
      return "";
    // A color that is more than one color names what it is.
    if (!string.IsNullOrEmpty(color.Formula))
      return Variable(OverlayVariable.Parse(color.Formula));
    if (color.IsGradient)
      return Strings.Common.Paint.Gradient;
    if (color.Highlight)
      return T.Source.Highlight;
    string hex = string.IsNullOrEmpty(color.Hex) ? "#FFFFFF" : color.Hex.ToUpperInvariant();
    return hex[0] == '#' ? hex : "#" + hex;
  }

  private static string Variable(OverlayVariable variable) =>
    variable.Count == 1 && variable[0].Kind == OverlayPieceKind.Function
      ? Formula.FunctionNames.Label(variable[0])
      : T.Row.Value;
}
