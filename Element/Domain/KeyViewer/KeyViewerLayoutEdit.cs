using System;
using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using Element.Domain.Layout;

namespace Element.Domain.KeyViewer;

/// <summary>
/// The key viewer editor's changes to a tab's boxes: moving, resizing several at once, pasting copies 20 pixels
/// down and right, deleting, and stepping them back or forward in the drawing
/// order. A selection is a list of key indexes or of stat indexes.
/// </summary>
internal static class KeyViewerLayoutEdit
{
  /// <summary>How far pasted copies land from what was copied.</summary>
  public const float PasteOffset = 20;

  public static LayoutBounds BoundsOf(KeyViewerKey key) => new(key.X, key.Y, key.Width, key.Height);

  public static LayoutBounds BoundsOf(KeyViewerStat stat) => new(stat.X, stat.Y, stat.Width, stat.Height);

  /// <summary>The box around every selected one; false for an empty selection.</summary>
  public static bool BoundsOf(
    KeyViewerTab tab,
    IReadOnlyList<int> keys,
    IReadOnlyList<int> stats,
    out LayoutBounds bounds
  )
  {
    float left = float.PositiveInfinity,
      top = float.PositiveInfinity,
      right = float.NegativeInfinity,
      bottom = float.NegativeInfinity;
    for (int i = 0; keys != null && i < keys.Count; i++)
      Grow(BoundsOf(tab.Keys[keys[i]]), ref left, ref top, ref right, ref bottom);
    for (int i = 0; stats != null && i < stats.Count; i++)
      Grow(BoundsOf(tab.Stats[stats[i]]), ref left, ref top, ref right, ref bottom);
    bounds = float.IsPositiveInfinity(left) ? default : new LayoutBounds(left, top, right - left, bottom - top);
    return !float.IsPositiveInfinity(left);
  }

  /// <summary>Remembers where the selected boxes are now, in selection order, for a drag to start from.</summary>
  public static void Starts(
    KeyViewerTab tab,
    IReadOnlyList<int> keys,
    IReadOnlyList<int> stats,
    List<LayoutBounds> starts
  )
  {
    starts.Clear();
    for (int i = 0; keys != null && i < keys.Count; i++)
      starts.Add(BoundsOf(tab.Keys[keys[i]]));
    for (int i = 0; stats != null && i < stats.Count; i++)
      starts.Add(BoundsOf(tab.Stats[stats[i]]));
  }

  /// <summary>
  /// Places the selected boxes from <paramref name="starts"/> so the group
  /// that was <paramref name="from"/> fills <paramref name="to"/>: moved, and
  /// stretched when its size changed. Whole numbers, none under the minimum size.
  /// </summary>
  public static void Place(
    KeyViewerTab tab,
    IReadOnlyList<int> keys,
    IReadOnlyList<int> stats,
    List<LayoutBounds> starts,
    LayoutBounds from,
    LayoutBounds to
  )
  {
    int index = 0;
    for (int i = 0; keys != null && i < keys.Count; i++, index++)
    {
      LayoutBounds placed = Map(starts[index], from, to);
      KeyViewerKey key = tab.Keys[keys[i]];
      key.X = placed.X;
      key.Y = placed.Y;
      key.Width = placed.Width;
      key.Height = placed.Height;
    }
    for (int i = 0; stats != null && i < stats.Count; i++, index++)
    {
      LayoutBounds placed = Map(starts[index], from, to);
      KeyViewerStat stat = tab.Stats[stats[i]];
      stat.X = placed.X;
      stat.Y = placed.Y;
      stat.Width = placed.Width;
      stat.Height = placed.Height;
    }
  }

  /// <summary><paramref name="item"/> carried from <paramref name="from"/> into <paramref name="to"/>.</summary>
  public static LayoutBounds Map(LayoutBounds item, LayoutBounds from, LayoutBounds to)
  {
    float scaleX = from.Width > 0 ? to.Width / from.Width : 1,
      scaleY = from.Height > 0 ? to.Height / from.Height : 1;
    float x = (float)Math.Round(to.X + (item.X - from.X) * scaleX),
      y = (float)Math.Round(to.Y + (item.Y - from.Y) * scaleY);
    float width = (float)Math.Round(item.Width * scaleX),
      height = (float)Math.Round(item.Height * scaleY);
    return new LayoutBounds(
      x,
      y,
      Math.Max(KeyViewerSnap.MinimumSize, width),
      Math.Max(KeyViewerSnap.MinimumSize, height)
    );
  }

  /// <summary>Arrange the original boxes together, preserving their order, sizes and fractional centers.</summary>
  public static bool Arrange(
    KeyViewerTab tab,
    IReadOnlyList<int> keys,
    IReadOnlyList<int> stats,
    LayoutAlignment? align,
    bool horizontal = false
  )
  {
    int count = keys.Count + stats.Count;
    if (count < (align.HasValue ? 2 : 3))
      return false;
    List<LayoutBounds> boxes = new(count);
    Starts(tab, keys, stats, boxes);
    if (align.HasValue)
      LayoutArrange.Align(boxes, align.Value);
    else
      LayoutArrange.Distribute(boxes, horizontal);
    bool moved = false;
    for (int i = 0; i < count; i++)
    {
      LayoutBounds box = boxes[i];
      if (i < keys.Count)
      {
        var key = tab.Keys[keys[i]];
        moved |= key.X != box.X || key.Y != box.Y;
        key.X = box.X;
        key.Y = box.Y;
      }
      else
      {
        var stat = tab.Stats[stats[i - keys.Count]];
        moved |= stat.X != box.X || stat.Y != box.Y;
        stat.X = box.X;
        stat.Y = box.Y;
      }
    }
    return moved;
  }

