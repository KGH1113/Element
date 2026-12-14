using Element.Application.KeyViewer;
using Element.Configuration.KeyViewer;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Application.KeyViewer;

internal static class KeyViewerCountTests
{
  [Suite("clearing one viewer resets every live copy and preserves other viewers and replays")]
  public static void Clear()
  {
    var counts = new KeyViewerCounts();
    var tab = new KeyViewerTab
    {
      Id = "one",
      Keys =
      {
        new KeyViewerKey
        {
          Id = "slot",
          Binding = "A",
          Ghost = new() { Enabled = true, Binding = "B" },
        },
      },
    };
    var other = tab.Clone();
    other.Id = "two";
    var first = counts.Create(tab, new());
    first.Press("A", 1);
    first.Release("A", 1.1);
    first.Press("B", 1.2);
    first.Release("B", 1.3);
    var second = counts.Create(tab, new());
    var independent = counts.Create(other, new());
    independent.Press("A", 1);
    Equal(1, second.Count(0));
    Equal(1, second.GhostCount(0));
    counts.ChangesSince(0, out long version);
    counts.BeginReplay(counts.Capture());
    var replay = counts.Create(tab, new());
    counts.ClearTab(tab.Id);
    var saved = counts.ChangesSince(version, out long cleared);
    Check(cleared > version && saved[tab.Id].Count == 0, "the next file save clears this viewer");
    Equal(1, independent.Count(0));
    Equal(1, replay.Count(0));
    Equal(1, replay.GhostCount(0));
    counts.EndReplay();
    Equal(0, first.Count(0));
    Equal(0, second.Count(0));
    Equal(0, first.GhostCount(0));
    Equal(0, second.GhostCount(0));
    first.Press("A", 2);
    Equal(1, counts.Capture()[tab.Id]["key/slot"]);
    counts.Release(first);
    counts.Release(second);
    counts.Release(independent);
  }
}
