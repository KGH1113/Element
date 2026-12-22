using Element.Presentation.Localization;

namespace Element.Presentation.Overlay.Values;

/// <summary>The words of the overlay's label values, in the language shown now.</summary>
internal static class OverlayLocalization
{
  public static OverlayLabels Current =>
    Locale.Korean
      ? new OverlayLabels("진행도", "절대 정확도", "음악 시간", "맵 시간")
      : new OverlayLabels("Progress", "XAccuracy", "Music Time", "Map Time");
}
