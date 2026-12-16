using System;
using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using UnityEngine;

namespace Element.Domain.KeyViewer;

/// <summary>
/// Where a new box goes on a key viewer's canvas: in the part that can be seen, as near its middle as possible, and
/// never on top of another box or under something that lies over the canvas (ElementNote's placeNewElement).
/// Worked out when a box is added, not every frame. Positions are canvas units, x right and y down.
/// </summary>
internal static class KeyViewerPlacement
{
  /// <summary>Room kept between the new box and anything else, and the view's edge.</summary>
  public const float Gap = 10;

  // The search goes no further out than this many rings, so a huge view costs a bounded search.
  private const int MaxRings = 256;

  /// <summary>
  /// The top left of a <paramref name="width"/> by <paramref name="height"/> box for <paramref name="tab"/>.
  /// <paramref name="view"/> is the visible part of the canvas, <paramref name="covered"/> a part something lies
  /// over such as the minimap (no area means none). The nearest free place to the view's middle on the grid, ring
  /// by ring; where none is free (a tiny view or a full canvas), the middle itself.
  /// Keys and stat, graph, image and knob boxes count, a turned box by the area it turns through; hidden ones do not.
  /// </summary>
  public static Vector2 Find(KeyViewerTab tab, Rect view, Rect covered, float width, float height, float grid)
  {
    double cell = Finite(grid) ? Math.Max(1, Round(grid)) : 1;
    double w = Size(width),
      h = Size(height);
    if (!Box.Of(view, out Box seen))
    {
      // No view to speak of: the middle of what there is, or the origin.
      Vector2 middle = view.center;
      return new Vector2(
        Finite(middle.x) ? (float)ToGrid(middle.x - w / 2, cell) : 0,
        Finite(middle.y) ? (float)ToGrid(middle.y - h / 2, cell) : 0
      );
    }

    double centreX = ToGrid((seen.Left + seen.Right) / 2 - w / 2, cell);
    double centreY = ToGrid((seen.Top + seen.Bottom) / 2 - h / 2, cell);
    Vector2 centre = new((float)centreX, (float)centreY);

    List<Box> blocked = Blocked(tab);
    if (Box.Of(covered, out Box lying))
      blocked.Add(lying);

    // Rings around the middle, nearest first. Steps are whole grid cells.
    double step = cell * Math.Max(1, Math.Ceiling(20 / cell));
    int reach = (int)
      Math.Min(MaxRings, Math.Ceiling(Math.Max(seen.Right - seen.Left, seen.Bottom - seen.Top) / 2 / step));
    for (int ring = 0; ring <= reach; ring++)
    {
      bool found = false;
      double bestX = 0,
        bestY = 0,
        bestFar = 0;
      // Only the ring's own squares, in the order a scan of the whole square would meet them.
      for (int i = -ring; i <= ring; i++)
      {
        bool edge = i == -ring || i == ring;
        for (int j = -ring; j <= ring; j += edge ? 1 : 2 * ring)
        {
          double x = centreX + i * step,
            y = centreY + j * step;
          if (!Fits(x, y, w, h, seen, blocked))
            continue;
          double far = Math.Sqrt((double)i * i + (double)j * j);
          if (found && far >= bestFar)
            continue;
          found = true;
          bestX = x;
          bestY = y;
          bestFar = far;
        }
      }
      if (found)
        return new Vector2((float)bestX, (float)bestY);
    }
    // Nowhere is free: the middle it is.
    return centre;
  }

  private static bool Fits(double x, double y, double w, double h, Box view, List<Box> blocked)
  {
    if (x < view.Left + Gap || y < view.Top + Gap || x + w > view.Right - Gap || y + h > view.Bottom - Gap)
      return false;
    Box box = new(x, y, x + w, y + h);
    for (int i = 0; i < blocked.Count; i++)
      if (
        box.Left < blocked[i].Right
        && box.Right > blocked[i].Left
        && box.Top < blocked[i].Bottom
        && box.Bottom > blocked[i].Top
      )
        return false;
    return true;
  }

  // Every shown box, grown by the gap, as the area it takes whatever its turn.
  private static List<Box> Blocked(KeyViewerTab tab)
  {
    List<Box> boxes = new();
    if (tab == null)
      return boxes;
    foreach (KeyViewerKey key in tab.Keys)
      if (key != null && !key.Hidden)
        Add(boxes, key.X, key.Y, key.Width, key.Height, key.Rotation);
    foreach (KeyViewerStat stat in tab.Stats)
      if (stat != null && !stat.Hidden)
        Add(boxes, stat.X, stat.Y, stat.Width, stat.Height, stat.Rotation);
    return boxes;
  }

  private static void Add(List<Box> boxes, float x, float y, float width, float height, float rotation)
  {
    if (!Finite(x) || !Finite(y))
      return;
    double w = Size(width),
      h = Size(height);
    // A box turned about its middle takes the rectangle that holds it.
    double turn = Finite(rotation) ? rotation * Math.PI / 180 : 0;
    double cos = Math.Abs(Math.Cos(turn)),
      sin = Math.Abs(Math.Sin(turn));
    double halfWidth = (w * cos + h * sin) / 2,
      halfHeight = (w * sin + h * cos) / 2;
    double middleX = x + w / 2,
      middleY = y + h / 2;
    boxes.Add(
      new Box(
        middleX - halfWidth - Gap,
        middleY - halfHeight - Gap,
        middleX + halfWidth + Gap,
        middleY + halfHeight + Gap
      )
    );
  }

  // Math.Round as JavaScript's rounds, halves up.
  private static double Round(double value) => Math.Floor(value + .5);

  private static double ToGrid(double value, double cell) => Round(value / cell) * cell;

  private static double Size(float value) => Finite(value) ? Math.Max(0, value) : 0;

  private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

  private readonly struct Box
  {
    public Box(double left, double top, double right, double bottom)
    {
      Left = left;
      Top = top;
      Right = right;
      Bottom = bottom;
    }

    public double Left { get; }
    public double Top { get; }
    public double Right { get; }
    public double Bottom { get; }

    /// <summary>The rectangle as a box; false for one with no area or no real numbers, which is none at all.</summary>
    public static bool Of(Rect rect, out Box box)
    {
      double left = Math.Min(rect.xMin, rect.xMax),
        right = Math.Max(rect.xMin, rect.xMax),
        top = Math.Min(rect.yMin, rect.yMax),
        bottom = Math.Max(rect.yMin, rect.yMax);
      box = new Box(left, top, right, bottom);
      return Finite(left) && Finite(right) && Finite(top) && Finite(bottom) && right > left && bottom > top;
    }
  }
}
