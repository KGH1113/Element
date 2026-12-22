using System;
using System.Collections.Generic;

namespace Element.Domain.Judgement;

/// <summary>The best X-Accuracy a play can still end with: every tile left is hit perfectly.</summary>
internal static class MaxXAccuracy
{
  /// <param name="worth">What the judgments so far add up to; a perfect one is 1.</param>
  /// <param name="judged">How many judgments those are.</param>
  /// <param name="remaining">Tiles the player still has to hit.</param>
  /// <param name="kept">What the checkpoints used leave of the result: 1 for none used.</param>
  public static float Of(double worth, int judged, int remaining, double kept)
  {
    int total = judged + remaining;
    // Nothing judged and nothing left: the game shows 100% too.
    return total == 0 ? 1f : (float)((worth + remaining) / total * kept);
  }

  /// <summary>How many of <paramref name="tiles"/>, in rising number, come after one tile and no later than another.</summary>
  public static int CountAfter<T>(IReadOnlyList<T> tiles, Func<T, int> number, int after, int last) =>
    Math.Max(0, CountUpTo(tiles, number, last) - CountUpTo(tiles, number, after));

  // A binary search: this runs on every tile, and levels can have tens of thousands.
  private static int CountUpTo<T>(IReadOnlyList<T> tiles, Func<T, int> number, int last)
  {
    int low = 0;
    int high = tiles.Count;
    while (low < high)
    {
      int middle = low + (high - low) / 2;
      if (number(tiles[middle]) <= last)
        low = middle + 1;
      else
        high = middle;
    }
    return low;
  }
}
