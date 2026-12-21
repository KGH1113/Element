using System.Collections.Generic;
using System.Linq;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.KeyViewer;

/// <summary>A new player starts with ten key viewers: hand 16K to 4K and foot 0K to 8K.</summary>
internal static class KeyViewerFirstRunTests
{
  [Suite("a new player's key viewers")]
  public static void Run()
  {
    List<KeyViewerTab> tabs = KeyViewerFirstRun.Tabs();

    Check(
      string.Join(",", tabs.Select(t => t.Id + ":" + t.Keys.Count))
        == "hand-16k:16,hand-12k:12,hand-10k:10,hand-8k:8,hand-4k:4,foot-0k:0,foot-2k:2,foot-4k:4,foot-6k:6,foot-8k:8",
      "the tabs and their key counts"
    );
    Check(
      tabs.Take(5)
        .All(t =>
          t.Limb == KeyViewerLimb.Hand
          && t.Stats.Count == 2
          && t.Stats.Count(s => s.Visual.Kind == KeyViewerVisualKind.Statistic && s.Kind == KeyViewerStatKind.Kps) == 1
          && t.Stats.Count(s => s.Visual.Kind == KeyViewerVisualKind.Graph) == 1
        ),
      "each hand viewer has a KPS box and a graph box"
    );
    Check(tabs.Take(5).All(t => Stat(t).Id == t.Id + "-s0" && Graph(t).Id == t.Id + "-g1"), "their ids are stable");
    Check(tabs.Skip(5).All(t => t.Limb == KeyViewerLimb.Foot && t.Stats.Count == 0), "foot viewers have no stats");

    KeyViewerKey tab = tabs[0].Keys[0];
    Check(
      tab.Binding == "TAB" && tab.X == 260 && tab.Y == 70 && tab.Width == 65 && tab.Height == 65,
      "16K starts with TAB at (260, 70)"
    );
    Check(
      tab.Style.IdleBackground == new Color(186 / 255f, 113 / 255f, 43 / 255f, .5f),
      "keys rest in half-clear orange"
    );
    Check(tab.Style.Font.Length == 0 && tab.Style.FontSize == 24, "keys use the bundled MapleStory font at 24");
    Check(
      tab.Note.Color == new Color(186 / 255f, 113 / 255f, 43 / 255f) && tab.Note.Opacity == 80 && tab.Note.Glow,
      "top-row notes are orange and glow"
    );
    KeyViewerKey space = tabs[2].Keys.First(k => k.Binding == "SPACE");
    Check(
      space.Width == 136 && space.Note.Alignment == KeyViewerNoteAlignment.Right && space.Note.OffsetX == -7.5f,
      "10K's wide space key keeps its note to the right"
    );

    string ghosts = string.Join(
      ",",
      tabs[0].Keys.Where(k => k.Ghost.IsActiveFor(k.Binding)).Select(k => k.Binding + "→" + k.Ghost.Binding)
    );
    Check(ghosts == "2→W,E→R,P→O,EQUALS→SQUARE BRACKET OPEN", "ghost pairs: " + ghosts);
    Check(tabs.Skip(5).All(t => t.Keys.All(k => !k.Ghost.Enabled)), "foot keys have no ghosts");
    Check(string.Join(",", tabs[9].Keys.Select(k => k.Binding)) == "F8,F7,F6,F5,F4,F3,F2,F1", "foot 8K runs F8 to F1");
  }

  [Suite("the first hand viewers carry ElementNote's graph boxes: place, size, color, 5000 ms line, no average")]
  public static void Graphs()
  {
    List<KeyViewerTab> tabs = KeyViewerFirstRun.Tabs();
    (string id, float x, float y, float width, float height, float alpha, bool behind)[] stock =
    {
      ("hand-16k", 259, 211, 561, 35, .25f, true),
      ("hand-12k", 706, 161, 136, 65, .5f, true),
      ("hand-10k", 686, 141, 136, 65, .5f, true),
      ("hand-8k", 300, 182, 560, 35, .25f, true),
      ("hand-4k", 706, 163, 136, 65, .5f, false),
    };
    foreach (var want in stock)
    {
      KeyViewerTab tab = tabs.First(t => t.Id == want.id);
      KeyViewerStat graph = Graph(tab);
      var order = new List<KeyViewerLayer>();
      KeyViewerOrder.Read(tab, order);
      int first = want.id is "hand-16k" or "hand-12k" or "hand-10k" ? 0 : tab.Keys.Count;
      Check(order[first].Stat && order[first + 1].Stat && order.Count == tab.Keys.Count + 2, want.id + " layer order");
      Check(
        graph.X == want.x && graph.Y == want.y && graph.Width == want.width && graph.Height == want.height,
        want.id + " graph place and size"
      );
      Check(
        graph.Kind == KeyViewerStatKind.Kps
          && graph.Graph.Speed == 5000
          && !graph.Graph.ShowAverage
          && graph.Graph.Animated
          && !graph.Graph.Bars
          && KeyViewerCopy.Same(graph.Graph.Color, new Color(186 / 255f, 113 / 255f, 43 / 255f, .9f)),
        want.id + " graph line"
      );
      Check(
        KeyViewerCopy.Same(graph.Style.IdleBackground, new Color(186 / 255f, 113 / 255f, 43 / 255f, want.alpha))
          && graph.Style.BorderWidth == 1
          && graph.Style.Radius == 10
          && !graph.Counter.Enabled
          && graph.Label.Length == 0,
        want.id + " graph box"
      );
      Check(
        tab.Stats.IndexOf(graph) < tab.Stats.IndexOf(Stat(tab)) == want.behind,
        want.id + " graph and readout have their original stacking order"
      );
      if (want.id is not ("hand-16k" or "hand-8k"))
        Check(
          graph.X >= Stat(tab).X + Stat(tab).Width
            && !tab.Keys.Any(k =>
              k.X < graph.X + graph.Width
              && graph.X < k.X + k.Width
              && k.Y < graph.Y + graph.Height
              && graph.Y < k.Y + k.Height
            ),
          want.id + " graph stands right of the KPS box and covers no key"
        );
    }
    Check(tabs.Skip(5).All(t => t.Stats.Count == 0), "foot viewers have no boxes");
    Check(tabs.Take(5).SelectMany(t => t.Stats).Select(s => s.Id).Distinct().Count() == 10, "every box has its own id");
  }

  private static KeyViewerStat Stat(KeyViewerTab tab) =>
    tab.Stats.First(s => s.Visual.Kind == KeyViewerVisualKind.Statistic);

  private static KeyViewerStat Graph(KeyViewerTab tab) =>
    tab.Stats.First(s => s.Visual.Kind == KeyViewerVisualKind.Graph);
}
