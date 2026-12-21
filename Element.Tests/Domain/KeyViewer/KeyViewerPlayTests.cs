using System;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.KeyViewer;

internal static class KeyViewerPlayTests
{
  private static KeyViewerTab Tab() =>
    new()
    {
      Keys =
      {
        new KeyViewerKey
        {
          Id = "one",
          Binding = "A+B",
          Ghost = new KeyViewerGhost { Enabled = true, Binding = "C|D" },
        },
        new KeyViewerKey
        {
          Id = "two",
          Binding = "F",
          Hidden = true,
        },
      },
      Stats =
      {
        new KeyViewerStat { Kind = KeyViewerStatKind.Kps },
        new KeyViewerStat { Kind = KeyViewerStatKind.KpsAverage },
        new KeyViewerStat { Kind = KeyViewerStatKind.KpsMax },
        new KeyViewerStat { Kind = KeyViewerStatKind.Total },
      },
    };

  [Suite("chords, alternatives and ghosts count fresh presses and restore by key id")]
  public static void Bindings()
  {
    var tab = Tab();
    var play = new KeyViewerPlay(tab, new());
    Check(play.CountedAt(0) < 0, "no bounce before a press");
    play.Press("A", 1);
    Equal(0, play.Count(0));
    play.Press("B", 2);
    play.Press("B", 2.1);
    Check(play.IsDown(0), "chord held");
    Equal(1, play.Count(0));
    Equal(2d, play.CountedAt(0));
    play.Press("C", 2.2);
    play.Press("D", 2.3);
    play.Release("C", 2.4);
    Check(play.GhostDown(0) && play.ShowsGhost(0), "the second alternative is still held");
    Equal(2, play.GhostCount(0));
    Equal(2.3, play.GhostCountedAt(0));
    play.Release("D", 2.5);
    Check(!play.GhostDown(0) && play.ShowsGhost(0), "the ghost was pressed last");
    play.Release("A", 2.6);
    Check(!play.IsDown(0), "one key broke the chord");
    play.Press("A", 2.7);
    Check(!play.ShowsGhost(0), "owner pressed last");
    play.Press("F", 2.8);
    Equal(5d, play.Stat(3));
    tab.Keys.Reverse();
    var saved = play.SnapshotCounts();
    var restored = new KeyViewerPlay(tab, new());
    restored.RestoreCounts(saved);
    Equal(1, restored.Count(0));
    Equal(2, restored.Count(1));
    Equal(2, restored.GhostCount(1));
    Equal(5d, restored.Stat(3));
    Check(restored.GhostCountedAt(1) < 0, "restoring doesn't bounce");
    int revision = restored.Revision;
    restored.RestoreCounts(saved);
    Equal(revision, restored.Revision);
    restored.RestoreCounts(null);
    Equal(0d, restored.Stat(3));
  }

  [Suite("inactive ghost bindings do not duplicate the owner")]
  public static void Inactive()
  {
    var tab = Tab();
    tab.Keys[0].Ghost.Binding = "A+B";
    var play = new KeyViewerPlay(tab, new());
    play.Press("A", 1);
    play.Press("B", 2);
    Equal(0, play.GhostCount(0));
    Equal(1, play.Count(0));
  }

  [Suite("mirrored bindings light every key and ghost but contribute once to KPS and totals")]
  public static void Mirrors()
  {
    var tab = Tab();
    tab.Keys.Add(
      new KeyViewerKey
      {
        Id = "mirror",
        Binding = "a + B",
        Ghost = new KeyViewerGhost { Enabled = true, Binding = "C|D" },
      }
    );
    tab.Keys.Add(new KeyViewerKey { Id = "independent", Binding = "C" });
    var play = new KeyViewerPlay(tab, new());
    play.Advance(0);
    play.Press("A", .01);
    play.Press("B", .01);
    play.Press("C", .01);
    play.Press("D", .02);
    play.Advance(.05);
    Check(play.IsDown(0) && play.IsDown(2) && play.GhostDown(0) && play.GhostDown(2), "each copy lights up");
    // A+B, C|D, C. The second alternative adds to total but keeps the same held C|D.
    Equal(3d, play.Stat(0));
    Equal(3d, play.Stat(2));
    Equal(4d, play.Stat(3));
    Equal(1, play.Count(0));
    Equal(1, play.Count(2));
    Equal(2, play.GhostCount(0));
    Equal(2, play.GhostCount(2));
    var saved = play.SnapshotCounts();
    saved["one"] = (19, 12);
    saved["mirror"] = (5, 21);
    foreach (bool reverse in new[] { false, true })
    {
      if (reverse)
        tab.Keys.Reverse();
      var restored = new KeyViewerPlay(tab, new());
      restored.RestoreCounts(saved);
      Equal(41d, restored.Stat(3)); // 19 + 21 + the separate C
      Equal((5, 21), restored.SnapshotCounts()["mirror"]);
      Equal((19, 12), restored.SnapshotCounts()["one"]);
      restored.Press("A", 1);
      restored.Press("B", 1);
      Equal(42d, restored.Stat(3));
      restored.RestoreCounts(restored.SnapshotCounts());
      Equal(42d, restored.Stat(3));
      restored.RestoreCounts(null);
      Equal(0d, restored.Stat(3));
    }
  }

  [Suite("viewer stats sample the past second every 50 ms and ignore idle samples")]
  public static void Stats()
  {
    var play = new KeyViewerPlay(Tab(), new());
    play.Advance(0);
    play.Press("F", .01);
    play.Advance(.049);
    Equal(0d, play.Stat(0));
    play.Advance(.05);
    Equal(1d, play.Stat(0));
    play.Release("F", .06);
    play.Press("F", .51);
    play.Advance(.55);
    Equal(2d, play.Stat(0));
    Equal(1d, play.Stat(1));
    Equal(2d, play.Stat(2));
    Equal(2d, play.Stat(3));
    play.Advance(1);
    Equal(2d, play.Stat(1));
    play.Advance(1.05);
    Equal(1d, play.Stat(0));
    play.Advance(10000);
    Equal(0d, play.Stat(0));
    Equal(1d, play.Stat(1));
    Equal(2d, play.Stat(2));
    Equal(2d, play.Stat(3));
  }

  [Suite("viewer keys and notes advance for 1000 frames without allocating")]
  public static void Performance()
  {
    var play = new KeyViewerPlay(Tab(), new());
    play.Advance(0);
    Frames(play, 1);
    play.Press("C", 2);
    play.Advance(2);
    Frames(play, 3);
    Equal(1, play.NoteCount);
  }

  private static void Frames(KeyViewerPlay play, int start)
  {
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 1000; i++)
      play.Advance(start + i / 1000d);
    long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
    Equal(0L, bytes);
  }
}
