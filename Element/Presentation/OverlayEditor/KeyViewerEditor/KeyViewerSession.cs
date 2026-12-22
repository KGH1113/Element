using System;
using System.Collections.Generic;
using Element.Application.Images;
using Element.Application.KeyViewer;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>One edit across all viewers. Count resets and typed counts wait for Done so they too can be undone.</summary>
internal sealed class KeyViewerSession
{
  private readonly ElementSettings _settings;
  private readonly string _originalId;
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
    _originalId = Tab?.Id;
    _before = Capture();
  }

  public KeyViewerSettings Working { get; private set; }
  public KeyViewerTab Tab { get; private set; }
  public bool Dirty =>
    Tab?.Id != _originalId || _resets.Count > 0 || _counts.Count > 0 || !Working.SameAs(_settings.KeyViewers);
  public bool CanUndo => _history.CanUndo;
  public bool CanRedo => _history.CanRedo;

  private KeyViewerSnapshot Capture() => new(Working, Tab?.Id, _resets, _counts, _before);

  public void Choose(KeyViewerTab tab)
  {
    if (tab == null || tab == Tab || !Working.Tabs.Contains(tab))
      return;
    Tab = tab;
    Edited(null, 0);
  }

  public void Edited(object mergeKey, float now)
  {
    if (
      Tab?.Id == _before.Id
      && Working.SameAs(_before.Settings)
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

  /// <summary>An empty viewer. It has no name until the player types one, so no language is saved.</summary>
  public void Add(KeyViewerLimb limb)
  {
    Tab = new() { Id = Guid.NewGuid().ToString("N"), Limb = limb };
    Working.Tabs.Add(Tab);
    Edited(null, 0);
  }

  /// <summary>Copies a layout. Counts are keyed by viewer id, so the copy starts at zero.</summary>
  public void Duplicate(KeyViewerTab source)
  {
    if (source == null)
      return;
    Tab = source.Clone();
    Tab.Id = Guid.NewGuid().ToString("N");
    Tab.Name = CopyName(source.Name);
    Working.Tabs.Add(Tab);
    Edited(null, 0);
  }

  /// <summary>Each import gets its own ids and counts. The entire selection is one step, even for a full file.</summary>
  public bool Import(KeyViewerPreset preset, IReadOnlyList<KeyViewerTab> selected, IOverlayImageLibrary images)
  {
    var copies = new List<KeyViewerTab>();
    KeyViewerTab preferred = null;
    foreach (var source in selected)
    {
      var copy = source.Clone();
      copy.Id = Guid.NewGuid().ToString("N");
      copies.Add(copy);
      if (source == preset.Preferred)
        preferred = copy;
    }
    if (copies.Count == 0)
      return true;
    bool complete = preset.StorePictures(copies, images);
    foreach (var copy in copies)
    {
      copy.Name = ShortName(copy.Name, KeyViewerTab.MaxNameLength);
      if (Working.Tabs.Exists(t => t?.Name == copy.Name))
        copy.Name = CopyName(copy.Name);
      Working.Tabs.Add(copy);
    }
    Tab = preferred ?? copies[0];
    Edited(null, 0);
    return complete;
  }

  // A copy of an unnamed viewer stays unnamed rather than being called just a number.
  private string CopyName(string stem)
  {
    if (string.IsNullOrWhiteSpace(stem))
      return "";
    for (int number = 2; ; number++)
    {
      string suffix = " " + number;
      string name = ShortName(stem, KeyViewerTab.MaxNameLength - suffix.Length) + suffix;
      if (Working.Tabs.Exists(other => other?.Name == name))
        continue;
      return name;
    }
  }

  private static string ShortName(string name, int max)
  {
    name = (name ?? "").Trim();
    int limit = Math.Min(max, name.Length);
    if (limit > 0 && char.IsHighSurrogate(name[limit - 1]))
      limit--;
    return name.Substring(0, limit).TrimEnd();
  }

  public void Rename(KeyViewerTab tab, string name)
  {
    name = ShortName(name, KeyViewerTab.MaxNameLength);
    if (name.Length == 0)
      return;
    tab.Name = name;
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

  // Hidden placements and earlier saves with only a limb still depend on their resolved layout.
  public bool InUse(KeyViewerTab tab) => Placements(tab) != 0;

  // Include the pending switch. The overlay still points to the original until Done.
  public int PlacementCount => Tab == null ? 0 : Placements(Tab) + (Tab.Id == _originalId ? 0 : 1);

  private int Placements(KeyViewerTab tab)
  {
    if (tab == null || _settings.OverlayLayouts == null)
      return 0;
    int count = 0;
    foreach (var layout in _settings.OverlayLayouts)
      if (
        layout?.TemplateId == OverlayElementKinds.KeyViewer
        && KeyViewerLayout.Resolve(_settings.KeyViewers, layout.KeyViewer)?.Id == tab.Id
      )
        count++;
    return count;
  }

  public void Delete(KeyViewerTab tab)
  {
    if (Working.Tabs.Count <= 1 || tab == null || InUse(tab))
      return;
    int index = Working.Tabs.IndexOf(tab);
    if (index < 0)
      return;
    Working.Tabs.Remove(tab);
    if (Tab == tab)
      Tab = Working.Tabs[Math.Min(index, Working.Tabs.Count - 1)];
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
    if (!Working.SameAs(_settings.KeyViewers))
      _settings.KeyViewers = Working.Clone();
    foreach (string id in _resets)
      _resetCounts?.Invoke(id);
    foreach (var tab in _counts)
    foreach (var key in tab.Value)
      _setCount?.Invoke(tab.Key, key.Key, key.Value);
  }
}
