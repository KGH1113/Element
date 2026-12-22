using System.Collections.Generic;
using Element.Presentation.Localization;
using TMPro;
using UnityEngine;

namespace Element.Presentation.Ui.Theme;

/// <summary>The font the settings window and the layout editor draw with.</summary>
internal static class UiFonts
{
  // The bundled SDF bakes a dark, offset underlay into its material. It reads well over
  // gameplay but doubles dark glyphs on highlighted controls, including TMP fallback glyphs.
  // One shared preset per source keeps batching and leaves the assets and overlay untouched.
  private static readonly Dictionary<Material, Material> Plain = new();

  public static Material ControlMaterial(TMP_FontAsset font)
  {
    Material source = font == null ? null : font.material;
    if (source == null || !source.IsKeywordEnabled(ShaderUtilities.Keyword_Underlay))
      return source;
    if (Plain.TryGetValue(source, out Material cached) && cached != null)
      return cached;
    Material copy = new(source) { name = source.name + " UI", hideFlags = HideFlags.HideAndDontSave };
    copy.DisableKeyword(ShaderUtilities.Keyword_Underlay);
    Plain[source] = copy;
    return copy;
  }

  public static void ReleaseMaterials()
  {
    foreach (Material material in Plain.Values)
      if (UnityEngine.Application.isPlaying)
        Object.Destroy(material);
      else
        Object.DestroyImmediate(material);
    Plain.Clear();
  }

  /// <summary>The overlay's bundled font; without it, the game's font for its language.</summary>
  public static TMP_FontAsset Choose(TMP_FontAsset overlayFont) =>
    overlayFont
    ?? (Locale.Korean ? RDConstants.data.koreanFontTMPro : RDConstants.data.latinFontTMPro)
    ?? TMP_Settings.defaultFontAsset;
}
