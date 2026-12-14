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

  /// <summary>The settings ElementNoteMod reads for a viewer of <paramref name="limb"/> (<see cref="Hand"/> or <see cref="Foot"/>).</summary>
  public static OverlayModSettings Settings(string limb) =>
    new()
    {
      // ElementNoteMod's own setting: 0 for the hand, 1 for the foot.
      Data = "{\"Limb\":" + (limb == Foot ? 1 : 0) + "}",
      Width = PlaceholderWidth,
      Height = PlaceholderHeight,
      KoreanName = limb == Foot ? "ElementNote 발 키뷰어" : "ElementNote 손 키뷰어",
      EnglishName = limb == Foot ? "ElementNote foot viewer" : "ElementNote hand viewer",
    };
}
