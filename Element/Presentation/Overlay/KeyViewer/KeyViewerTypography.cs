using TMPro;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// How a key viewer's letters are spaced so they sit as ElementNote's do. A
/// browser makes a font bold without moving the letters apart; TextMesh Pro
/// does, by the font asset's bold spacing (7 hundredths of an em a letter),
/// unless the asset has a bold face of its own to draw bold with.
/// </summary>
internal static class KeyViewerTypography
{
  // TextMesh Pro's weight table counts in hundreds: 700 is bold.
  private const int BoldWeight = 7;

  /// <summary>
  /// The extra letter spacing (in TextMesh Pro's hundredths of an em) that
  /// takes back the bold spacing of text drawn bold in <paramref name="font"/>;
  /// 0 when it isn't bold or the font draws bold with a face of its own.
  /// </summary>
  public static float Tracking(TMP_FontAsset font, bool bold, bool italic)
  {
    if (!bold || font == null)
      return 0;
    TMP_FontWeightPair[] table = font.fontWeightTable;
    if (table != null && table.Length > BoldWeight)
    {
      TMP_FontAsset face = italic ? table[BoldWeight].italicTypeface : table[BoldWeight].regularTypeface;
      if (face != null)
        return 0;
    }
    return -font.boldSpacing;
  }
}
