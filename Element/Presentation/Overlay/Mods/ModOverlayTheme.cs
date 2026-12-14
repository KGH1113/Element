using System;
using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Ui.Theme;
using ElementUI;
using ElementUI.Ugui;
using TMPro;
using UnityEngine;

namespace Element.Presentation.Overlay.Mods;

/// <summary>
/// How a mod's element is drawn on the overlay: words in the overlay's font
/// (the one players pick as the default) at the overlay's sizes, white on
/// the game, the accent the player's highlight color. Fonts a mod names
/// (<c>Font.Custom</c>, from <c>EditorParts.FontPicker</c>) come from the
/// overlay's fonts, and Element keeps them loaded while they are used.
/// </summary>
internal sealed class ModOverlayTheme : UguiTheme
{
  /// <summary>Element's own overlay texts start at this size; the body text of mods' elements too.</summary>
  public const float BodySize = 25;

  private readonly OverlayFonts _fonts;
  private readonly HashSet<string> _used = new(StringComparer.OrdinalIgnoreCase);

  public ModOverlayTheme(OverlayFonts fonts)
  {
    _fonts = fonts;
    Font = fonts?.DefaultAsset;
    FontMaterial = fonts?.DefaultMaterial;
    SetColor(ColorToken.Foreground, UnityEngine.Color.white);
    SetColor(ColorToken.Muted, new UnityEngine.Color(1, 1, 1, .6f));
    SetColor(ColorToken.Accent, UiTheme.Accent);
    SetFontSize(FontRole.Body, BodySize);
    SetFontSize(FontRole.Title, 35);
    SetFontSize(FontRole.Heading, 30);
    SetFontSize(FontRole.Callout, 22);
    SetFontSize(FontRole.Caption, 18);
    SetFontSize(FontRole.Mono, BodySize);
  }

  /// <summary>The fonts the element's words asked for, loaded or not, so Element keeps them.</summary>
  public IEnumerable<string> Used => _used;

  protected override bool CustomFont(string name, out TMP_FontAsset asset, out Material material)
  {
    asset = null;
    material = null;
    if (_fonts == null)
      return false;
    string key = OverlayFontKey.Normalize(name);
    if (key.Length == 0)
      return false;
    _used.Add(key);
    return _fonts.TryFont(key, out asset, out material);
  }
}
