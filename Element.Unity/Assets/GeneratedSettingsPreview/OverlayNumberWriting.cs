using System;
using System.Text;

namespace Element.Domain.Overlay.Functions
{

/// <summary>
/// Numbers written as words by a function: with so many decimals, padded
/// with zeros in front, with a comma every three digits. Nothing here allocates.
/// </summary>
internal static class OverlayNumberWriting
{
  private static readonly double[] Scales = { 1, 10, 100, 1000, 10000 };

  /// <summary>
  /// Appends <paramref name="value"/> at <paramref name="decimals"/>
  /// decimals (rounded), its zeros kept when <paramref name="keepZeros"/>,
  /// its whole part at least <paramref name="digits"/> long and grouped by
  /// threes when <paramref name="commas"/>.
  /// </summary>
  public static void Append(StringBuilder output, double value, int decimals, bool keepZeros, int digits, bool commas)
  {
    if (double.IsNaN(value) || double.IsInfinity(value))
      return;
    decimals = Math.Max(0, Math.Min(Scales.Length - 1, decimals));
    double scale = Scales[decimals];
    double rounded = Math.Round(Math.Abs(value) * scale, MidpointRounding.AwayFromZero);
    if (rounded > long.MaxValue / 10)
      return;
    long scaled = (long)rounded;
    long whole = scaled / (long)scale,
      part = scaled % (long)scale;
    if (value < 0 && scaled > 0)
      output.Append('-');
    AppendWhole(output, whole, Math.Max(1, Math.Min(20, digits)), commas);
    if (decimals == 0)
      return;
    int shown = decimals;
    if (!keepZeros)
      while (shown > 0 && part % 10 == 0)
      {
        part /= 10;
        shown--;
      }
    if (shown == 0)
      return;
    output.Append('.');
    for (long place = (long)Scales[shown - 1]; place > 0; place /= 10)
      output.Append((char)('0' + part / place % 10));
  }

  // The whole part, digit by digit from the left: zeros in front up to <paramref name="digits"/>, a comma every three.
  private static void AppendWhole(StringBuilder output, long whole, int digits, bool commas)
  {
    int length = 1;
    for (long rest = whole / 10; rest > 0; rest /= 10)
      length++;
    int total = Math.Max(length, digits);
    for (int i = total - 1; i >= 0; i--)
    {
      long place = 1;
      for (int p = 0; p < i; p++)
        place *= 10;
      output.Append(i >= length ? '0' : (char)('0' + whole / place % 10));
      if (commas && i > 0 && i % 3 == 0)
        output.Append(',');
    }
  }
}

}
