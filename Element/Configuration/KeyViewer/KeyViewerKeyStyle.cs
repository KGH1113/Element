using System;
using Element.Configuration.Overlay;
using UnityEngine;

namespace Element.Configuration.KeyViewer;

/// <summary>
/// How a key's box looks while it rests (Idle) and while it is held (Active):
/// The key style with its defaults, which are the colors a new
/// key shows when nothing is set.
/// </summary>
[Serializable]
[CopiedInPlace]
public sealed class KeyViewerKeyStyle
{
  public static readonly Color DefaultIdleBackground = new(46 / 255f, 46 / 255f, 47 / 255f, .9f);
  public static readonly Color DefaultActiveBackground = new(121 / 255f, 121 / 255f, 121 / 255f, .9f);
  public static readonly Color DefaultIdleBorder = new(113 / 255f, 113 / 255f, 113 / 255f, .9f);
  public static readonly Color DefaultActiveBorder = new(1f, 1f, 1f, .9f);
  public static readonly Color DefaultIdleText = new(121 / 255f, 121 / 255f, 121 / 255f, .9f);
  public static readonly Color DefaultActiveText = Color.white;

  public KeyViewerColor IdleBackground = DefaultIdleBackground;
  public KeyViewerColor ActiveBackground = DefaultActiveBackground;
  public KeyViewerColor IdleBorder = DefaultIdleBorder;
  public KeyViewerColor ActiveBorder = DefaultActiveBorder;
  public KeyViewerColor IdleText = DefaultIdleText;
  public KeyViewerColor ActiveText = DefaultActiveText;

  public float BorderWidth = 3;
  public float Radius = 10;

  /// <summary>An OverlayFontKey; empty uses the overlay's default font.</summary>
  public string Font = string.Empty;
  public float FontSize = 14;
  public bool Bold = true;
  public bool Italic;
  public bool Underline;
  public bool Strikethrough;

  /// <summary>Pictures shown instead of the box, by file name in the Images folder; empty for none.</summary>
  public string IdleImage = string.Empty;
  public string ActiveImage = string.Empty;
  public OverlayImageFit IdleImageFit = OverlayImageFit.Fill;
  public OverlayImageFit ActiveImageFit = OverlayImageFit.Fill;

  /// <summary>The key draws nothing at all in that state: no box, no border, no label.</summary>
  public bool IdleTransparent;
  public bool ActiveTransparent;

  public KeyViewerKeyStyle Clone()
  {
    KeyViewerKeyStyle copy = (KeyViewerKeyStyle)MemberwiseClone();
    copy.Font = KeyViewerCopy.Text(Font);
    copy.IdleImage = KeyViewerCopy.Text(IdleImage);
    copy.ActiveImage = KeyViewerCopy.Text(ActiveImage);
    return copy;
  }

  public bool SameAs(KeyViewerKeyStyle other) =>
    other != null
    && KeyViewerCopy.Same(IdleBackground, other.IdleBackground)
    && KeyViewerCopy.Same(ActiveBackground, other.ActiveBackground)
    && KeyViewerCopy.Same(IdleBorder, other.IdleBorder)
    && KeyViewerCopy.Same(ActiveBorder, other.ActiveBorder)
    && KeyViewerCopy.Same(IdleText, other.IdleText)
    && KeyViewerCopy.Same(ActiveText, other.ActiveText)
    && BorderWidth == other.BorderWidth
    && Radius == other.Radius
    && OverlayFontKey.Same(Font, other.Font)
    && FontSize == other.FontSize
    && Bold == other.Bold
    && Italic == other.Italic
    && Underline == other.Underline
    && Strikethrough == other.Strikethrough
    && KeyViewerCopy.Text(IdleImage) == KeyViewerCopy.Text(other.IdleImage)
    && KeyViewerCopy.Text(ActiveImage) == KeyViewerCopy.Text(other.ActiveImage)
    && IdleImageFit == other.IdleImageFit
    && ActiveImageFit == other.ActiveImageFit
    && IdleTransparent == other.IdleTransparent
    && ActiveTransparent == other.ActiveTransparent;
}
