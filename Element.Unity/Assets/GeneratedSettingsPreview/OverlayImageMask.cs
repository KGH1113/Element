namespace Element.Domain.Overlay.Images
{

/// <summary>
/// Where a picture draws, small: each cell holds the most opaque alpha of the
/// pixels it covers, rows from the bottom up. The key viewers behind an image
/// leave out the cells that are drawn.
/// </summary>
internal sealed class OverlayImageMask
{
  public OverlayImageMask(int width, int height, byte[] alpha)
  {
    Width = width;
    Height = height;
    Alpha = alpha;
  }

  public int Width { get; }

  public int Height { get; }

  public byte[] Alpha { get; }

  /// <summary>
  /// The alpha at <paramref name="u"/>, <paramref name="v"/> (0 to 1 across the
  /// picture, v up); 0 outside it.
  /// </summary>
  public byte At(float u, float v)
  {
    if (u < 0 || v < 0 || u >= 1 || v >= 1)
      return 0;
    int x = (int)(u * Width),
      y = (int)(v * Height);
    return Alpha[y * Width + x];
  }
}

}
