using Element.Configuration.KeyViewer;
using UnityEngine;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// Where a key's label and press count sit, as ElementNote lays them out with
/// CSS. Inside the box they share its content (inside the border) like a flex
/// row or column: side by side or stacked, in the middle with the gap between
/// them, or pushed to both ends with the gap as padding. Outside, the count
/// sits the gap away from the box's side, centered on it. Rects are in the
/// viewer's space: x right, y down, from the top left.
/// </summary>
internal static class KeyViewerCounterLayout
{
  /// <summary>
  /// The label's and the count's rects inside a content box of
  /// <paramref name="content"/>; sizes are each one's text width and line height.
  /// </summary>
  public static void Inside(
    Rect content,
    KeyViewerCounterSide side,
    KeyViewerCounterArrangement arrangement,
    float gap,
    Vector2 label,
    Vector2 count,
    out Rect labelRect,
    out Rect countRect
  )
  {
    bool across = side == KeyViewerCounterSide.Left || side == KeyViewerCounterSide.Right;
    bool countFirst = side == KeyViewerCounterSide.Left || side == KeyViewerCounterSide.Top;
    Vector2 first = countFirst ? count : label,
      second = countFirst ? label : count;
    Rect a,
      b;
    if (across)
    {
      float x1,
        x2;
      if (arrangement == KeyViewerCounterArrangement.Between)
      {
        x1 = content.xMin + gap;
        x2 = content.xMax - gap - second.x;
      }
      else
      {
        x1 = content.xMin + (content.width - (first.x + gap + second.x)) * .5f;
        x2 = x1 + first.x + gap;
      }
      a = new Rect(x1, content.center.y - first.y * .5f, first.x, first.y);
      b = new Rect(x2, content.center.y - second.y * .5f, second.x, second.y);
    }
    else
    {
      float y1,
        y2;
      if (arrangement == KeyViewerCounterArrangement.Between)
      {
        y1 = content.yMin + gap;
        y2 = content.yMax - gap - second.y;
      }
      else
      {
        y1 = content.yMin + (content.height - (first.y + gap + second.y)) * .5f;
        y2 = y1 + first.y + gap;
      }
      a = new Rect(content.center.x - first.x * .5f, y1, first.x, first.y);
      b = new Rect(content.center.x - second.x * .5f, y2, second.x, second.y);
    }
    labelRect = countFirst ? b : a;
    countRect = countFirst ? a : b;
  }

  /// <summary>
  /// The count's rect outside a box at <paramref name="box"/>: above and below
  /// it the count is at least as wide as the box, as ElementNote's is.
  /// </summary>
  public static Rect Outside(Rect box, KeyViewerCounterSide side, float gap, Vector2 count)
  {
    switch (side)
    {
      case KeyViewerCounterSide.Bottom:
      {
        float width = Mathf.Max(count.x, box.width);
        return new Rect(box.center.x - width * .5f, box.yMax + gap, width, count.y);
      }
      case KeyViewerCounterSide.Left:
        return new Rect(box.xMin - gap - count.x, box.center.y - count.y * .5f, count.x, count.y);
      case KeyViewerCounterSide.Right:
        return new Rect(box.xMax + gap, box.center.y - count.y * .5f, count.x, count.y);
      default:
      {
        float width = Mathf.Max(count.x, box.width);
        return new Rect(box.center.x - width * .5f, box.yMin - gap - count.y, width, count.y);
      }
    }
  }
}
