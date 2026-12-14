using System;
using System.Collections.Generic;

namespace Element.Configuration.KeyViewer;

/// <summary>
/// Element's key viewers, one list for the whole of Element like ElementNote's
/// tabs. An overlay element shows one of them by its id. They follow the profile.
/// </summary>
[Serializable]
[CopiedInPlace]
public sealed class KeyViewerSettings
{
  public List<KeyViewerTab> Tabs = new();

  /// <summary>How the notes rain for every viewer that doesn't keep its own.</summary>
  public KeyViewerNoteSettings Notes = new();

  /// <summary>Room around a viewer's keys, in 1080p pixels, so glows and outside counts aren't cut off.</summary>
  public float Padding = 30;

  /// <summary>The viewer with <paramref name="id"/>, or null.</summary>
  public KeyViewerTab Find(string id)
  {
    if (Tabs == null || string.IsNullOrEmpty(id))
      return null;
    foreach (KeyViewerTab tab in Tabs)
      if (tab != null && tab.Id == id)
        return tab;
    return null;
  }

  public KeyViewerSettings Clone() =>
    new()
    {
      Tabs = KeyViewerCopy.Clone(Tabs, tab => tab.Clone()),
      Notes = (Notes ?? new()).Clone(),
      Padding = Padding,
    };

  public bool SameAs(KeyViewerSettings other) =>
    other != null
    && KeyViewerCopy.Same(Tabs, other.Tabs, (a, b) => a.SameAs(b))
    && (Notes?.SameAs(other.Notes) ?? other.Notes == null)
    && Padding == other.Padding;
}
