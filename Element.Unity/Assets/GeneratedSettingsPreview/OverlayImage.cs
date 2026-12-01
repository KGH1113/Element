using Element.Domain.Overlay.Images;
using UnityEngine;

namespace Element.Presentation.Overlay.Images
{

/// <summary>
/// One image as drawn: its texture (with a clear ring around the picture and
/// its smaller levels), where it draws for the key viewers, and its small
/// picture for the image list.
/// </summary>
internal sealed class OverlayImage
{
  public OverlayImage(string name) => Name = name;

  public string Name { get; }

  public OverlayImageStatus Status { get; internal set; } = OverlayImageStatus.Loading;

  /// <summary>The picture with a clear pixel around it; null until it is ready.</summary>
  public Texture2D Texture { get; internal set; }

  /// <summary>Its small picture for the image list; null until it was read once.</summary>
  public Texture2D Thumbnail { get; internal set; }

  /// <summary>The picture's size in pixels as drawn from, without the ring.</summary>
  public int Width { get; internal set; }

  public int Height { get; internal set; }

  /// <summary>Where it draws, small; null until it is ready.</summary>
  public OverlayImageMask Mask { get; internal set; }

  public bool Ready => Status == OverlayImageStatus.Ready && Texture != null;

  /// <summary>
  /// The texture coordinate of a point of the picture (0 to 1 across, v up):
  /// inside the ring, so the ring is what shows past the picture.
  /// </summary>
  public Vector2 Uv(float u, float v)
  {
    if (Texture == null)
      return Vector2.zero;
    return new Vector2((1 + u * Width) / (Width + 2), (1 + v * Height) / (Height + 2));
  }
}

}
