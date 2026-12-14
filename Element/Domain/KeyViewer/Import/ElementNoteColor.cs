using System;
using System.Globalization;
using UnityEngine;

namespace Element.Domain.KeyViewer.Import;

/// <summary>
/// Reads the CSS colors ElementNote saves: "#RGB", "#RGBA", "#RRGGBB",
/// "#RRGGBBAA", "rgb(…)", "rgba(…)", "transparent" and a few names.
/// </summary>
internal static class ElementNoteColor
{
  public static bool TryParse(string text, out Color color)
  {
    color = Color.clear;
    if (string.IsNullOrWhiteSpace(text))
      return false;
    string value = text.Trim().ToLowerInvariant();
    switch (value)
    {
      case "transparent":
        color = Color.clear;
        return true;
      case "white":
        color = Color.white;
        return true;
      case "black":
        color = Color.black;
        return true;
    }
    if (value[0] == '#')
      return TryHex(value.Substring(1), out color);
    if (value.StartsWith("rgb", StringComparison.Ordinal))
      return TryRgb(value, out color);
    return false;
  }

  private static bool TryHex(string hex, out Color color)
  {
    color = Color.clear;
    if (hex.Length == 3 || hex.Length == 4)
    {
      string wide = string.Empty;
      foreach (char c in hex)
        wide += new string(c, 2);
      hex = wide;
    }
    if (hex.Length != 6 && hex.Length != 8)
      return false;
    if (!uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint bits))
      return false;
    if (hex.Length == 6)
      bits = (bits << 8) | 0xFF;
    color = new Color(
      ((bits >> 24) & 0xFF) / 255f,
      ((bits >> 16) & 0xFF) / 255f,
      ((bits >> 8) & 0xFF) / 255f,
      (bits & 0xFF) / 255f
    );
    return true;
  }

  private static bool TryRgb(string value, out Color color)
  {
    color = Color.clear;
    int open = value.IndexOf('(');
    int close = value.LastIndexOf(')');
    if (open < 0 || close <= open)
      return false;
    string[] parts = value
      .Substring(open + 1, close - open - 1)
      .Replace('/', ',')
      .Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
    if (parts.Length != 3 && parts.Length != 4)
      return false;
    float[] channels = new float[4];
    channels[3] = 1f;
    for (int i = 0; i < parts.Length; i++)
    {
      string part = parts[i];
      bool percent = part.EndsWith("%", StringComparison.Ordinal);
      if (
        !float.TryParse(
          percent ? part.TrimEnd('%') : part,
          NumberStyles.Float,
          CultureInfo.InvariantCulture,
          out float number
        )
      )
        return false;
      if (i < 3)
        channels[i] = percent ? number / 100f : number / 255f;
      else
        channels[i] = percent ? number / 100f : number;
    }
    color = new Color(Clamp(channels[0]), Clamp(channels[1]), Clamp(channels[2]), Clamp(channels[3]));
    return true;
  }

  private static float Clamp(float value) =>
    value < 0 ? 0
    : value > 1 ? 1
    : value;
}
