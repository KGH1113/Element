using UnityEngine;

namespace Element.Presentation.Localization;

/// <summary>The language Element shows: ADOFAI's when it is Korean, English for every other one.</summary>
internal static class Locale
{
  [ElementUI.Pure]
  public static bool Korean => RDString.language == SystemLanguage.Korean;
}
