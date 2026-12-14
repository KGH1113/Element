using System;
using System.Collections.Generic;
using Element.Domain.Layout;

namespace Element.Domain.KeyViewer;

/// <summary>
/// Where boxes land in the key viewer editor, as ElementNote's canvas puts
/// them: onto other boxes' edges and middles, at equal spacing, or to the same
/// size as another box when they come within the tolerance (the guides then
/// show where), otherwise onto the grid. Positions and sizes end up whole
/// numbers. Nothing here allocates.
/// </summary>
internal static class KeyViewerSnap
{
  /// <summary>ElementNote's grid step.</summary>
  public const float Grid = 5;

  /// <summary>The smallest a box can be resized to.</summary>
  public const float MinimumSize = 10;

  // The spacing search keeps candidates inside a "screen"; the viewer has none.
  private const float Unbounded = 1e6f;

  /// <summary>
  /// <paramref name="box"/> moved onto <paramref name="others"/> or the grid.
  /// Guides are NaN where none was found. A grid of 0 leaves the free axes as they are.
  /// </summary>
  public static LayoutBounds Move(
    LayoutBounds box,
    IReadOnlyList<LayoutBounds> others,
    float tolerance,
    float grid,
    out float guideX,
    out float guideY,
    out LayoutSpacingGuide horizontalSpacing,
    out LayoutSpacingGuide verticalSpacing
  )
  {
    float dx = Align(box.X, box.Width, others, tolerance, false, out guideX);
    float dy = Align(box.Y, box.Height, others, tolerance, true, out guideY);
    LayoutBounds aligned = new(box.X + dx, box.Y + dy, box.Width, box.Height);

    // Equal spacing competes with the alignment by distance.
    float x = LayoutSpacingSnap.Find(
      new LayoutBounds(box.X, aligned.Y, box.Width, box.Height),
      others,
      false,
      Unbounded,
      float.IsNaN(guideX) ? tolerance : Math.Abs(dx),
      out horizontalSpacing
    );
    if (horizontalSpacing.Visible)
      guideX = float.NaN;
    else
      x = aligned.X;
    float y = LayoutSpacingSnap.Find(
      new LayoutBounds(x, box.Y, box.Width, box.Height),
      others,
      true,
      Unbounded,
      float.IsNaN(guideY) ? tolerance : Math.Abs(dy),
      out verticalSpacing
    );
    if (verticalSpacing.Visible)
      guideY = float.NaN;
    else
      y = aligned.Y;
    LayoutBounds result = new(x, y, box.Width, box.Height);
    if (horizontalSpacing.Visible)
      horizontalSpacing = horizontalSpacing.At(result, false);
    if (verticalSpacing.Visible)
      verticalSpacing = verticalSpacing.At(result, true);

    bool freeX = float.IsNaN(guideX) && !horizontalSpacing.Visible,
      freeY = float.IsNaN(guideY) && !verticalSpacing.Visible;
    return new LayoutBounds(
      freeX ? OnGrid(result.X, grid) : (float)Math.Round(result.X),
      freeY ? OnGrid(result.Y, grid) : (float)Math.Round(result.Y),
      box.Width,
      box.Height
    );
  }

  /// <summary>
  /// <paramref name="start"/> resized from <paramref name="handle"/> by the
  /// pointer's travel. With <paramref name="keepRatio"/> it keeps its shape
  /// (and doesn't snap); otherwise a moving edge snaps to other boxes' edges
  /// and middles, then to another box's size, then to the grid. Never smaller
  /// than <see cref="MinimumSize"/>; the opposite side stays put.
  /// </summary>
  public static LayoutBounds Resize(
    LayoutBounds start,
    LayoutHandle handle,
    float deltaX,
    float deltaY,
    bool keepRatio,
    IReadOnlyList<LayoutBounds> others,
    float tolerance,
    float grid,
    out float guideX,
    out float guideY,
    out bool sameWidth,
    out bool sameHeight
  )
  {
    guideX = guideY = float.NaN;
    sameWidth = sameHeight = false;
    int sideX = SideX(handle),
      sideY = SideY(handle);
    if (sideX == 0 && sideY == 0)
      return start;
    float left = start.X,
      top = start.Y,
      right = start.Right,
      bottom = start.Bottom;
    if (keepRatio)
    {
      // The pointer's travel along the box's diagonal (or its own axis on an edge) sets one scale.
      float vx = start.Width * sideX,
        vy = start.Height * sideY;
      float ratio = 1 + (deltaX * vx + deltaY * vy) / Math.Max(1e-4f, vx * vx + vy * vy);
      float smallest = Math.Max(
        MinimumSize / Math.Max(1e-4f, start.Width),
        MinimumSize / Math.Max(1e-4f, start.Height)
      );
      ratio = Math.Max(ratio, smallest);
      float width = (float)Math.Round(start.Width * ratio),
        height = (float)Math.Round(start.Height * ratio);
      float x =
        sideX < 0 ? right - width
        : sideX > 0 ? left
        : start.X + (start.Width - width) * .5f;
      float y =
        sideY < 0 ? bottom - height
        : sideY > 0 ? top
        : start.Y + (start.Height - height) * .5f;
      return new LayoutBounds((float)Math.Round(x), (float)Math.Round(y), width, height);
    }
    if (sideX != 0)
    {
      bool moveLeft = sideX < 0;
      float edge = (moveLeft ? left : right) + deltaX;
      float other = moveLeft ? right : left;
      edge = SnapEdge(edge, other, moveLeft, others, tolerance, grid, false, out guideX, out sameWidth);
      if (moveLeft)
        left = Math.Min(edge, right - MinimumSize);
      else
        right = Math.Max(edge, left + MinimumSize);
    }
    if (sideY != 0)
    {
      bool moveTop = sideY < 0;
      float edge = (moveTop ? top : bottom) + deltaY;
      float other = moveTop ? bottom : top;
      edge = SnapEdge(edge, other, moveTop, others, tolerance, grid, true, out guideY, out sameHeight);
      if (moveTop)
        top = Math.Min(edge, bottom - MinimumSize);
      else
        bottom = Math.Max(edge, top + MinimumSize);
    }
    return new LayoutBounds(left, top, right - left, bottom - top);
  }

