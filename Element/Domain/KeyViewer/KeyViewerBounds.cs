using Element.Configuration.KeyViewer;
using UnityEngine;

namespace Element.Domain.KeyViewer;

/// <summary>
/// A viewer's own space, as ElementNote sizes its canvas: the shown keys and
/// stats, the padding on every side, and room for the notes' track above.
/// Keys keep ElementNote's raw canvas coordinates; subtract
/// <see cref="Origin"/> to place them, and <see cref="Size"/> is the whole
/// viewer, tracks included. Everything the viewer draws (keys, stats, notes,
/// counters) uses this one space.
/// </summary>
internal readonly struct KeyViewerBounds
{
  public KeyViewerBounds(Vector2 origin, Vector2 size)
  {
    Origin = origin;
    Size = size;
  }

  /// <summary>Subtracted from a key's or stat's X/Y to place it in the viewer.</summary>
  public Vector2 Origin { get; }

  /// <summary>The viewer's width and height in 1080p px.</summary>
  public Vector2 Size { get; }

  /// <summary>Where a key or stat at <paramref name="x"/>, <paramref name="y"/> sits in the viewer.</summary>
  public Vector2 Place(float x, float y) => new(x - Origin.x, y - Origin.y);

  /// <summary>
  /// The bounds of <paramref name="tab"/>'s shown keys and stats, plus
  /// <paramref name="padding"/> on every side and <paramref name="notes"/>'
  /// track height above (where notes rise, reversed or not). A viewer with
  /// nothing shown is just its padding and track.
  /// </summary>
  public static KeyViewerBounds Of(KeyViewerTab tab, KeyViewerNoteSettings notes, float padding)
  {
    float minX = float.PositiveInfinity,
      minY = float.PositiveInfinity,
      maxX = float.NegativeInfinity,
      maxY = float.NegativeInfinity;
    if (tab != null)
    {
      foreach (KeyViewerKey key in tab.Keys)
        if (key != null && !key.Hidden)
          Grow(key.X, key.Y, key.Width, key.Height, ref minX, ref minY, ref maxX, ref maxY);
      foreach (KeyViewerStat stat in tab.Stats)
        if (stat != null && !stat.Hidden)
          Grow(stat.X, stat.Y, stat.Width, stat.Height, ref minX, ref minY, ref maxX, ref maxY);
    }
    if (float.IsPositiveInfinity(minX))
      minX = minY = maxX = maxY = 0;
    float track = notes != null ? Mathf.Max(0, notes.TrackHeight) : 0;
    padding = Mathf.Max(0, padding);
    Vector2 origin = new(minX - padding, minY - track - padding);
    Vector2 size = new(maxX - minX + padding * 2, maxY - minY + track + padding * 2);
    return new KeyViewerBounds(origin, size);
  }

  private static void Grow(
    float x,
    float y,
    float width,
    float height,
    ref float minX,
    ref float minY,
    ref float maxX,
    ref float maxY
  )
  {
    minX = Mathf.Min(minX, x);
    minY = Mathf.Min(minY, y);
    maxX = Mathf.Max(maxX, x + Mathf.Max(0, width));
    maxY = Mathf.Max(maxY, y + Mathf.Max(0, height));
  }
}
