using System.Collections.Generic;
using Element.Configuration.KeyViewer;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>A step remembers every viewer. Unchanged viewers share their last saved copy during a drag.</summary>
internal sealed class KeyViewerSnapshot
{
  public readonly KeyViewerSettings Settings;
  public readonly HashSet<string> Resets;
  public string Id;

  public KeyViewerSnapshot(KeyViewerSettings working, string id, HashSet<string> resets, KeyViewerSnapshot previous)
  {
    Id = id;
    Resets = new(resets);
    Settings = new() { Notes = working.Notes.Clone(), Padding = working.Padding };
    for (int i = 0; i < working.Tabs.Count; i++)
    {
      KeyViewerTab tab = working.Tabs[i];
      KeyViewerTab old = previous != null && i < previous.Settings.Tabs.Count ? previous.Settings.Tabs[i] : null;
      Settings.Tabs.Add(tab.SameAs(old) ? old : tab.Clone());
    }
  }
}
