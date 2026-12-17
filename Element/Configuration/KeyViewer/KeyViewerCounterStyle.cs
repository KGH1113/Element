using System;
using Element.Configuration.Overlay;
using UnityEngine;

namespace Element.Configuration.KeyViewer;

/// <summary>
/// How a key's press count looks: the viewer's counter settings with its
/// defaults. The count can pop when it goes up, along a cubic-bezier curve
/// (CSS's, from (0,0) to (1,1) through the two points here).
/// </summary>
[Serializable]
[CopiedInPlace]
public sealed class KeyViewerCounterStyle
{
  public static readonly Color DefaultIdleFill = new(121 / 255f, 121 / 255f, 121 / 255f, .9f);
  public static readonly Color DefaultActiveFill = Color.white;

  public bool Enabled = true;
  public KeyViewerCounterPlacement Placement = KeyViewerCounterPlacement.Inside;
  public KeyViewerCounterSide Side = KeyViewerCounterSide.Top;
  public KeyViewerCounterArrangement Arrangement = KeyViewerCounterArrangement.Center;
  public float Gap = 6;

  public KeyViewerColor IdleFill = DefaultIdleFill;
  public KeyViewerColor ActiveFill = DefaultActiveFill;

  /// <summary>The digits' outline; clear draws none.</summary>
  public KeyViewerColor IdleStroke = Color.clear;
  public KeyViewerColor ActiveStroke = Color.clear;

  public float FontSize = 16;

  /// <summary>An OverlayFontKey; empty uses the key's font.</summary>
  public string Font = string.Empty;
  public bool Bold = true;
  public bool Italic;
  public bool Underline;
  public bool Strikethrough;

  /// <summary>The count grows to <see cref="AnimationScale"/> and back each time it goes up.</summary>
  public bool Animated;
  public float AnimationScale = 1.1f;
  public int AnimationDurationMs = 300;
  public float CurveX1 = .25f;
  public float CurveY1 = .46f;
  public float CurveX2 = .45f;
  public float CurveY2 = .94f;

  public KeyViewerCounterStyle Clone()
  {
    KeyViewerCounterStyle copy = (KeyViewerCounterStyle)MemberwiseClone();
    copy.Font = KeyViewerCopy.Text(Font);
    return copy;
  }

  public bool SameAs(KeyViewerCounterStyle other) =>
    other != null
    && Enabled == other.Enabled
    && Placement == other.Placement
    && Side == other.Side
    && Arrangement == other.Arrangement
    && Gap == other.Gap
    && KeyViewerCopy.Same(IdleFill, other.IdleFill)
    && KeyViewerCopy.Same(ActiveFill, other.ActiveFill)
    && KeyViewerCopy.Same(IdleStroke, other.IdleStroke)
    && KeyViewerCopy.Same(ActiveStroke, other.ActiveStroke)
    && FontSize == other.FontSize
    && OverlayFontKey.Same(Font, other.Font)
    && Bold == other.Bold
    && Italic == other.Italic
    && Underline == other.Underline
    && Strikethrough == other.Strikethrough
    && Animated == other.Animated
    && AnimationScale == other.AnimationScale
    && AnimationDurationMs == other.AnimationDurationMs
    && CurveX1 == other.CurveX1
    && CurveY1 == other.CurveY1
    && CurveX2 == other.CurveX2
    && CurveY2 == other.CurveY2;
}
