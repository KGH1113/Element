using ElementUI;
using UnityEngine;

namespace Element.Presentation.Settings.JudgmentLimit;

/// <summary>
/// A band's colors. An allowed judgment is lit in its own color; a limited one keeps that color
/// dark, like a lamp that is off, so it still says which judgment it is and that it can be lit.
/// </summary>
internal static class JudgmentBandLook
{
  private static readonly Color Off = new(.106f, .106f, .106f),
    Shade = new(.067f, .067f, .067f),
    InkOnLit = new(.051f, .051f, .051f);

  public static Color Fill(Color tint, bool limited, bool hovered) =>
    limited ? Color.Lerp(Off, tint, hovered ? .3f : .13f)
    : hovered ? Color.Lerp(Shade, tint, .82f)
    : tint;

  /// <summary>The judgment's name on its band.</summary>
  [Pure]
  public static UiColor Name(Color tint, bool limited) => limited ? Color.Lerp(Color.white, tint, .72f) : InkOnLit;

  /// <summary>Allowed or Limited, under the name and quieter than it.</summary>
  [Pure]
  public static UiColor State(Color tint, bool limited)
  {
    Color color = limited ? Color.Lerp(Color.white, tint, .72f) : InkOnLit;
    color.a = limited ? .7f : .62f;
    return color;
  }
}
