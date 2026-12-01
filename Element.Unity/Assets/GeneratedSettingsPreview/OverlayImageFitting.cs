using System;
using Element.Configuration.Overlay;

namespace Element.Domain.Overlay.Images
{

/// <summary>
/// Where an image of <c>imageWidth × imageHeight</c> pixels sits in a box,
/// in the box's own units with y down: centered and as large as fits, as
/// small as covers it, or stretched to it.
/// </summary>
internal static class OverlayImageFitting
{
  public static void Frame(
    OverlayImageFit fit,
    float boxWidth,
    float boxHeight,
    float imageWidth,
    float imageHeight,
    out float x,
    out float y,
    out float width,
    out float height
  )
  {
    x = y = 0;
    width = boxWidth;
    height = boxHeight;
    if (fit == OverlayImageFit.Stretch || imageWidth <= 0 || imageHeight <= 0 || boxWidth <= 0 || boxHeight <= 0)
      return;
    float across = boxWidth / imageWidth,
      down = boxHeight / imageHeight;
    float scale = fit == OverlayImageFit.Fill ? Math.Max(across, down) : Math.Min(across, down);
    width = imageWidth * scale;
    height = imageHeight * scale;
    x = (boxWidth - width) * .5f;
    y = (boxHeight - height) * .5f;
  }

  /// <summary>
  /// A new image's box: its own size in pixels as reference units, brought
  /// down so its longer side is at most <paramref name="longest"/>.
  /// </summary>
  public static void StartSize(float imageWidth, float imageHeight, float longest, out float width, out float height)
  {
    width = Math.Max(1, imageWidth);
    height = Math.Max(1, imageHeight);
    float scale = Math.Min(1, longest / Math.Max(width, height));
    width = Math.Max(1, (float)Math.Round(width * scale));
    height = Math.Max(1, (float)Math.Round(height * scale));
  }
}

}
