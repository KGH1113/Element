using System.Collections.Generic;
using Element.Configuration.KeyViewer;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>A step remembers every viewer. Unchanged viewers share their last saved copy during a drag.</summary>
internal sealed class KeyViewerSnapshot
{
  public readonly KeyViewerSettings Settings;
  public readonly HashSet<string> Resets;

  /// <summary>Counts the player typed, by viewer and key id, waiting for Done.</summary>
  public readonly Dictionary<string, Dictionary<string, int>> Counts;
  public string Id;

  public KeyViewerSnapshot(
    KeyViewerSettings working,
    string id,
    HashSet<string> resets,
    Dictionary<string, Dictionary<string, int>> counts,
    KeyViewerSnapshot previous
  )
  {
    Id = id;
    Resets = new(resets);
    Counts = Copy(counts);
    Settings = new() { Notes = working.Notes.Clone(), Padding = working.Padding };
    for (int i = 0; i < working.Tabs.Count; i++)
    {
      KeyViewerTab tab = working.Tabs[i];
      KeyViewerTab old = previous != null && i < previous.Settings.Tabs.Count ? previous.Settings.Tabs[i] : null;
      Settings.Tabs.Add(tab.SameAs(old) ? old : tab.Clone());
    }
  }

  public static Dictionary<string, Dictionary<string, int>> Copy(Dictionary<string, Dictionary<string, int>> counts)
  {
    Dictionary<string, Dictionary<string, int>> copy = new();
    foreach (var tab in counts)
      copy[tab.Key] = new(tab.Value);
    return copy;
  }

  public static bool Same(Dictionary<string, Dictionary<string, int>> a, Dictionary<string, Dictionary<string, int>> b)
  {
    if (a.Count != b.Count)
      return false;
    foreach (var tab in a)
    {
      if (!b.TryGetValue(tab.Key, out var other) || other.Count != tab.Value.Count)
        return false;
      foreach (var key in tab.Value)
        if (!other.TryGetValue(key.Key, out int count) || count != key.Value)
          return false;
    }
    return true;
  }
}
