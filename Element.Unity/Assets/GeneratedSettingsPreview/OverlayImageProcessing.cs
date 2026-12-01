using System;

namespace Element.Domain.Overlay.Images
{

/// <summary>
/// Readies a decoded picture to be drawn: brought down to the size it is drawn
/// from, the colors of its clear pixels taken from their visible neighbours
/// (so filtering never pulls black or white fringes into its edges), a clear
/// ring around it (so a box larger than the picture shows nothing past it),
/// and smaller levels averaged by alpha. Plain arrays only: it runs on a
/// worker thread.
/// </summary>
internal static class OverlayImageProcessing
{
  // Clear pixels this far from a visible one take its color; beyond, the picture's average.
  private const int BleedPasses = 4;

  // Cells of the key viewers' mask: at most this many on the longer side.
  private const int MaskSide = 512;

  public static OverlayImagePrepared Prepare(OverlayImagePixels decoded)
  {
    OverlayImagePixels drawn = Shrink(decoded, OverlayImageFiles.DrawnSide);
    Bleed(drawn);
    OverlayImagePrepared prepared = new() { Width = drawn.Width, Height = drawn.Height };
    OverlayImagePixels level = Pad(drawn);
    prepared.Levels.Add(level);
    while (level.Width > 1 || level.Height > 1)
    {
      level = Half(level);
      prepared.Levels.Add(level);
    }
    prepared.Mask = Mask(drawn, MaskSide);
    prepared.Thumbnail = Shrink(drawn, OverlayImageFiles.ThumbnailSide);
    return prepared;
  }

  /// <summary>
  /// The picture with its longer side at most <paramref name="longest"/>: each
  /// pixel the alpha-weighted average of the ones it covers. The same picture
  /// when it is small enough.
  /// </summary>
  public static OverlayImagePixels Shrink(OverlayImagePixels source, int longest)
  {
    int side = Math.Max(source.Width, source.Height);
    if (side <= longest)
      return source;
    double scale = (double)longest / side;
    int width = Math.Max(1, (int)Math.Round(source.Width * scale));
    int height = Math.Max(1, (int)Math.Round(source.Height * scale));
    OverlayImagePixels target = new(width, height);
    byte[] from = source.Rgba,
      to = target.Rgba;
    for (int y = 0; y < height; y++)
    {
      int top = y * source.Height / height,
        bottom = Math.Max(top + 1, (y + 1) * source.Height / height);
      for (int x = 0; x < width; x++)
      {
        int left = x * source.Width / width,
          right = Math.Max(left + 1, (x + 1) * source.Width / width);
        long r = 0,
          g = 0,
          b = 0,
          a = 0,
          plainR = 0,
          plainG = 0,
          plainB = 0;
        int count = 0;
        for (int sy = top; sy < bottom; sy++)
        for (int sx = left; sx < right; sx++)
        {
          int at = (sy * source.Width + sx) * 4;
          int alpha = from[at + 3];
          r += from[at] * alpha;
          g += from[at + 1] * alpha;
          b += from[at + 2] * alpha;
          a += alpha;
          plainR += from[at];
          plainG += from[at + 1];
          plainB += from[at + 2];
          count++;
        }
        Average(to, (y * width + x) * 4, r, g, b, a, plainR, plainG, plainB, count);
      }
    }
    return target;
  }

  /// <summary>
  /// Gives every clear pixel the color of the visible pixels next to it, a ring
  /// at a time; those further away take the average visible color. Alpha stays.
  /// </summary>
  public static void Bleed(OverlayImagePixels image)
  {
    int width = image.Width,
      height = image.Height;
    byte[] rgba = image.Rgba;
    // 2: visible, 1: colored by a pass, 0: not yet.
    byte[] known = new byte[width * height];
    long sumR = 0,
      sumG = 0,
      sumB = 0,
      visible = 0;
    for (int i = 0; i < known.Length; i++)
      if (rgba[i * 4 + 3] > 0)
      {
        known[i] = 2;
        sumR += rgba[i * 4];
        sumG += rgba[i * 4 + 1];
        sumB += rgba[i * 4 + 2];
        visible++;
      }
    if (visible == known.Length)
      return;
    int[] next = new int[known.Length];
    for (int pass = 0; pass < BleedPasses; pass++)
    {
      int found = 0;
      for (int y = 0; y < height; y++)
      for (int x = 0; x < width; x++)
      {
        int i = y * width + x;
        if (known[i] != 0)
          continue;
        int r = 0,
          g = 0,
          b = 0,
          n = 0;
        for (int dy = -1; dy <= 1; dy++)
        {
          int ny = y + dy;
          if (ny < 0 || ny >= height)
            continue;
          for (int dx = -1; dx <= 1; dx++)
          {
            int nx = x + dx;
            if (nx < 0 || nx >= width || (dx == 0 && dy == 0))
              continue;
            int j = ny * width + nx;
            if (known[j] == 0)
              continue;
            r += rgba[j * 4];
            g += rgba[j * 4 + 1];
            b += rgba[j * 4 + 2];
            n++;
          }
        }
        if (n == 0)
          continue;
        rgba[i * 4] = (byte)(r / n);
        rgba[i * 4 + 1] = (byte)(g / n);
        rgba[i * 4 + 2] = (byte)(b / n);
        next[found++] = i;
      }
      if (found == 0)
        break;
      // Marked after the pass, so each ring reads only the rings before it.
      for (int k = 0; k < found; k++)
        known[next[k]] = 1;
    }
    byte averageR = (byte)(visible > 0 ? sumR / visible : 0),
      averageG = (byte)(visible > 0 ? sumG / visible : 0),
      averageB = (byte)(visible > 0 ? sumB / visible : 0);
    for (int i = 0; i < known.Length; i++)
      if (known[i] == 0)
      {
        rgba[i * 4] = averageR;
        rgba[i * 4 + 1] = averageG;
        rgba[i * 4 + 2] = averageB;
      }
  }

