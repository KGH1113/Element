using Element.Domain.Layout;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>
/// Where the selection's frame and its eight resize handles sit. Everything is
/// in the canvas area's own units (from its top left, y down), never scaled by
/// the zoom, so a handle is the same size and as easy to hit at 30% as at 400%.
/// The drawing and the hit test both read it, so what is drawn is what is hit.
/// </summary>
internal static class KeyViewerHandles
{
  /// <summary>The frame's line.</summary>
  public const float Stroke = 1.5f;

  public const float MaxSize = 8,
    MinSize = 4;

  /// <summary>How far from a handle's center a press still takes it: a square, generous on purpose.</summary>
  public const float MaxReach = 9,
    MinReach = 4;

  // Corners first: where a corner and a side meet on a small box, the corner wins.
  private static readonly LayoutHandle[] Handles =
  {
    LayoutHandle.TopLeft,
    LayoutHandle.TopRight,
    LayoutHandle.BottomRight,
    LayoutHandle.BottomLeft,
    LayoutHandle.Top,
    LayoutHandle.Right,
    LayoutHandle.Bottom,
    LayoutHandle.Left,
  };

  public static int Count => Handles.Length;

  public static LayoutHandle At(int index) => Handles[index];

  /// <summary>The frame around a box in the area: the whole pixels just outside it, so the line never covers the box.</summary>
  public static Rect Frame(Rect box)
  {
    float half = Stroke * .5f;
    float left = Mathf.Round(box.xMin - half),
      top = Mathf.Round(box.yMin - half),
      right = Mathf.Round(box.xMax + half),
      bottom = Mathf.Round(box.yMax + half);
    return Rect.MinMaxRect(left, top, Mathf.Max(right, left + 1), Mathf.Max(bottom, top + 1));
  }

  /// <summary>The side of a handle's square; smaller on a small frame so a handle never hides its box.</summary>
  public static float Size(Rect frame) => Mathf.Clamp(Mathf.Min(frame.width, frame.height) * .3f, MinSize, MaxSize);

  /// <summary>Half the side of a handle's hit square.</summary>
  public static float Reach(Rect frame) => Mathf.Clamp(Mathf.Min(frame.width, frame.height) * .33f, MinReach, MaxReach);

  /// <summary>
  /// Whether a handle is there. The corners always are; a side's handle only when
  /// the side is long enough that its square doesn't run into the corners'.
  /// </summary>
  public static bool Shown(Rect frame, LayoutHandle handle) =>
    handle switch
    {
      LayoutHandle.Top or LayoutHandle.Bottom => frame.width >= Reach(frame) * 4,
      LayoutHandle.Left or LayoutHandle.Right => frame.height >= Reach(frame) * 4,
      _ => true,
    };

  /// <summary>A handle's center, on a whole pixel.</summary>
  public static Vector2 Center(Rect frame, LayoutHandle handle)
  {
    float x = handle switch
    {
      LayoutHandle.TopLeft or LayoutHandle.BottomLeft or LayoutHandle.Left => frame.xMin,
      LayoutHandle.TopRight or LayoutHandle.BottomRight or LayoutHandle.Right => frame.xMax,
      _ => frame.center.x,
    };
    float y = handle switch
    {
      LayoutHandle.TopLeft or LayoutHandle.TopRight or LayoutHandle.Top => frame.yMin,
      LayoutHandle.BottomLeft or LayoutHandle.BottomRight or LayoutHandle.Bottom => frame.yMax,
      _ => frame.center.y,
    };
    return new Vector2(Mathf.Round(x), Mathf.Round(y));
  }

  /// <summary>The handle whose square holds <paramref name="point"/>, the nearest if several do; None if none.</summary>
  public static LayoutHandle HitTest(Rect frame, Vector2 point)
  {
    float reach = Reach(frame);
    // Leave a movable center even when zoom puts the four corner targets over each other.
    if (frame.width <= 2 * reach || frame.height <= 2 * reach)
    {
      Vector2 d = point - frame.center;
      if (Mathf.Abs(d.x) < frame.width * .2f && Mathf.Abs(d.y) < frame.height * .2f)
        return LayoutHandle.None;
    }
    LayoutHandle best = LayoutHandle.None;
    float bestDistance = float.MaxValue;
    for (int i = 0; i < Handles.Length; i++)
    {
      if (!Shown(frame, Handles[i]))
        continue;
      Vector2 offset = point - Center(frame, Handles[i]);
      if (Mathf.Abs(offset.x) > reach || Mathf.Abs(offset.y) > reach)
        continue;
      float distance = offset.sqrMagnitude;
      // Strictly nearer: on a tie the corner, listed first, keeps it.
      if (distance < bestDistance)
      {
        bestDistance = distance;
        best = Handles[i];
      }
    }
    return best;
  }
}
