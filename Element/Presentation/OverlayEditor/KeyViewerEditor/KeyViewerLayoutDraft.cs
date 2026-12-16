using System;
using System.Collections.Generic;
using Element.Application.KeyViewer;
using Element.Configuration;
using Element.Domain.KeyViewer;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>
/// The overlay editor previews the layouts accepted in the viewer editor.
/// Count changes stay here until Save, so cancelling the overlay cannot erase play data.
/// </summary>
internal sealed class KeyViewerLayoutDraft
{
  private readonly ElementSettings _preferences;
  private readonly KeyViewerCounts _saved;
  private HashSet<string> _resets = new();
  private Dictionary<string, Dictionary<string, int>> _changes = new();
  private KeyViewerSnapshot _opening;
  private KeyViewerSnapshot _current;

  public KeyViewerLayoutDraft(ElementSettings preferences, KeyViewerCounts saved)
  {
    _preferences = preferences;
    _saved = saved;
  }

  public void Open()
  {
    _resets.Clear();
    _changes.Clear();
    _opening = Capture();
  }

  public KeyViewerSnapshot Capture()
  {
    if (
      _current != null
      && _current.Settings.SameAs(_preferences.KeyViewers)
      && _resets.SetEquals(_current.Resets)
      && KeyViewerSnapshot.Same(_changes, _current.Counts)
    )
      return _current;
    return _current = new KeyViewerSnapshot(_preferences.KeyViewers, null, _resets, _changes, _current);
  }

  public void Restore(KeyViewerSnapshot state)
  {
    if (state == null || state == _current)
      return;
    _current = state;
    _preferences.KeyViewers = state.Settings.Clone();
    _resets = new(state.Resets);
    _changes = KeyViewerSnapshot.Copy(state.Counts);
  }

  public bool Edited =>
    _opening != null && (_resets.Count > 0 || _changes.Count > 0 || !_opening.Settings.SameAs(_preferences.KeyViewers));

  public int Count(string viewer, string key)
  {
    if (_changes.TryGetValue(viewer, out var counts) && counts.TryGetValue(key, out int count))
      return count;
    return _resets.Contains(viewer) ? 0 : _saved.Count(viewer, key);
  }

  public void Reset(string viewer)
  {
    _resets.Add(viewer);
    _changes.Remove(viewer);
  }

  public void SetCount(string viewer, string key, int count)
  {
    if (!_changes.TryGetValue(viewer, out var counts))
      _changes[viewer] = counts = new();
    counts[key] = Math.Max(0, count);
  }

  public void Close(bool save)
  {
    if (_opening == null)
      return;
    if (save)
    {
      foreach (string id in _resets)
        _saved.ClearTab(id);
      foreach (var viewer in _changes)
      foreach (var key in viewer.Value)
        _saved.SetCount(viewer.Key, key.Key, key.Value);
    }
    else if (!_opening.Settings.SameAs(_preferences.KeyViewers))
      _preferences.KeyViewers = _opening.Settings.Clone();
    _opening = _current = null;
    _resets.Clear();
    _changes.Clear();
  }
}
