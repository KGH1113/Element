using System.Collections.Generic;
using System.Linq;
using Element.Configuration.KeyViewer;
using UnityEngine;

namespace Element.Domain.KeyViewer;

/// <summary>
/// Version 14 separates graphs from readouts. Legacy combined elements
/// keep their paint order. Only unmodified stock readouts can gain a
/// missing default graph, and only when upgrading an earlier version.
/// </summary>
internal static class KeyViewerGraphUpgrade
{
  /// <summary>Splits combined stats and restores missing stock graphs in pre-v14 viewers.</summary>
  public static void Run(KeyViewerSettings viewers, int version)
  {
    if (viewers?.Tabs == null)
      return;
    List<KeyViewerTab> stock = version < 14 ? KeyViewerFirstRun.Tabs() : null;
    foreach (KeyViewerTab tab in viewers.Tabs)
    {
      if (tab?.Stats == null)
        continue;
      bool split = Split(tab);
      if (stock != null && !split)
        AddStock(tab, stock);
    }
  }

  // The stat keeps its identity, label and counter. Its graph gets an independent layer.
  private static bool Split(KeyViewerTab tab)
  {
    bool any = false;
    for (int i = 0; i < tab.Stats.Count; i++)
    {
      KeyViewerStat stat = tab.Stats[i];
      if (stat?.Graph == null)
        continue;
      bool combined = stat.Graph.LegacyCombined;
      stat.Graph.LegacyCombined = false;
      if (!combined || (stat.Visual?.Kind ?? KeyViewerVisualKind.Statistic) != KeyViewerVisualKind.Statistic)
        continue;
      any = true;
      KeyViewerStat graph = stat.Clone();
      graph.Id = SplitId(tab, stat.Id);
      graph.Label = string.Empty;
      graph.Visual = new KeyViewerVisual { Kind = KeyViewerVisualKind.Graph };
      graph.Counter.Enabled = false;
      graph.Style.IdleImage = graph.Style.ActiveImage = string.Empty;
      stat.Graph = new KeyViewerGraph();
      stat.Style ??= new KeyViewerKeyStyle();
      // The original painter put the curve above the picture but below the
      // label. A custom picture replaces that label and could hide the curve.
      bool pictured = !string.IsNullOrEmpty(stat.Style.IdleImage);
      KeyViewerKeyStyle overlay = pictured ? graph.Style : stat.Style;
      overlay.IdleBackground = Clear(overlay.IdleBackground);
      overlay.ActiveBackground = Clear(overlay.ActiveBackground);
      overlay.IdleBorder = Clear(overlay.IdleBorder);
      overlay.ActiveBorder = Clear(overlay.ActiveBorder);
      tab.Stats.Insert(pictured ? i + 1 : i, graph);
      i++;
    }
    return any;
  }

  // Only fill in a missing first-run graph. A new layout or an edited stat
  // must not silently acquire an extra element at a fixed position.
  private static void AddStock(KeyViewerTab tab, List<KeyViewerTab> stock)
  {
    if (tab.Limb != KeyViewerLimb.Hand || tab.Stats.Count != 1)
      return;
    KeyViewerTab original = stock.FirstOrDefault(t => t.Id == tab.Id && t.Limb == KeyViewerLimb.Hand);
    if (original == null || tab.Name != original.Name || tab.Keys?.Count != original.Keys.Count)
      return;
    KeyViewerStat mine = tab.Stats[0];
    KeyViewerStat first = original.Stats.FirstOrDefault(s => s.Visual.Kind == KeyViewerVisualKind.Statistic);
    if (mine == null || first == null)
      return;
    // v13 had no cross-type ordering. Compare the old box as it was saved.
    // Some 16K strips span the full 562-unit row, one more than the current preset.
    KeyViewerStat expected = first.Clone();
    expected.KeysBelow = -1;
    if (tab.Id == KeyViewerFirstRun.HandTab && mine.Width == 562)
      expected.Width = 562;
    if (!mine.SameAs(expected))
      return;

    var graph = original.Stats.FirstOrDefault(s => s.Visual.Kind == KeyViewerVisualKind.Graph);
    if (graph == null)
      return;
    Rect plot = new(graph.X, graph.Y, graph.Width, graph.Height);
    Rect readout = new(mine.X, mine.Y, mine.Width, mine.Height);
    foreach (var key in tab.Keys)
    {
      if (key == null)
        continue;
      KeyViewerBox box = KeyViewerBox.Of(key);
      if (box.Touches(plot) || box.Touches(readout))
        return;
    }

    KeyViewerStat copy = graph.Clone();
    for (int n = 2; Taken(tab, copy.Id); n++)
      copy.Id = tab.Id + "-g" + n;
    mine.KeysBelow = first.KeysBelow;
    tab.Stats.Insert(original.Stats.IndexOf(graph), copy);
  }

  private static string SplitId(KeyViewerTab tab, string statId)
  {
    string id = statId + "-graph";
    for (int n = 2; Taken(tab, id); n++)
      id = statId + "-graph" + n;
    return id;
  }

  private static bool Taken(KeyViewerTab tab, string id) =>
    (tab.Keys?.Any(k => k != null && k.Id == id) ?? false) || tab.Stats.Any(s => s != null && s.Id == id);

  private static KeyViewerColor Clear(KeyViewerColor color)
  {
    color.a = 0;
    return color;
  }
}
