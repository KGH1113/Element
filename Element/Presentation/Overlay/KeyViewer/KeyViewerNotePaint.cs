using Element.Configuration.KeyViewer;
using Element.Presentation.Ui.Theme;
using UnityEngine;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// A key's note style worked out once for drawing: colors and opacities at the track's far end (Top) and at
/// the key (Bottom), the glow, the border and its sides. Opacities are 0 to 1.
/// </summary>
internal readonly struct KeyViewerNotePaint
{
  public const float MaxGlow = 50;

  public KeyViewerNotePaint(KeyViewerNoteStyle style)
  {
    style ??= new KeyViewerNoteStyle();
    Color accent = UiTheme.Accent;
    Color top = (style.Gradient ? style.GradientTop : style.Color).Resolve(accent);
    Color bottom = (style.Gradient ? style.GradientBottom : style.Color).Resolve(accent);
    float opacityTop = top.a * Percent(style.OpacityTop >= 0 ? style.OpacityTop : style.Opacity);
    float opacityBottom = bottom.a * Percent(style.OpacityBottom >= 0 ? style.OpacityBottom : style.Opacity);
    Top = new Color(top.r, top.g, top.b, opacityTop);
    Bottom = new Color(bottom.r, bottom.g, bottom.b, opacityBottom);

    Glow = style.Glow ? Mathf.Clamp(style.GlowSize, 0, MaxGlow) : 0;
    Color glowTop,
      glowBottom;
    if (!style.GlowOwnColor)
    {
      glowTop = top;
      glowBottom = bottom;
    }
    else if (style.GlowGradient)
    {
      glowTop = style.GlowGradientTop.Resolve(accent);
      glowBottom = style.GlowGradientBottom.Resolve(accent);
    }
    else
      glowTop = glowBottom = style.GlowColor.Resolve(accent);
    float glowOpacityTop = Percent(style.GlowOpacityTop >= 0 ? style.GlowOpacityTop : style.GlowOpacity);
    float glowOpacityBottom = Percent(style.GlowOpacityBottom >= 0 ? style.GlowOpacityBottom : style.GlowOpacity);
    // A synchronized glow already inherits the body's alpha in the mesh.
    GlowTop = new Color(glowTop.r, glowTop.g, glowTop.b, glowOpacityTop * (style.GlowOwnColor ? glowTop.a : 1));
    GlowBottom = new Color(
      glowBottom.r,
      glowBottom.g,
      glowBottom.b,
      glowOpacityBottom * (style.GlowOwnColor ? glowBottom.a : 1)
    );

    Radius = Mathf.Max(0, style.Radius);
    Border = Mathf.Clamp(style.BorderWidth, 0, 20);
    Color edge = style.BorderColor.Resolve(accent);
    edge.a *= Percent(style.BorderOpacity);
    BorderColor = edge;
    Side = style.BorderSide;
    // A note with no body never shows its glow either: the body scales the glow.
    Visible = style.Enabled && (opacityTop > 0 || opacityBottom > 0 || (Border > 0 && BorderColor.a > 0));
  }

  /// <summary>Whether the style draws anything at all.</summary>
  public bool Visible { get; }

  /// <summary>The note's color at the far end and at the key; alpha is its opacity there.</summary>
  public Color Top { get; }

  public Color Bottom { get; }

  /// <summary>How far the glow reaches past the note; 0 for none.</summary>
  public float Glow { get; }

  /// <summary>The glow's color and opacity at the far end and at the key.</summary>
  public Color GlowTop { get; }

  public Color GlowBottom { get; }

  public float Radius { get; }

  public float Border { get; }

  /// <summary>The border's color; alpha is its own opacity, apart from the note's.</summary>
  public Color BorderColor { get; }

  public KeyViewerNoteBorderSide Side { get; }

  private static float Percent(int value) => Mathf.Clamp01(value / 100f);
}
