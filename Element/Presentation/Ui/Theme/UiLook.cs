using System;
using Element.Presentation.Localization;

namespace Element.Presentation.Ui.Theme;

/// <summary>
/// What a screen was drawn with, the highlight color and the language: one
/// drawn with others than <see cref="Now"/> is drawn again.
/// </summary>
internal readonly struct UiLook : IEquatable<UiLook>
{
  private readonly int _theme;
  private readonly int _language;

  private UiLook(int theme, int language)
  {
    _theme = theme;
    _language = language;
  }

  // One up from the versions, so the default value, drawn with nothing, is never current.
  public static UiLook Now => new(UiTheme.Version + 1, Locale.Version + 1);

  public bool IsCurrent => Equals(Now);

  /// <summary>Whether its words are in the language shown now, whatever its color.</summary>
  public bool SpeaksNow => _language == Locale.Version + 1;

  public bool Equals(UiLook other) => _theme == other._theme && _language == other._language;

  public override bool Equals(object obj) => obj is UiLook other && Equals(other);

  public override int GetHashCode() => _theme * 397 ^ _language;
}