  /// <summary>-1 when the handle moves the left edge, 1 the right, 0 neither.</summary>
  public static int SideX(LayoutHandle handle) =>
    handle switch
    {
      LayoutHandle.Left or LayoutHandle.TopLeft or LayoutHandle.BottomLeft => -1,
      LayoutHandle.Right or LayoutHandle.TopRight or LayoutHandle.BottomRight => 1,
      _ => 0,
    };

  /// <summary>-1 when the handle moves the top edge, 1 the bottom, 0 neither.</summary>
  public static int SideY(LayoutHandle handle) =>
    handle switch
    {
      LayoutHandle.Top or LayoutHandle.TopLeft or LayoutHandle.TopRight => -1,
      LayoutHandle.Bottom or LayoutHandle.BottomLeft or LayoutHandle.BottomRight => 1,
      _ => 0,
    };

  /// <summary><paramref name="value"/> on the nearest grid line, or a whole number without a grid.</summary>
  public static float OnGrid(float value, float grid) =>
    grid > 0 ? (float)(Math.Round(value / grid) * grid) : (float)Math.Round(value);

  // How far to move a box at `start`, `size` long, so one of its edges or its
  // middle meets another box's; 0 with no guide.
  private static float Align(
    float start,
    float size,
    IReadOnlyList<LayoutBounds> others,
    float tolerance,
    bool vertical,
    out float guide
  )
  {
    guide = float.NaN;
    float best = tolerance + 1,
      move = 0;
    for (int i = 0; i < others.Count; i++)
    {
      LayoutBounds other = others[i];
      float otherStart = vertical ? other.Y : other.X,
        otherSize = vertical ? other.Height : other.Width;
      for (int a = 0; a < 3; a++)
      for (int b = 0; b < 3; b++)
      {
        float line = otherStart + otherSize * b * .5f;
        float candidate = line - (start + size * a * .5f);
        if (Math.Abs(candidate) <= tolerance && Math.Abs(candidate) < best)
        {
          best = Math.Abs(candidate);
          move = candidate;
          guide = line;
        }
      }
    }
    return move;
  }

  // A resized edge meets another box's edge or middle, or leaves the box as
  // long as another one, or lands on the grid.
  private static float SnapEdge(
    float edge,
    float fixedEdge,
    bool startSide,
    IReadOnlyList<LayoutBounds> others,
    float tolerance,
    float grid,
    bool vertical,
    out float guide,
    out bool sameSize
  )
  {
    guide = float.NaN;
    sameSize = false;
    float best = tolerance + 1,
      result = edge;
    for (int i = 0; i < others.Count; i++)
    {
      LayoutBounds other = others[i];
      float otherStart = vertical ? other.Y : other.X,
        otherSize = vertical ? other.Height : other.Width;
      for (int b = 0; b < 3; b++)
      {
        float line = otherStart + otherSize * b * .5f;
        if (Math.Abs(line - edge) <= tolerance && Math.Abs(line - edge) < best)
        {
          best = Math.Abs(line - edge);
          result = line;
          guide = line;
        }
      }
    }
    if (!float.IsNaN(guide))
      return (float)Math.Round(result);
    for (int i = 0; i < others.Count; i++)
    {
      float otherSize = vertical ? others[i].Height : others[i].Width;
      float sized = startSide ? fixedEdge - otherSize : fixedEdge + otherSize;
      if (Math.Abs(sized - edge) <= tolerance && Math.Abs(sized - edge) < best)
      {
        best = Math.Abs(sized - edge);
        result = sized;
        sameSize = true;
      }
    }
    return sameSize ? (float)Math.Round(result) : OnGrid(edge, grid);
  }
}
