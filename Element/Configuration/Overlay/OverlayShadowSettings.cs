using System;

namespace Element.Configuration.Overlay;

/// <summary>
/// A text's or a shape's 그림자: its color (its opacity is the color's),
/// how far it falls right (X) and down (Y), how much thicker than the element
/// it is (Size) and how soft its edge is (Blur). Each number is a value or
/// worked out from values when its formula is set. A shape's numbers are in
/// its own units, like its border width; a text's are percent of its letters'
/// size, as far as a tenth of it altogether, which is what the letters'
/// distance field reaches.
/// </summary>
[Serializable]
[CopiedInPlace]
public sealed class OverlayShadowSettings
{
  public OverlayColorSettings Color = OverlayColorSettings.Custom("#000000", 0f);
  public float X = 4;
  public string XFormula = string.Empty;
  public float Y = 4;
  public string YFormula = string.Empty;
  public float Size;
  public string SizeFormula = string.Empty;
  public float Blur = 8;
  public string BlurFormula = string.Empty;

  /// <summary>A new shape's: none until it has some opacity, then a soft drop below and to the right.</summary>
  public static OverlayShadowSettings ForShape() => new();

  /// <summary>A text's: the soft dark shadow overlay texts always had.</summary>
  public static OverlayShadowSettings ForText() =>
    new()
    {
      Color = OverlayColorSettings.Custom("#000000", .5f),
      X = 10,
      Y = 10,
      Blur = 0,
    };

  public OverlayShadowSettings Clone() =>
    new()
    {
      Color = (Color ?? OverlayColorSettings.Custom("#000000", 0f)).Clone(),
      X = X,
      XFormula = XFormula ?? string.Empty,
      Y = Y,
      YFormula = YFormula ?? string.Empty,
      Size = Size,
      SizeFormula = SizeFormula ?? string.Empty,
      Blur = Blur,
      BlurFormula = BlurFormula ?? string.Empty,
    };

  public bool SameAs(OverlayShadowSettings other) =>
    other != null
    && X == other.X
    && Y == other.Y
    && Size == other.Size
    && Blur == other.Blur
    && OverlayColorSettings.SameFormula(XFormula, other.XFormula)
    && OverlayColorSettings.SameFormula(YFormula, other.YFormula)
    && OverlayColorSettings.SameFormula(SizeFormula, other.SizeFormula)
    && OverlayColorSettings.SameFormula(BlurFormula, other.BlurFormula)
    && (Color?.SameAs(other.Color) ?? other.Color == null);
}
