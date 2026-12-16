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
        .All(t => t.Limb == KeyViewerLimb.Hand && t.Stats.Count == 1 && t.Stats[0].Kind == KeyViewerStatKind.Kps),
      "each hand viewer has a KPS box"
    );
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
}
