namespace Element.Presentation.Overlay.Fonts;

/// <summary>The tags that switch a text's runs to other fonts, in the materials the text draws with.</summary>
internal interface IOverlayFontTags
{
  /// <summary>The tag that switches a run to the font <paramref name="key"/>; null for the text's own font.</summary>
  string OpenTag(string key);
}
