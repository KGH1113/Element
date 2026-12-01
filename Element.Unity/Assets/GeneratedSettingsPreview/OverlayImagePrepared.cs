using System.Collections.Generic;

namespace Element.Domain.Overlay.Images
{

/// <summary>
/// A picture made ready to draw, away from the game's thread: its levels from
/// full size down to one pixel, each with a clear ring around it, its alpha
/// mask and its small picture for the image list.
/// </summary>
internal sealed class OverlayImagePrepared
{
  /// <summary>The picture's own size, before the ring.</summary>
  public int Width;

  public int Height;

  /// <summary>Level 0 is the picture with its ring; each next one is half as large.</summary>
  public readonly List<OverlayImagePixels> Levels = new();

  public OverlayImageMask Mask;

  public OverlayImagePixels Thumbnail;
}

}
