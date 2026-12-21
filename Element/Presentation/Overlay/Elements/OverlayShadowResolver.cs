using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Text;
using UnityEngine;

namespace Element.Presentation.Overlay.Elements;

/// <summary>
/// A 그림자's numbers and color that can follow values, parsed once and
/// worked out into its look. Shared by texts, shapes and their editors.
/// </summary>
internal sealed class OverlayShadowResolver
{
  private OverlayVariable _x,
    _y,
    _size,
    _blur,
    _alpha,
    _cases;

  /// <summary>The values the shadow reads: none while it is plain.</summary>
  public OverlayValueMask Mask { get; private set; }

  public void Compile(OverlayShadowSettings shadow)
  {
    _x = OverlayFormulaText.Compile(shadow?.XFormula);
    _y = OverlayFormulaText.Compile(shadow?.YFormula);
    _size = OverlayFormulaText.Compile(shadow?.SizeFormula);
    _blur = OverlayFormulaText.Compile(shadow?.BlurFormula);
    _alpha = OverlayFormulaText.Compile(shadow?.Color?.AlphaFormula);
    _cases = OverlayTextComposer.Cases(shadow?.Color);
    Mask =
      OverlayTextComposer.Mask(_x)
      | OverlayTextComposer.Mask(_y)
      | OverlayTextComposer.Mask(_size)
      | OverlayTextComposer.Mask(_blur)
      | OverlayTextComposer.Mask(_alpha)
      | OverlayTextComposer.Mask(_cases);
  }

  /// <summary>
  /// <paramref name="shadow"/> as drawn now; its numbers times
  /// <paramref name="scale"/>, the way they are shown (a shape's are in its
  /// units, shown as pixels at its size; a text's are percent, unscaled).
  /// </summary>
  public OverlayShadowLook Resolve(
    OverlayShadowSettings shadow,
    IOverlayNumberSource source,
    Color highlight,
    float scale = 1
  )
  {
    if (shadow == null)
      return default;
    Color color =
      shadow.Color != null
        ? OverlayTextComposer.Resolve(shadow.Color, highlight, _alpha, source, _cases, out _)
        : Color.clear;
    return new OverlayShadowLook(
      color,
      Number(_x, source, shadow.X * scale),
      Number(_y, source, shadow.Y * scale),
      Mathf.Max(0, Number(_size, source, shadow.Size * scale)),
      Mathf.Max(0, Number(_blur, source, shadow.Blur * scale))
    );
  }

  private static float Number(OverlayVariable formula, IOverlayNumberSource source, float fallback) =>
    Mathf.Clamp((float)OverlayFormulaText.Resolve(formula, source, fallback), -10000, 10000);
}

/// <summary>A shadow as drawn: its color with its opacity, then its fall, thickness and blur as shown.</summary>
internal readonly struct OverlayShadowLook
{
  public readonly Color Color;
  public readonly float X,
    Y,
    Size,
    Blur;

  public OverlayShadowLook(Color color, float x, float y, float size, float blur)
  {
    Color = color;
    X = x;
    Y = y;
    Size = size;
    Blur = blur;
  }

  /// <summary>Whether anything shows.</summary>
  public bool Shows => Color.a > 0;
}
