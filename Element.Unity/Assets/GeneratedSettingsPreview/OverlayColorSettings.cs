using System;

namespace Element.Configuration.Overlay
{

// Every overlay color either follows the highlight color, keeping only its own
// opacity, or is a fixed custom color.
//
// A number the player can tie to live values keeps its plain value and, next
// to it, an optional formula (see OverlayVariable): values in braces with
// + - * /, such as "{progress-current}*3". An empty formula uses the number.
// Formulas give pixels as the game draws them at 1080p, or percent for opacity.
//
// With a gradient, its stops carry the colors and Hex/Alpha keep the first
// stop's, so a version without gradients still shows a sensible solid color.
// Highlight then applies to the whole gradient: every stop is the highlight
// color and only their opacities differ.
//
// Formula, when set, holds cases that give another color while they hold,
// such as "{accuracy}=100?{highlight-color}" (see OverlayVariable). With no
// case holding, or no data yet, the color above shows: it is the
// "otherwise". A case's color is the highlight color or one picked by hand
// (#RRGGBB), with this color's opacity.
//
// A shape's fill can be an image instead (Image, a file of the Images folder
// by its name), or cases can give images: ImageFit and the tint then say how
// whichever image shows sits in the box and what color it is multiplied by
// (white, the default, leaves its colors as they are; TintFormula holds the
// tint's own cases, as Formula does for the color).
// Hex and Alpha stay as they were, so a version without images shows a color.
//
// ValueColor is what earlier versions saved for a color that followed a live
// value. Nothing draws from it any more: it is kept, and saved back as it
// was, only so those settings can be converted.
[Serializable]
[CopiedInPlace]
public sealed class OverlayColorSettings
{
  public bool Highlight;
  public string Hex = "#FFFFFF";
  public float Alpha = 1f;
  public string AlphaFormula = string.Empty;

  /// <summary>Cases that give another color while they hold; empty for none.</summary>
  public string Formula = string.Empty;

  /// <summary>Null for a solid color.</summary>
  public OverlayGradient Gradient;

  /// <summary>The image that fills, by its file name in the Images folder; empty for a color.</summary>
  public string Image = string.Empty;

  /// <summary>How an image of this fill sits in the shape's box.</summary>
  public OverlayImageFit ImageFit = OverlayImageFit.Fit;

  /// <summary>An image of this fill is drawn mirrored left to right.</summary>
  public bool ImageFlipX;

  /// <summary>Whether it is mirrored, as a variable giving true or false (a condition); empty for the plain switch.</summary>
  public string ImageFlipXFormula = string.Empty;

  /// <summary>An image of this fill is drawn upside down.</summary>
  public bool ImageFlipY;

  /// <summary>Whether it is upside down, as a variable; empty for the plain switch.</summary>
  public string ImageFlipYFormula = string.Empty;

  /// <summary>An image of this fill is tinted with the highlight color.</summary>
  public bool TintHighlight;

  /// <summary>The color an image of this fill is tinted with; white for its own colors.</summary>
  public string TintHex = "#FFFFFF";

  /// <summary>Cases that give the tint another color while they hold; empty for none.</summary>
  public string TintFormula = string.Empty;

  /// <summary>Null unless an earlier version saved a color that followed a live value; read only to convert it.</summary>
  public OverlayValueColor ValueColor;

  public bool IsGradient => Gradient != null && Gradient.Stops != null && Gradient.Stops.Count > 1;

  /// <summary>Filled by an image of its own, not a color: what shows while no case holds.</summary>
  public bool IsImage => !string.IsNullOrEmpty(Image);

  /// <summary>The tint as a color of its own, for editing it like any color.</summary>
  public OverlayColorSettings Tint() =>
    new()
    {
      Highlight = TintHighlight,
      Hex = TintHex ?? "#FFFFFF",
      Formula = TintFormula ?? string.Empty,
    };

  /// <summary>Takes <paramref name="tint"/>'s color and cases as the tint.</summary>
  public void SetTint(OverlayColorSettings tint)
  {
    TintHighlight = tint?.Highlight ?? false;
    TintHex = tint?.Hex ?? "#FFFFFF";
    TintFormula = tint?.Formula ?? string.Empty;
  }

  public static OverlayColorSettings HighlightColor(float alpha = 1f) => new() { Highlight = true, Alpha = alpha };

  public static OverlayColorSettings Custom(string hex, float alpha = 1f) => new() { Hex = hex, Alpha = alpha };

  public OverlayColorSettings Clone() =>
    new()
    {
      Highlight = Highlight,
      Hex = Hex,
      Alpha = Alpha,
      AlphaFormula = AlphaFormula ?? string.Empty,
      Formula = Formula ?? string.Empty,
      Gradient = IsGradient ? Gradient.Clone() : null,
      Image = Image ?? string.Empty,
      ImageFit = ImageFit,
      ImageFlipX = ImageFlipX,
      ImageFlipXFormula = ImageFlipXFormula ?? string.Empty,
      ImageFlipY = ImageFlipY,
      ImageFlipYFormula = ImageFlipYFormula ?? string.Empty,
      TintHighlight = TintHighlight,
      TintHex = TintHex ?? "#FFFFFF",
      TintFormula = TintFormula ?? string.Empty,
      ValueColor = ValueColor?.Clone(),
    };

  public bool SameAs(OverlayColorSettings other) =>
    other != null
    && Highlight == other.Highlight
    && IsGradient == other.IsGradient
    && (
      IsGradient
        ? Gradient.SameAs(other.Gradient, Highlight)
        : Alpha == other.Alpha && SameFormula(AlphaFormula, other.AlphaFormula) && (Highlight || Hex == other.Hex)
    )
    && SameFormula(Formula, other.Formula)
    && SameFormula(Image, other.Image)
    && ImageFit == other.ImageFit
    && ImageFlipX == other.ImageFlipX
    && ImageFlipY == other.ImageFlipY
    && SameFormula(ImageFlipXFormula, other.ImageFlipXFormula)
    && SameFormula(ImageFlipYFormula, other.ImageFlipYFormula)
    && TintHighlight == other.TintHighlight
    && (TintHighlight || SameFormula(TintHex, other.TintHex))
    && SameFormula(TintFormula, other.TintFormula)
    && OverlayValueColor.Same(ValueColor, other.ValueColor);

  internal static bool SameFormula(string a, string b) => (a ?? string.Empty) == (b ?? string.Empty);
}

}
