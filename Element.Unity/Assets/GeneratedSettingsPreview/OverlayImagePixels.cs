namespace Element.Domain.Overlay.Images
{

/// <summary>
/// A picture as RGBA bytes with straight (not premultiplied) alpha, its rows
/// from the bottom up as Unity keeps textures.
/// </summary>
internal sealed class OverlayImagePixels
{
  public OverlayImagePixels(int width, int height, byte[] rgba)
  {
    Width = width;
    Height = height;
    Rgba = rgba;
  }

  public OverlayImagePixels(int width, int height)
    : this(width, height, new byte[width * height * 4]) { }

  public int Width { get; }

  public int Height { get; }

  public byte[] Rgba { get; }

  public byte AlphaAt(int x, int y) => Rgba[(y * Width + x) * 4 + 3];
}

}
