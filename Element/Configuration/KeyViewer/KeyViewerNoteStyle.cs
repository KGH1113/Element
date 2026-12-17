using System;
using Paint = UnityEngine.Color;

namespace Element.Configuration.KeyViewer;

/// <summary>
/// How a key's notes look: the viewer's note settings for one key, with its
/// defaults. Opacity percentages multiply each color's
/// own alpha. Lengths are in 1080p pixels.
/// </summary>
[Serializable]
[CopiedInPlace]
public sealed class KeyViewerNoteStyle
{
  /// <summary>An opacity that follows the plain one (<see cref="Opacity"/> or <see cref="GlowOpacity"/>).</summary>
  public const int SameOpacity = -1;

  /// <summary>Whether holding the key draws notes.</summary>
  public bool Enabled = true;

  public KeyViewerColor Color = Paint.white;

  /// <summary>Notes fade from <see cref="GradientTop"/> to <see cref="GradientBottom"/> instead of one color.</summary>
  public bool Gradient;
  public KeyViewerColor GradientTop = Paint.white;
  public KeyViewerColor GradientBottom = Paint.white;

  public int Opacity = 90;

  /// <summary>The opacity at the note's top and bottom ends for a gradient; <see cref="SameOpacity"/> uses <see cref="Opacity"/>.</summary>
  public int OpacityTop = SameOpacity;
  public int OpacityBottom = SameOpacity;

  /// <summary>Zero makes the note as wide as its key.</summary>
  public float Width;
  public KeyViewerNoteAlignment Alignment = KeyViewerNoteAlignment.Center;
  public float Radius = 2;

  public float BorderWidth;
  public KeyViewerColor BorderColor = Paint.white;
  public int BorderOpacity = 100;
  public KeyViewerNoteBorderSide BorderSide = KeyViewerNoteBorderSide.All;

  public bool Glow;
  public float GlowSize = 20;
  public int GlowOpacity = 70;
  public int GlowOpacityTop = SameOpacity;
  public int GlowOpacityBottom = SameOpacity;

  /// <summary>The glow has its own color; otherwise it takes the note's color or gradient.</summary>
  public bool GlowOwnColor;
  public KeyViewerColor GlowColor = Paint.white;
  public bool GlowGradient;
  public KeyViewerColor GlowGradientTop = Paint.white;
  public KeyViewerColor GlowGradientBottom = Paint.white;

  /// <summary>Moves the notes up by the key's border so they start at the key's edge.</summary>
  public bool AutoYCorrection = true;
  public float OffsetX;
  public float OffsetY;

  public KeyViewerNoteStyle Clone() => (KeyViewerNoteStyle)MemberwiseClone();

  public bool SameAs(KeyViewerNoteStyle other) =>
    other != null
    && Enabled == other.Enabled
    && KeyViewerCopy.Same(Color, other.Color)
    && Gradient == other.Gradient
    && KeyViewerCopy.Same(GradientTop, other.GradientTop)
    && KeyViewerCopy.Same(GradientBottom, other.GradientBottom)
    && Opacity == other.Opacity
    && OpacityTop == other.OpacityTop
    && OpacityBottom == other.OpacityBottom
    && Width == other.Width
    && Alignment == other.Alignment
    && Radius == other.Radius
    && BorderWidth == other.BorderWidth
    && KeyViewerCopy.Same(BorderColor, other.BorderColor)
    && BorderOpacity == other.BorderOpacity
    && BorderSide == other.BorderSide
    && Glow == other.Glow
    && GlowSize == other.GlowSize
    && GlowOpacity == other.GlowOpacity
    && GlowOpacityTop == other.GlowOpacityTop
    && GlowOpacityBottom == other.GlowOpacityBottom
    && GlowOwnColor == other.GlowOwnColor
    && KeyViewerCopy.Same(GlowColor, other.GlowColor)
    && GlowGradient == other.GlowGradient
    && KeyViewerCopy.Same(GlowGradientTop, other.GlowGradientTop)
    && KeyViewerCopy.Same(GlowGradientBottom, other.GlowGradientBottom)
    && AutoYCorrection == other.AutoYCorrection
    && OffsetX == other.OffsetX
    && OffsetY == other.OffsetY;
}
