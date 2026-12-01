using System;
using System.IO;

namespace Element.Domain.Overlay.Images
{

/// <summary>
/// Which files can be images, and how large one may be. The size is read from
/// the file's head before anything is decoded, so a huge picture is turned
/// away without taking the memory it would need.
/// </summary>
internal static class OverlayImageFiles
{
  /// <summary>The image files the dialog offers and the folder takes, without the dot.</summary>
  public static readonly string[] Extensions = { "png", "jpg", "jpeg" };

  /// <summary>A file larger than this is not read.</summary>
  public const long MostBytes = 32L * 1024 * 1024;

  /// <summary>A picture wider or taller than this is not read.</summary>
  public const int MostSide = 8192;

  /// <summary>A picture with more pixels than this is not read.</summary>
  public const long MostPixels = 24L * 1024 * 1024;

  /// <summary>The longest side an image is drawn from; larger ones are brought down to it once.</summary>
  public const int DrawnSide = 2048;

  /// <summary>The longest side of an image's picture in the library.</summary>
  public const int ThumbnailSide = 128;

  public static bool IsImageName(string name)
  {
    string extension = Path.GetExtension(name ?? string.Empty);
    if (string.IsNullOrEmpty(extension))
      return false;
    extension = extension.Substring(1);
    foreach (string image in Extensions)
      if (string.Equals(extension, image, StringComparison.OrdinalIgnoreCase))
        return true;
    return false;
  }

  /// <summary>
  /// The picture's size from the head of a PNG or JPEG file; false when the
  /// bytes are neither, or the head is cut short.
  /// </summary>
  public static bool TryReadSize(byte[] head, int length, out int width, out int height)
  {
    width = height = 0;
    if (head == null)
      return false;
    length = Math.Min(length, head.Length);
    // PNG: the signature, then IHDR with the width and height big-endian.
    if (
      length >= 24
      && head[0] == 0x89
      && head[1] == (byte)'P'
      && head[2] == (byte)'N'
      && head[3] == (byte)'G'
      && head[12] == (byte)'I'
      && head[13] == (byte)'H'
      && head[14] == (byte)'D'
      && head[15] == (byte)'R'
    )
    {
      width = BigEndian(head, 16, 4);
      height = BigEndian(head, 20, 4);
      return width > 0 && height > 0;
    }
    // JPEG: segments from the start marker until a frame header (SOF) gives the size.
    if (length < 4 || head[0] != 0xFF || head[1] != 0xD8)
      return false;
    int at = 2;
    while (at + 9 < length)
    {
      if (head[at] != 0xFF)
        return false;
      byte marker = head[at + 1];
      // Fill bytes before a marker.
      if (marker == 0xFF)
      {
        at++;
        continue;
      }
      int size = BigEndian(head, at + 2, 2);
      bool frame = marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC;
      if (frame)
      {
        height = BigEndian(head, at + 5, 2);
        width = BigEndian(head, at + 7, 2);
        return width > 0 && height > 0;
      }
      if (size < 2)
        return false;
      at += 2 + size;
    }
    return false;
  }

  /// <summary>Whether a picture this large is read at all.</summary>
  public static bool Fits(int width, int height) =>
    width > 0 && height > 0 && width <= MostSide && height <= MostSide && (long)width * height <= MostPixels;

  private static int BigEndian(byte[] bytes, int at, int count)
  {
    int value = 0;
    for (int i = 0; i < count; i++)
      value = (value << 8) | bytes[at + i];
    return value;
  }
}

}
