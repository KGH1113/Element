using System.Globalization;
using Element.Configuration.Overlay;

namespace Element.Domain.ElementNoteMod;

/// <summary>
/// ElementNoteMod's in-game viewer as an overlay element: the one place that
/// names its kind and the settings it starts with, so the old ElementNote
/// viewers become it.
/// </summary>
internal static class ElementNoteModViewer
{
  /// <summary>The element kind ElementNoteMod registers through ElementKit ("ModId/key").</summary>
  public const string TemplateId = "ElementNoteMod/viewer";

  public const string Hand = "hand";
  public const string Foot = "foot";

  // What Element's editor shows while ElementNoteMod isn't loaded yet: the
  // box the old viewer started in (430 × 270 points at 1080p) and its name.
  private const float PlaceholderWidth = 430,
    PlaceholderHeight = 270;

  /// <summary>
  /// The settings ElementNoteMod reads for a viewer of <paramref name="limb"/>
  /// (<see cref="Hand"/> or <see cref="Foot"/>) moved from an old ElementNote
  /// viewer whose Scale was <paramref name="legacyScale"/>.
  /// </summary>
  /// <remarks>
  /// The old Scale counted the page's CSS pixels in desktop units (points or
  /// DIPs), which only the side that shows the page knows. ElementNoteMod works
  /// out the scale players saw the first time it has the page, keeps it as the
  /// element's scale through ElementKit, and drops LegacyScale.
  /// </remarks>
  public static OverlayModSettings Settings(string limb, float legacyScale) =>
    new()
    {
      // ElementNoteMod's own settings: 0 for the hand, 1 for the foot.
      Data =
        "{\"Limb\":"
        + (limb == Foot ? 1 : 0)
        + ",\"LegacyScale\":"
        + legacyScale.ToString("R", CultureInfo.InvariantCulture)
        + "}",
      Width = PlaceholderWidth,
      Height = PlaceholderHeight,
      // Data written for another mod, not a text Element shows: a mod element keeps
      // both names, as mods give them with [Element("key", "한국어", "English")].
      KoreanName = limb == Foot ? "ElementNote 발 키뷰어" : "ElementNote 손 키뷰어",
      EnglishName = limb == Foot ? "ElementNote foot key viewer" : "ElementNote hand key viewer",
    };
}
