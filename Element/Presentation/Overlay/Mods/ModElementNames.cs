using Element.Presentation.Localization;

namespace Element.Presentation.Overlay.Mods;

/// <summary>A mod names its element in Korean and English itself; this picks the one Element shows now.</summary>
internal static class ModElementNames
{
  [ElementUI.Pure]
  public static string Of(string korean, string english) => Locale.Korean ? korean : english;
}
