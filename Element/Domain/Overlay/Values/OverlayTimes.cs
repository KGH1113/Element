using System.Globalization;
using System.Text;

namespace Element.Domain.Overlay.Values;

/// <summary>
/// Times as people write them. A time is a number of seconds; typed, it is
/// hours, minutes and seconds joined by colons ("14:30:00", "1:27",
/// "0:00.250"), and written out by "시각 쓰기" it is always HH:MM:SS of the
/// day.
/// </summary>
internal static class OverlayTimes
{
  private const double Day = 24 * 60 * 60;

  /// <summary>
  /// The seconds a typed time stands for: the last part is seconds (with
  /// decimals), the one before minutes, the one before that hours. A part
  /// may be empty while it is typed ("1:" is a minute). False for anything
  /// else, such as two points or a fourth part.
  /// </summary>
  public static bool TryParse(string typed, out double seconds)
  {
    seconds = 0;
    if (string.IsNullOrEmpty(typed))
      return false;
    string[] parts = typed.Split(':');
    if (parts.Length > 3)
      return false;
    double total = 0;
    for (int i = 0; i < parts.Length; i++)
    {
      string part = parts[i];
      bool last = i == parts.Length - 1;
      double value = 0;
      if (part.Length > 0)
      {
        // Only the seconds may have decimals.
        if (!last && part.IndexOf('.') >= 0)
          return false;
        if (part == ".")
          value = 0;
        else if (!double.TryParse(part, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value))
          return false;
      }
      total = total * 60 + value;
    }
    seconds = total;
    return !double.IsNaN(seconds) && !double.IsInfinity(seconds);
  }

  /// <summary>Appends <paramref name="seconds"/> as the time of day it reads, HH:MM:SS, cut to the whole second.</summary>
  public static StringBuilder AppendClock(this StringBuilder output, double seconds)
  {
    if (double.IsNaN(seconds) || double.IsInfinity(seconds))
      return output.Append("--:--:--");
    double day = seconds % Day;
    if (day < 0)
      day += Day;
    long whole = (long)System.Math.Floor(day);
    Two(output, whole / 3600).Append(':');
    Two(output, whole / 60 % 60).Append(':');
    return Two(output, whole % 60);
  }

  // These fields are always 0..59. Append(long) creates a string on Unity Mono.
  private static StringBuilder Two(StringBuilder output, long value) =>
    output.Append((char)('0' + value / 10)).Append((char)('0' + value % 10));
}
