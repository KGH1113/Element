using System;
using System.Collections.Generic;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>One edit across all viewers. Count resets and typed counts wait for Done so they too can be undone.</summary>
internal sealed class KeyViewerSession
{
  private readonly ElementSettings _settings;
  private readonly UndoStack<KeyViewerSnapshot> _history = new(50, .5f);
  private readonly Action<string> _resetCounts;
  private readonly Func<string, string, int> _countOf;
  private readonly Action<string, string, int> _setCount;
  private KeyViewerSnapshot _before;
  private HashSet<string> _resets = new();
  private Dictionary<string, Dictionary<string, int>> _counts = new();

  /// <param name="countOf">A key's saved count, by viewer and key id.</param>
  /// <param name="setCount">Keeps a typed count, on Done.</param>
  public KeyViewerSession(
    ElementSettings settings,
    string id,
    Action<string> resetCounts,
    Func<string, string, int> countOf = null,
    Action<string, string, int> setCount = null
  )
  {
    _settings = settings;
    _resetCounts = resetCounts;
    _countOf = countOf;
    _setCount = setCount;
    Working = settings.KeyViewers.Clone();
    Tab = Working.Find(id) ?? Working.Tabs.Find(t => t != null);
    _before = Capture();
  }

  public KeyViewerSettings Working { get; private set; }
  public KeyViewerTab Tab { get; private set; }
  public bool Dirty => _resets.Count > 0 || _counts.Count > 0 || !Working.SameAs(_settings.KeyViewers);

  private KeyViewerSnapshot Capture() => new(Working, Tab?.Id, _resets, _counts, _before);

  public void Choose(KeyViewerTab tab)
  {
    Tab = tab;
    _before.Id = tab?.Id;
    _history.Break();
  }

  public void Edited(object mergeKey, float now)
  {
    if (
      Working.SameAs(_before.Settings)
      && _resets.SetEquals(_before.Resets)
      && KeyViewerSnapshot.Same(_counts, _before.Counts)
    )
      return;
    _history.Record(_before, _history.Continues(mergeKey, now));
    _before = Capture();
  }

  public bool Move(bool redo)
  {
    KeyViewerSnapshot next;
    if (!(redo ? _history.Redo(_before, out next) : _history.Undo(_before, out next)))
      return false;
    _history.Break();
    _before = next;
    Working = next.Settings.Clone();
    Tab = Working.Find(next.Id);
    _resets = new(next.Resets);
    _counts = KeyViewerSnapshot.Copy(next.Counts);
    return true;
  }

  public void Add(KeyViewerLimb limb, string name)
  {
    Tab = new()
    {
      Id = Guid.NewGuid().ToString("N"),
      Name = name,
      Limb = limb,
    };
    Working.Tabs.Add(Tab);
    Edited(null, 0);
  }

  public void Rename(KeyViewerTab tab, string name)
  {
    name = name.Trim();
    if (name.Length == 0)
      return;
    int limit = Math.Min(KeyViewerTab.MaxNameLength, name.Length);
    if (char.IsHighSurrogate(name[limit - 1]))
      limit--;
    if (limit == 0)
      return;
    tab.Name = name.Substring(0, limit);
    Edited(null, 0);
  }

  /// <summary>How many times a key was pressed, as it will be after Done.</summary>
  public int Count(KeyViewerTab tab, KeyViewerKey key)
  {
    if (tab == null || key == null)
      return 0;
    if (_counts.TryGetValue(tab.Id, out var typed) && typed.TryGetValue(key.Id, out int count))
      return count;
    return _resets.Contains(tab.Id) ? 0 : _countOf?.Invoke(tab.Id, key.Id) ?? 0;
  }

  /// <summary>The player typed a key's count (0 starts it over): a step to undo, kept on Done.</summary>
  public void SetCount(KeyViewerTab tab, KeyViewerKey key, int count)
  {
    if (tab == null || key == null || Count(tab, key) == count)
      return;
    if (!_counts.TryGetValue(tab.Id, out var typed))
      _counts[tab.Id] = typed = new();
    typed[key.Id] = Math.Max(0, count);
    Edited(null, 0);
  }

  public void ResetCounts(KeyViewerTab tab)
  {
    _resets.Add(tab.Id);
    _counts.Remove(tab.Id);
    Edited(null, 0);
  }

  public void ResetLayout(KeyViewerTab tab)
  {
    KeyViewerTab fresh =
      KeyViewerFirstRun.Tabs().Find(t => t.Id == tab.Id) ?? new KeyViewerTab { Id = tab.Id, Limb = tab.Limb };
    fresh.Name = tab.Name;
    Working.Tabs[Working.Tabs.IndexOf(tab)] = fresh;
    if (Tab == tab)
      Tab = fresh;
    Edited(null, 0);
  }

  public void Delete(KeyViewerTab tab)
  {
    Working.Tabs.Remove(tab);
    if (Tab == tab)
      Tab = First(tab.Limb) ?? Working.Tabs.Find(t => t != null);
    _resets.Remove(tab.Id);
    _counts.Remove(tab.Id);
    Edited(null, 0);
  }

  public KeyViewerTab First(KeyViewerLimb limb) =>
    Working.Find(limb == KeyViewerLimb.Hand ? KeyViewerFirstRun.HandTab : KeyViewerFirstRun.FootTab)
    ?? Working.Tabs.Find(t => t?.Limb == limb);

  public void Finish(bool commit)
  {
    if (!commit || !Dirty)
      return;
    _settings.KeyViewers = Working.Clone();
    foreach (string id in _resets)
      _resetCounts(id);
    foreach (var tab in _counts)
    foreach (var key in tab.Value)
      _setCount?.Invoke(tab.Key, key.Key, key.Value);
  }
}
