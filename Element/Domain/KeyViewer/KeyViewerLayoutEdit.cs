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
    out LayoutBounds bounds,
    bool includeRotation = false
  )
  {
    float left = float.PositiveInfinity,
      top = float.PositiveInfinity,
      right = float.NegativeInfinity,
      bottom = float.NegativeInfinity;
    for (int i = 0; keys != null && i < keys.Count; i++)
    {
      var key = tab.Keys[keys[i]];
      Grow(includeRotation ? KeyViewerBox.Of(key).Bounds : BoundsOf(key), ref left, ref top, ref right, ref bottom);
    }
    for (int i = 0; stats != null && i < stats.Count; i++)
    {
      var box = tab.Stats[stats[i]];
      Grow(includeRotation ? KeyViewerBox.Of(box).Bounds : BoundsOf(box), ref left, ref top, ref right, ref bottom);
    }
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
  /// stretched when its size changed. A single resize is already in local axes.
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
      KeyViewerKey key = tab.Keys[keys[i]];
      LayoutBounds placed = Map(starts[index], from, to, starts.Count > 1 ? key.Rotation : 0);
      key.X = placed.X;
      key.Y = placed.Y;
      key.Width = placed.Width;
      key.Height = placed.Height;
    }
    for (int i = 0; stats != null && i < stats.Count; i++, index++)
    {
      KeyViewerStat stat = tab.Stats[stats[i]];
      LayoutBounds placed = Map(starts[index], from, to, starts.Count > 1 ? stat.Rotation : 0);
      stat.X = placed.X;
      stat.Y = placed.Y;
      stat.Width = placed.Width;
      stat.Height = placed.Height;
    }
  }

  /// <summary><paramref name="item"/> carried from <paramref name="from"/> into <paramref name="to"/>.</summary>
  public static LayoutBounds Map(LayoutBounds item, LayoutBounds from, LayoutBounds to, float angle = 0)
  {
    // Undoing a drag must restore even fractional imported positions and sizes exactly.
    if (from.X == to.X && from.Y == to.Y && from.Width == to.Width && from.Height == to.Height)
      return item;
    // A translation must not quantize the imported dimensions or change the gap between two boxes.
    if (from.Width == to.Width && from.Height == to.Height)
      return new LayoutBounds(item.X + (to.X - from.X), item.Y + (to.Y - from.Y), item.Width, item.Height);
    if (angle == 0 && item.X == from.X && item.Y == from.Y && item.Width == from.Width && item.Height == from.Height)
      return to;
    float scaleX = from.Width > 0 ? to.Width / from.Width : 1,
      scaleY = from.Height > 0 ? to.Height / from.Height : 1;
    if (angle != 0)
      return new KeyViewerBox(item, angle).ScaleInGroup(from, to, scaleX, scaleY);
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
    List<KeyViewerLayer> order = new();
    KeyViewerOrder.Read(tab, order);
    foreach (var layer in order)
    {
      if (!layer.Stat && Contains(keys, layer.Index))
        clip.Keys.Add(tab.Keys[layer.Index].Clone());
      else if (layer.Stat && Contains(stats, layer.Index))
      {
        var copy = tab.Stats[layer.Index].Clone();
        copy.KeysBelow = clip.Keys.Count;
        clip.Stats.Add(copy);
      }
    }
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
    int oldKeys = tab.Keys.Count;
    if (clip.Keys.Count > 0)
      KeyViewerOrder.BeforeAddingKeys(tab);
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
      copy.KeysBelow = source.KeysBelow < 0 || source.KeysBelow >= clip.Keys.Count ? -1 : oldKeys + source.KeysBelow;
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
    if (keys != null && keys.Count > 0)
    {
      // Shift only the layer boundaries crossed by a deleted key.
      int[] below = new int[tab.Keys.Count + 1];
      for (int i = 0; i < tab.Keys.Count; i++)
        below[i + 1] = below[i] + (Contains(keys, i) ? 0 : 1);
      for (int i = tab.Keys.Count - 1; i >= 0; i--)
        if (below[i] == below[i + 1])
          tab.Keys.RemoveAt(i);
      foreach (var stat in tab.Stats)
        if (stat.KeysBelow >= 0)
        {
          int remaining = below[Math.Min(below.Length - 1, stat.KeysBelow)];
          stat.KeysBelow = remaining == tab.Keys.Count ? -1 : remaining;
        }
    }
    for (int i = tab.Stats.Count - 1; i >= 0; i--)
      if (Contains(stats, i))
        tab.Stats.RemoveAt(i);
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
