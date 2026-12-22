using System;
using System.Globalization;

namespace Element.Domain.Overlay.Gradient;

/// <summary>A color with straight alpha, each channel 0–1.</summary>
public readonly struct OverlayRgba
{
  public readonly float R,
    G,
    B,
    A;

  public OverlayRgba(float r, float g, float b, float a)
  {
    R = r;
    G = g;
    B = b;
    A = a;
  }

  public OverlayRgba WithAlpha(float a) => new(R, G, B, a);

  /// <summary>"#RRGGBB" or "RRGGBB"; white when it can't be read.</summary>
  public static OverlayRgba Parse(string hex, float alpha = 1)
  {
    if (!string.IsNullOrEmpty(hex))
    {
      ReadOnlySpan<char> digits = hex.AsSpan(hex[0] == '#' ? 1 : 0);
      if (
        digits.Length == 6
        && int.TryParse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int value)
      )
        return new OverlayRgba(((value >> 16) & 255) / 255f, ((value >> 8) & 255) / 255f, (value & 255) / 255f, alpha);
    }
    return new OverlayRgba(1, 1, 1, alpha);
  }

  // A color may be written into a profile and drawn in several elements on
  // the same frame. Keep a small fixed palette, even for continuous gradients.
  [ThreadStatic]
  private static (int Rgb, string Text)[] _palette;

  public string ToHex()
  {
    static int Byte(float channel) => Math.Max(0, Math.Min(255, (int)Math.Round(channel * 255)));
    int rgb = (Byte(R) << 16) | (Byte(G) << 8) | Byte(B);
    _palette ??= new (int, string)[64];
    // Mix high and low bits so a change to any one channel affects the slot.
    ref var entry = ref _palette[unchecked((uint)rgb * 2654435769u) >> 26];
    if (entry.Rgb == rgb && entry.Text != null)
      return entry.Text;
    string hex = string.Create(
      7,
      rgb,
      static (span, value) =>
      {
        span[0] = '#';
        for (int i = 6; i > 0; i--)
        {
          span[i] = "0123456789ABCDEF"[value & 15];
          value >>= 4;
        }
      }
    );
    entry = (rgb, hex);
    return hex;
  }
}