  /// <summary>The picture with a clear pixel all around, colored like the edge beside it.</summary>
  public static OverlayImagePixels Pad(OverlayImagePixels image)
  {
    int width = image.Width + 2,
      height = image.Height + 2;
    OverlayImagePixels padded = new(width, height);
    byte[] from = image.Rgba,
      to = padded.Rgba;
    for (int y = 0; y < height; y++)
    {
      int sy = Math.Min(Math.Max(y - 1, 0), image.Height - 1);
      for (int x = 0; x < width; x++)
      {
        int sx = Math.Min(Math.Max(x - 1, 0), image.Width - 1);
        int source = (sy * image.Width + sx) * 4,
          target = (y * width + x) * 4;
        to[target] = from[source];
        to[target + 1] = from[source + 1];
        to[target + 2] = from[source + 2];
        bool ring = x == 0 || y == 0 || x == width - 1 || y == height - 1;
        to[target + 3] = ring ? (byte)0 : from[source + 3];
      }
    }
    return padded;
  }

  /// <summary>The next smaller level: each pixel the alpha-weighted average of the two by two under it.</summary>
  public static OverlayImagePixels Half(OverlayImagePixels level)
  {
    int width = Math.Max(1, level.Width / 2),
      height = Math.Max(1, level.Height / 2);
    OverlayImagePixels half = new(width, height);
    byte[] from = level.Rgba,
      to = half.Rgba;
    for (int y = 0; y < height; y++)
    for (int x = 0; x < width; x++)
    {
      long r = 0,
        g = 0,
        b = 0,
        a = 0,
        plainR = 0,
        plainG = 0,
        plainB = 0;
      int count = 0;
      for (int dy = 0; dy < 2; dy++)
      for (int dx = 0; dx < 2; dx++)
      {
        int sx = Math.Min(x * 2 + dx, level.Width - 1),
          sy = Math.Min(y * 2 + dy, level.Height - 1);
        int at = (sy * level.Width + sx) * 4;
        int alpha = from[at + 3];
        r += from[at] * alpha;
        g += from[at + 1] * alpha;
        b += from[at + 2] * alpha;
        a += alpha;
        plainR += from[at];
        plainG += from[at + 1];
        plainB += from[at + 2];
        count++;
      }
      Average(to, (y * width + x) * 4, r, g, b, a, plainR, plainG, plainB, count);
    }
    return half;
  }

  /// <summary>Each cell the most opaque alpha under it, at most <paramref name="longest"/> cells on the longer side.</summary>
  public static OverlayImageMask Mask(OverlayImagePixels image, int longest)
  {
    int side = Math.Max(image.Width, image.Height);
    double scale = side <= longest ? 1 : (double)longest / side;
    int width = Math.Max(1, (int)Math.Ceiling(image.Width * scale));
    int height = Math.Max(1, (int)Math.Ceiling(image.Height * scale));
    byte[] alpha = new byte[width * height];
    for (int y = 0; y < image.Height; y++)
    {
      int cy = Math.Min(height - 1, (int)(y * scale));
      for (int x = 0; x < image.Width; x++)
      {
        int cx = Math.Min(width - 1, (int)(x * scale));
        byte a = image.Rgba[(y * image.Width + x) * 4 + 3];
        int cell = cy * width + cx;
        if (a > alpha[cell])
          alpha[cell] = a;
      }
    }
    return new OverlayImageMask(width, height, alpha);
  }

  // A pixel from sums: colors weighted by alpha while any shows, plain averages under clear ones.
  private static void Average(
    byte[] to,
    int at,
    long r,
    long g,
    long b,
    long a,
    long plainR,
    long plainG,
    long plainB,
    int count
  )
  {
    if (a > 0)
    {
      to[at] = (byte)(r / a);
      to[at + 1] = (byte)(g / a);
      to[at + 2] = (byte)(b / a);
    }
    else
    {
      to[at] = (byte)(plainR / count);
      to[at + 1] = (byte)(plainG / count);
      to[at + 2] = (byte)(plainB / count);
    }
    to[at + 3] = (byte)((a + count / 2) / count);
  }
}

}
