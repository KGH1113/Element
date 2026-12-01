using System.Collections.Generic;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Images
{

/// <summary>
/// The checkerboard drawn behind a picture's see-through parts, as a texture
/// as large as its frame (cells of a fixed size, so every frame shows the
/// same squares). Made once per size and kept.
/// </summary>
internal static class ImageChecker
{
  // Pixels per square, at twice the frame's units so they stay sharp on a large screen.
  private const int Cell = 12;

  private static readonly Color32 Light = new(72, 72, 76, 255),
    Dark = new(52, 52, 56, 255);

  private static readonly Dictionary<long, Texture2D> Made = new();

  /// <summary>A checkerboard for a frame of <paramref name="width"/> × <paramref name="height"/> units.</summary>
  public static Texture2D Of(float width, float height)
  {
    int w = Mathf.Max(2, Mathf.RoundToInt(width * 2)),
      h = Mathf.Max(2, Mathf.RoundToInt(height * 2));
    long key = ((long)w << 32) | (uint)h;
    if (Made.TryGetValue(key, out Texture2D made) && made != null)
      return made;
    Color32[] pixels = new Color32[w * h];
    for (int y = 0; y < h; y++)
    for (int x = 0; x < w; x++)
      pixels[y * w + x] = ((x / Cell) + (y / Cell)) % 2 == 0 ? Light : Dark;
    Texture2D texture = new(w, h, TextureFormat.RGBA32, false)
    {
      name = "Element image checker",
      filterMode = FilterMode.Point,
      wrapMode = TextureWrapMode.Clamp,
      hideFlags = HideFlags.DontSave,
    };
    texture.SetPixels32(pixels);
    texture.Apply(false, true);
    Made[key] = texture;
    return texture;
  }
}

}
