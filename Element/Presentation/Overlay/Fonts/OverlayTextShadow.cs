using System;
using Element.Configuration.Overlay;
using Element.Presentation.Overlay.Elements;
using TMPro;
using UnityEngine;

namespace Element.Presentation.Overlay.Fonts;

/// <summary>
/// A text's 그림자 as the distance field shader draws it (TMP's underlay),
/// in hundredths of its units so that close looks share one material. The
/// shader reaches only as far as the atlas padding: a tenth of the glyph's
/// size altogether, which is why a text's shadow is set in percent of it.
/// </summary>
internal readonly struct OverlayTextShadow : IEquatable<OverlayTextShadow>
{
  public readonly Color32 Color;
  public readonly short X,
    Y,
    Dilate,
    Softness;

  private OverlayTextShadow(Color32 color, short x, short y, short dilate, short softness)
  {
    Color = color;
    X = x;
    Y = y;
    Dilate = dilate;
    Softness = softness;
  }

  /// <summary>Whether it draws anything.</summary>
  public bool Shows => Color.a > 0;

  /// <summary>The shadow every overlay text had before texts had a 그림자 of their own; the fonts' own materials draw it.</summary>
  public static readonly OverlayTextShadow Base = From(Plain(OverlayShadowSettings.ForText()));

  // A shadow with no values in it, as drawn.
  private static OverlayShadowLook Plain(OverlayShadowSettings shadow) =>
    new(new UnityEngine.Color(0, 0, 0, shadow.Color.Alpha), shadow.X, shadow.Y, shadow.Size, shadow.Blur);

  /// <summary>
  /// The look's numbers taken as percent of the glyph's size:
  /// a fall of 10% is one unit, as is a thickness of 5% (the shader grows the
  /// edge by half a unit's reach) and a blur of 10%.
  /// </summary>
  public static OverlayTextShadow From(in OverlayShadowLook look)
  {
    Color32 color = look.Shows
      ? new Color32(Byte(look.Color.r), Byte(look.Color.g), Byte(look.Color.b), Byte(look.Color.a))
      : new Color32(0, 0, 0, 0);
    return new OverlayTextShadow(
      color,
      Units(look.X / 10f),
      // The shader's y goes up; ↓ goes down.
      Units(-look.Y / 10f),
      Units(look.Size / 5f),
      Units(look.Blur / 10f)
    );
  }

  /// <summary>Sets the shadow on <paramref name="material"/>, a copy of an overlay font's.</summary>
  public void ApplyTo(Material material)
  {
    if (Shows)
      material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
    else
      material.DisableKeyword(ShaderUtilities.Keyword_Underlay);
    material.SetColor(ShaderUtilities.ID_UnderlayColor, Color);
    material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, X / 100f);
    material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, Y / 100f);
    material.SetFloat(ShaderUtilities.ID_UnderlayDilate, Dilate / 100f);
    material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, Softness / 100f);
    // The shader scales the shadow to what the atlas padding can hold.
    ShaderUtilities.UpdateShaderRatios(material);
  }

  private static byte Byte(float channel) => (byte)Mathf.Clamp(Mathf.RoundToInt(channel * 255), 0, 255);

  private static short Units(float units) => (short)Mathf.RoundToInt(Mathf.Clamp(units, -1, 1) * 100);

  public bool Equals(OverlayTextShadow other) =>
    Color.r == other.Color.r
    && Color.g == other.Color.g
    && Color.b == other.Color.b
    && Color.a == other.Color.a
    && X == other.X
    && Y == other.Y
    && Dilate == other.Dilate
    && Softness == other.Softness;

  public override bool Equals(object obj) => obj is OverlayTextShadow other && Equals(other);

  public override int GetHashCode()
  {
    unchecked
    {
      int hash = (Color.r << 24) | (Color.g << 16) | (Color.b << 8) | Color.a;
      hash = hash * 31 + X;
      hash = hash * 31 + Y;
      hash = hash * 31 + Dilate;
      return hash * 31 + Softness;
    }
  }
}
