using System;
using System.Globalization;
using UnityEngine;

namespace Element.Infrastructure.Storage.KeyViewer;

/// <summary>CSS colors stored by the preset exporters, independent of the machine's decimal separator.</summary>
internal static class NotePresetColor
{
  public static bool TryRead(string raw, out Color color)
  {
    color = Color.clear;
    string text = raw.Trim().ToLowerInvariant();
    if (text == "transparent")
      return true;
    if (text == "white" || text == "black")
    {
      color = text == "white" ? Color.white : Color.black;
      return true;
    }
    if (text.StartsWith("#", StringComparison.Ordinal))
      return Hex(text.Substring(1), out color);
    if (
      !(text.StartsWith("rgb(", StringComparison.Ordinal) || text.StartsWith("rgba(", StringComparison.Ordinal))
      || !text.EndsWith(")", StringComparison.Ordinal)
    )
      return false;
    int first = text.IndexOf('(') + 1;
    var parts = text.Substring(first, text.Length - first - 1)
      .Split(new[] { ' ', ',', '/', '\t' }, StringSplitOptions.RemoveEmptyEntries);
    if (parts.Length < 3 || parts.Length > 4)
      return false;
    color = Color.white;
    for (int i = 0; i < parts.Length; i++)
    {
      string part = parts[i];
      bool percent = part.EndsWith("%", StringComparison.Ordinal);
      if (
        !float.TryParse(
          percent ? part.Substring(0, part.Length - 1) : part,
          NumberStyles.Float,
          CultureInfo.InvariantCulture,
          out float number
        )
        || float.IsNaN(number)
        || float.IsInfinity(number)
      )
        return false;
      color[i] = Math.Clamp(
        number
          / (
            percent ? 100
            : i == 3 ? 1
            : 255
          ),
        0f,
        1f
      );
    }
    return true;
  }

  private static bool Hex(string digits, out Color color)
  {
    color = Color.clear;
    if (digits.Length is 3 or 4)
    {
      string doubled = "";
      foreach (char digit in digits)
        doubled += new string(digit, 2);
      digits = doubled;
    }
    if (digits.Length == 6)
      digits += "ff";
    if (
      digits.Length != 8
      || !uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint bits)
    )
      return false;
    color = new Color(
      (bits >> 24) / 255f,
      ((bits >> 16) & 255) / 255f,
      ((bits >> 8) & 255) / 255f,
      (bits & 255) / 255f
    );
    return true;
  }
}
