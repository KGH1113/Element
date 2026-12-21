using System;
using System.Collections.Generic;
using Element.Configuration.KeyViewer;

namespace Element.Domain.KeyViewer;

/// <summary>
/// The key and stat lists each keep their drawing order. To interleave them we only need
/// to remember how many keys are below each stat. This works for old tabs and duplicate ids.
/// </summary>
internal static class KeyViewerOrder
{
  public static void Read(KeyViewerTab tab, List<KeyViewerLayer> target)
  {
    target.Clear();
    if (tab == null)
      return;
    int count = tab.Keys?.Count ?? 0;
    int key = 0;
    for (int i = 0; i < (tab.Stats?.Count ?? 0); i++)
    {
      int below = tab.Stats[i]?.KeysBelow ?? -1;
      int end = below < 0 ? count : Math.Min(count, below);
      while (key < end)
        target.Add(new KeyViewerLayer(false, key++));
      target.Add(new KeyViewerLayer(true, i));
    }
    while (key < count)
      target.Add(new KeyViewerLayer(false, key++));
  }

  /// <summary>Freeze the existing relative order before a new key is added at the front.</summary>
  public static void BeforeAddingKeys(KeyViewerTab tab)
  {
    if (tab.Stats == null)
      return;
    int count = tab.Keys?.Count ?? 0;
    foreach (var stat in tab.Stats)
      if (stat != null && (stat.KeysBelow < 0 || stat.KeysBelow > count))
        stat.KeysBelow = count;
  }

  public static bool Move(
    KeyViewerTab tab,
    IReadOnlyList<int> keys,
    IReadOnlyList<int> stats,
    bool forward,
    List<int> movedKeys,
    List<int> movedStats
  )
  {
    List<KeyViewerLayer> order = new();
    Read(tab, order);
    movedKeys.Clear();
    movedStats.Clear();
    if (keys != null)
      movedKeys.AddRange(keys);
    if (stats != null)
      movedStats.AddRange(stats);
    // Walk from the leading edge so a contiguous selection moves as one.
    int step = forward ? 1 : -1;
    for (int offset = 1; offset < order.Count; offset++)
    {
      int i = forward ? order.Count - 1 - offset : offset;
      if (Picked(order[i]) && !Picked(order[i + step]))
        (order[i], order[i + step]) = (order[i + step], order[i]);
    }
    return Apply(tab, order, movedKeys, movedStats);
    bool Picked(KeyViewerLayer layer) => (layer.Stat ? movedStats : movedKeys).Contains(layer.Index);
  }

  /// <summary>Apply a back-to-front permutation and keep the same boxes selected. Validate it before touching the tab.</summary>
  public static bool Apply(KeyViewerTab tab, IReadOnlyList<KeyViewerLayer> order, List<int> keys, List<int> stats)
  {
    int keyCount = tab.Keys.Count,
      statCount = tab.Stats.Count;
    if (order.Count != keyCount + statCount)
      return false;
    int[] keyMap = new int[keyCount],
      statMap = new int[statCount];
    int k = 0,
      s = 0;
    bool changed = false;
    foreach (var layer in order)
    {
      int[] map = layer.Stat ? statMap : keyMap;
      if ((uint)layer.Index >= map.Length || map[layer.Index] != 0)
        return false;
      // One-based while building the map, so zero also detects repeated boxes.
      int next = layer.Stat ? s++ : k++;
      map[layer.Index] = next + 1;
      changed |= next != layer.Index;
      if (layer.Stat)
      {
        int below = tab.Stats[layer.Index].KeysBelow;
        changed |= (below < 0 ? keyCount : below) != k;
      }
    }
    if (!changed)
      return false;
    var oldKeys = tab.Keys.ToArray();
    var oldStats = tab.Stats.ToArray();
    k = s = 0;
    foreach (var layer in order)
    {
      if (!layer.Stat)
      {
        tab.Keys[k++] = oldKeys[layer.Index];
        continue;
      }
      var stat = oldStats[layer.Index];
      stat.KeysBelow = k == keyCount ? -1 : k;
      tab.Stats[s++] = stat;
    }
    Remap(keys, keyMap);
    Remap(stats, statMap);
    return true;
  }

  private static void Remap(List<int> selected, int[] map)
  {
    for (int i = 0; i < selected.Count; i++)
      selected[i] = map[selected[i]] - 1;
  }
}
