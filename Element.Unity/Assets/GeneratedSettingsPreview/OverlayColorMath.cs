using System;
using Element.Domain.Overlay.Gradient;

namespace Element.Domain.Overlay.Functions
{

/// <summary>Colors read from #RRGGBB and turned around their hue, without allocating.</summary>
internal static class OverlayColorMath
{
  /// <summary>"#RRGGBB" as a color; false when it isn't one.</summary>
  public static bool TryHex(string hex, out OverlayRgba color)
  {
    color = default;
    if (hex == null || hex.Length != 7 || hex[0] != '#')
      return false;
    int value = 0;
    for (int i = 1; i < 7; i++)
    {
      int digit = Digit(hex[i]);
      if (digit < 0)
        return false;
      value = value * 16 + digit;
    }
    color = new OverlayRgba(((value >> 16) & 255) / 255f, ((value >> 8) & 255) / 255f, (value & 255) / 255f, 1);
    return true;
  }

  /// <summary>Whether two colors are the same as #RRGGBB writes them.</summary>
  public static bool Same(OverlayRgba a, OverlayRgba b) => Byte(a.R) == Byte(b.R) && Byte(a.G) == Byte(b.G) && Byte(a.B) == Byte(b.B);

  /// <summary>
  /// <paramref name="color"/> with its hue turned by <paramref name="turn"/>
  /// degrees and its saturation and brightness at <paramref name="saturation"/>
  /// and <paramref name="brightness"/> percent of what they were.
  /// </summary>
  public static OverlayRgba Tone(OverlayRgba color, double turn, double saturation, double brightness)
  {
    ToHsv(color, out double h, out double s, out double v);
    h = ((h + turn) % 360 + 360) % 360;
    s = Clamp01(s * saturation / 100);
    v = Clamp01(v * brightness / 100);
    return FromHsv(h, s, v, color.A);
  }

  private static void ToHsv(OverlayRgba color, out double h, out double s, out double v)
  {
    double r = color.R,
      g = color.G,
      b = color.B;
    double max = Math.Max(r, Math.Max(g, b)),
      min = Math.Min(r, Math.Min(g, b)),
      delta = max - min;
    v = max;
    s = max <= 0 ? 0 : delta / max;
    if (delta <= 1e-9)
      h = 0;
    else if (max == r)
      h = 60 * (((g - b) / delta) % 6);
    else if (max == g)
      h = 60 * ((b - r) / delta + 2);
    else
      h = 60 * ((r - g) / delta + 4);
    if (h < 0)
      h += 360;
  }

  private static OverlayRgba FromHsv(double h, double s, double v, float alpha)
  {
    double c = v * s,
      x = c * (1 - Math.Abs(h / 60 % 2 - 1)),
      m = v - c;
    double r,
      g,
      b;
    if (h < 60)
      (r, g, b) = (c, x, 0);
    else if (h < 120)
      (r, g, b) = (x, c, 0);
    else if (h < 180)
      (r, g, b) = (0, c, x);
    else if (h < 240)
      (r, g, b) = (0, x, c);
    else if (h < 300)
      (r, g, b) = (x, 0, c);
    else
      (r, g, b) = (c, 0, x);
    return new OverlayRgba((float)(r + m), (float)(g + m), (float)(b + m), alpha);
  }

  private static double Clamp01(double value) => value < 0 ? 0 : value > 1 ? 1 : value;

  private static int Byte(float channel) => Math.Max(0, Math.Min(255, (int)Math.Round(channel * 255)));

  private static int Digit(char c) =>
    c >= '0' && c <= '9' ? c - '0'
    : c >= 'a' && c <= 'f' ? c - 'a' + 10
    : c >= 'A' && c <= 'F' ? c - 'A' + 10
    : -1;
}

}
