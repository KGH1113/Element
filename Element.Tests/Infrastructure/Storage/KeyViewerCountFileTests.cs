using System;
using System.IO;
using Element.Application.Rendering;
using Element.Configuration.KeyViewer;
using Element.Infrastructure.ElementNote.Ipc;
using Element.Infrastructure.Storage;
using Element.Infrastructure.TufReplay;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.Storage;

internal static class KeyViewerCountFileTests
{
  [Suite("viewer counts survive exit and replay seeks without adding replay presses to live totals")]
  public static void Counts()
  {
    string folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(folder);
    try
    {
      var tab = new KeyViewerTab
      {
        Id = "hands",
        Keys =
        {
          new KeyViewerKey
          {
            Id = "slot",
            Binding = "A",
            Ghost = new KeyViewerGhost { Enabled = true, Binding = "W" },
          },
        },
      };
      using (var file = new KeyViewerCountFile(folder, (_, error) => throw error))
      {
        var provider = new KeyCountRunStateProvider(new KeyCounterIpc(), new RecordedKeyCounts(), file.Counts);
        var live = file.Counts.Create(tab, new());
        live.Press("A", 1);
        live.Release("A", 1.1);
        live.Press("W", 1.2);
        var state = provider.CaptureRunState().Result;
        live.Press("A", 2);
        foreach (bool render in new[] { false, true })
        {
          provider.OnReplayBegin(render);
          provider.OnReplayState(state, 0);
          var replay = file.Counts.Create(tab, new());
          Equal(1, replay.Count(0));
          Equal(1, replay.GhostCount(0));
          replay.Press("W", 3);
          Equal(2, replay.GhostCount(0));
          provider.OnReplayState(state, 1000);
          Equal(1, file.Counts.Create(tab, new()).GhostCount(0));
          provider.OnReplayEnd();
          Equal(2, file.Counts.Create(tab, new()).Count(0));
        }
      }
      using var loaded = new KeyViewerCountFile(folder, (_, error) => throw error);
      var restored = loaded.Counts.Create(tab, new());
      Equal(2, restored.Count(0));
      Equal(1, restored.GhostCount(0));
      tab.Id = "feet";
      Equal(0, loaded.Counts.Create(tab, new()).Count(0));
      Check(!File.Exists(Path.Combine(folder, "Settings.xml")), "counts stay separate from settings");
    }
    finally
    {
      Directory.Delete(folder, true);
    }
  }
}
