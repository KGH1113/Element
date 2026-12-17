using System;
using System.ComponentModel;
using UnityEngine;

namespace Element.Configuration.KeyViewer;

/// <summary>
/// A fixed color, or Element's highlight at this color's own opacity. Keep
/// the four fields of Unity's saved Color so an older viewer is a fixed color.
/// </summary>
[Serializable]
public struct KeyViewerColor : IEquatable<KeyViewerColor>
{
  public float r,
    g,
    b,
    a;

  [DefaultValue(false)]
  public bool Highlight;

  public KeyViewerColor(Color value, bool highlight = false)
  {
    r = value.r;
    g = value.g;
    b = value.b;
    a = value.a;
    Highlight = highlight;
  }

  public Color Custom => new(r, g, b, a);

  public Color Resolve(Color accent) => Highlight ? new Color(accent.r, accent.g, accent.b, a) : Custom;

  public static implicit operator KeyViewerColor(Color value) => new(value);

  public bool Equals(KeyViewerColor other) => Highlight == other.Highlight && KeyViewerCopy.Same(Custom, other.Custom);

  public override bool Equals(object obj) => obj is KeyViewerColor other && Equals(other);

  public override int GetHashCode() => Custom.GetHashCode() ^ Highlight.GetHashCode();

  public static bool operator ==(KeyViewerColor a, KeyViewerColor b) => a.Equals(b);

  public static bool operator !=(KeyViewerColor a, KeyViewerColor b) => !a.Equals(b);
}