  /// <summary>Moves the selected boxes by whole pixels: the arrow keys.</summary>
  public static void Nudge(KeyViewerTab tab, IReadOnlyList<int> keys, IReadOnlyList<int> stats, float dx, float dy)
  {
    for (int i = 0; keys != null && i < keys.Count; i++)
    {
      tab.Keys[keys[i]].X += dx;
      tab.Keys[keys[i]].Y += dy;
    }
    for (int i = 0; stats != null && i < stats.Count; i++)
    {
      tab.Stats[stats[i]].X += dx;
      tab.Stats[stats[i]].Y += dy;
    }
  }

  /// <summary>Copies of the selected boxes, for pasting later; in drawing order.</summary>
  public static KeyViewerClipboard Copy(KeyViewerTab tab, IReadOnlyList<int> keys, IReadOnlyList<int> stats)
  {
    KeyViewerClipboard clip = new();
    for (int i = 0; i < tab.Keys.Count; i++)
      if (Contains(keys, i))
        clip.Keys.Add(tab.Keys[i].Clone());
    for (int i = 0; i < tab.Stats.Count; i++)
      if (Contains(stats, i))
        clip.Stats.Add(tab.Stats[i].Clone());
    return clip;
  }

  /// <summary>
  /// Adds copies of <paramref name="clip"/> on top of the drawing order, 20
  /// pixels further down and right each time it is pasted, with new ids;
  /// their indexes go into <paramref name="keys"/> and <paramref name="stats"/>.
  /// </summary>
  public static void Paste(KeyViewerTab tab, KeyViewerClipboard clip, List<int> keys, List<int> stats)
  {
    keys.Clear();
    stats.Clear();
    if (clip == null)
      return;
    clip.Pasted++;
    float offset = PasteOffset * clip.Pasted;
    foreach (KeyViewerKey source in clip.Keys)
    {
      KeyViewerKey copy = source.Clone();
      copy.Id = NewId();
      copy.X += offset;
      copy.Y += offset;
      keys.Add(tab.Keys.Count);
      tab.Keys.Add(copy);
    }
    foreach (KeyViewerStat source in clip.Stats)
    {
      KeyViewerStat copy = source.Clone();
      copy.Id = NewId();
      copy.X += offset;
      copy.Y += offset;
      stats.Add(tab.Stats.Count);
      tab.Stats.Add(copy);
    }
  }

  /// <summary>Removes the selected boxes.</summary>
  public static void Delete(KeyViewerTab tab, IReadOnlyList<int> keys, IReadOnlyList<int> stats)
  {
    for (int i = tab.Keys.Count - 1; i >= 0; i--)
      if (Contains(keys, i))
        tab.Keys.RemoveAt(i);
    for (int i = tab.Stats.Count - 1; i >= 0; i--)
      if (Contains(stats, i))
        tab.Stats.RemoveAt(i);
  }

  /// <summary>
  /// Steps the selected keys (or stats) one place back (<paramref name="forward"/>
  /// false, "[") or forward ("]") in the drawing order; the selection follows
  /// into <paramref name="moved"/>. False when nothing could move.
  /// </summary>
  public static bool Order<T>(List<T> items, IReadOnlyList<int> selected, bool forward, List<int> moved)
  {
    moved.Clear();
    if (selected == null || selected.Count == 0)
      return false;
    bool any = false;
    bool[] chosen = new bool[items.Count];
    foreach (int index in selected)
      if (index >= 0 && index < items.Count)
        chosen[index] = true;
    if (forward)
    {
      for (int i = items.Count - 2; i >= 0; i--)
        if (chosen[i] && !chosen[i + 1])
        {
          (items[i], items[i + 1]) = (items[i + 1], items[i]);
          (chosen[i], chosen[i + 1]) = (chosen[i + 1], chosen[i]);
          any = true;
        }
    }
    else
      for (int i = 1; i < items.Count; i++)
        if (chosen[i] && !chosen[i - 1])
        {
          (items[i], items[i - 1]) = (items[i - 1], items[i]);
          (chosen[i], chosen[i - 1]) = (chosen[i - 1], chosen[i]);
          any = true;
        }
    for (int i = 0; i < chosen.Length; i++)
      if (chosen[i])
        moved.Add(i);
    return any;
  }

  private static bool Contains(IReadOnlyList<int> list, int value)
  {
    for (int i = 0; list != null && i < list.Count; i++)
      if (list[i] == value)
        return true;
    return false;
  }

  private static string NewId() => Guid.NewGuid().ToString("N");

  private static void Grow(LayoutBounds box, ref float left, ref float top, ref float right, ref float bottom)
  {
    left = Math.Min(left, box.X);
    top = Math.Min(top, box.Y);
    right = Math.Max(right, box.Right);
    bottom = Math.Max(bottom, box.Bottom);
  }
}
