using System;
using Element.Application.Localization;

namespace Element.Presentation.Localization;

/// <summary>The language Element's words are shown in now; English until told otherwise.</summary>
internal static class Locale
{
  public static Language Current { get; private set; } = Language.English;

  // Pure for ElementUI: screens may read it in watched expressions; a language change mounts them again.
  public static bool Korean
  {
    [ElementUI.Pure]
    get => Current == Language.Korean;
  }

  /// <summary>Goes up with each change, for what wrote words and compares later.</summary>
  public static int Version { get; private set; }

  /// <summary>Raised after the language actually changes.</summary>
  public static event Action Changed;

  public static void Use(Language language)
  {
    if (Current == language)
      return;
    Current = language;
    Version++;
    Changed?.Invoke();
  }
}
