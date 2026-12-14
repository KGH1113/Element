using Element.Presentation.Overlay.Elements;
using UnityEngine;

namespace Element.Presentation.Overlay.Fonts;

/// <summary>
/// One text's view of the overlay fonts, drawn with its own 그림자: the
/// material its own font takes and the tags its runs switch fonts with. The
/// look every text had before shadows could be set draws with the fonts' own
/// materials, which cost nothing more.
/// </summary>
internal sealed class OverlayShadowedFonts : IOverlayFontTags
{
  private readonly OverlayFonts _fonts;

  public OverlayShadowedFonts(OverlayFonts fonts) => _fonts = fonts;

  public OverlayTextShadow Shadow { get; private set; } = OverlayTextShadow.Base;

  /// <summary>Draws <paramref name="look"/> from now on; true when that is a different shadow.</summary>
  public bool Use(in OverlayShadowLook look)
  {
    OverlayTextShadow shadow = OverlayTextShadow.From(look);
    if (shadow.Equals(Shadow))
      return false;
    Shadow = shadow;
    return true;
  }

  /// <summary>The material the text's own font draws with.</summary>
  public Material DefaultMaterial => _fonts.DefaultMaterialWith(Shadow);

  public string OpenTag(string key) => _fonts.OpenTag(key, Shadow);
}
