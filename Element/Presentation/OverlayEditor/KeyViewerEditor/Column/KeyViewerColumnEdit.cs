using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// What the column's rows edit: the picked keys, their ghosts or stats in
/// the screen's working tab, and the viewer's notes. A row reads the first
/// picked one and writes every picked one that has the setting, so several
/// keys picked are styled together. Every change is handed to the screen as
/// an undo step, the field being the step's key.
/// </summary>
internal sealed class KeyViewerColumnEdit : Observable
{
  public const float NewSize = 60,
    NewGap = 10;

  private readonly IKeyViewerColumnContext _context;
  private readonly IKeyViewerColumnActions _actions;
  private readonly List<int> _keys = new();
  private readonly List<int> _stats = new();
  private KeyViewerTab _tab;
  private KeyViewerSettings _viewers;
  private int _shownCount;

  public KeyViewerColumnEdit(IKeyViewerColumnContext context, IKeyViewerColumnActions actions)
  {
    _context = context;
    _actions = actions;
  }

  /// <summary>Reads the tab, the settings and the selection from the screen again.</summary>
  public void Load()
  {
    _tab = _context.Tab;
    _viewers = _context.Viewers;
    _keys.Clear();
    _stats.Clear();
    KeyViewerColumnSelection selection = _context.Selection ?? KeyViewerColumnSelection.None;
    if (_tab != null)
    {
      foreach (int key in selection.Keys)
        if (key >= 0 && key < (_tab.Keys?.Count ?? 0) && _tab.Keys[key] != null && !_keys.Contains(key))
          _keys.Add(key);
      foreach (int stat in selection.Stats)
        if (stat >= 0 && stat < (_tab.Stats?.Count ?? 0) && _tab.Stats[stat] != null && !_stats.Contains(stat))
          _stats.Add(stat);
    }
    Changed();
  }

  /// <summary>Once a frame: a count that changed (a key pressed on the canvas) shows.</summary>
  public void Poll()
  {
    if (_keys.Count > 0 && _context.CountOf(_keys[0]) != _shownCount)
      Changed();
  }

  public KeyViewerTab Tab
  {
    get
    {
      Reading();
      return _tab;
    }
  }

  public int KeyCount
  {
    get
    {
      Reading();
      return _keys.Count;
    }
  }

  public int StatCount
  {
    get
    {
      Reading();
      return _stats.Count;
    }
  }

  /// <summary>The picked keys, by place in the tab.</summary>
  public IReadOnlyList<int> Keys => _keys;

  /// <summary>The first picked key; null when none is.</summary>
  public KeyViewerKey FirstKey
  {
    get
    {
      Reading();
      return _keys.Count > 0 ? _tab.Keys[_keys[0]] : null;
    }
  }

  /// <summary>The first picked stat; null when none is.</summary>
  public KeyViewerStat FirstStat
  {
    get
    {
      Reading();
      return _stats.Count > 0 ? _tab.Stats[_stats[0]] : null;
    }
  }

  // ---- The picked keys' settings ----

  /// <summary>What the first picked key (its ghost) that has <paramref name="field"/> holds.</summary>
  public T Get<T>(KeyViewerFaceField<T> field, bool ghost)
  {
    Reading();
    int count = FaceCount(ghost);
    for (int i = 0; i < count; i++)
    {
      KeyViewerFace face = FaceAt(i, ghost);
      if (field.Has(face))
        return field.Get(face);
    }
    return default;
  }

  /// <summary>Whether the picked ones that have <paramref name="field"/> hold different values.</summary>
  public bool Differs<T>(KeyViewerFaceField<T> field, bool ghost)
  {
    Reading();
    bool first = true;
    T value = default;
    int count = FaceCount(ghost);
    for (int i = 0; i < count; i++)
    {
      KeyViewerFace face = FaceAt(i, ghost);
      if (!field.Has(face))
        continue;
      T next = field.Get(face);
      if (first)
      {
        value = next;
        first = false;
      }
      else if (!EqualityComparer<T>.Default.Equals(value, next))
        return true;
    }
    return false;
  }

  /// <summary>Writes <paramref name="value"/> on every picked key (ghost, stat) that has <paramref name="field"/>.</summary>
  public void Set<T>(KeyViewerFaceField<T> field, bool ghost, T value)
  {
    bool changed = false;
    int count = FaceCount(ghost);
    for (int i = 0; i < count; i++)
    {
      KeyViewerFace face = FaceAt(i, ghost);
      if (!field.Has(face) || EqualityComparer<T>.Default.Equals(field.Get(face), value))
        continue;
      field.Set(face, value);
      changed = true;
    }
    if (!changed)
      return;
    Changed();
    _actions.Edited(field);
  }

  /// <summary>The key (or its ghost's key) the first picked key is bound to; empty for none.</summary>
  public string Binding(bool ghost)
  {
    KeyViewerKey key = FirstKey;
    if (key == null)
      return "";
    return (ghost ? key.Ghost?.Binding : key.Binding) ?? "";
  }

  /// <summary>
  /// Binds the first picked key (or its ghost) to <paramref name="binding"/>.
  /// Its words follow the key when they named the key it had.
  /// </summary>
  public void Bind(bool ghost, string binding, string label, string oldLabel)
  {
    KeyViewerKey key = FirstKey;
    if (key == null || string.IsNullOrEmpty(binding))
      return;
    if (ghost)
    {
      KeyViewerGhost owned = key.Ghost ??= new();
      if (owned.Binding == binding)
        return;
      if (string.IsNullOrEmpty(owned.DisplayText) || owned.DisplayText == oldLabel)
        owned.DisplayText = label ?? "";
      owned.Binding = binding;
      owned.Enabled = true;
    }
    else
    {
      if (key.Binding == binding)
        return;
      if (string.IsNullOrEmpty(key.DisplayText) || key.DisplayText == oldLabel)
        key.DisplayText = label ?? "";
      key.Binding = binding;
    }
    Changed();
    _actions.Edited(null);
  }

  // ---- The count ----

  /// <summary>How many times the first picked key was pressed.</summary>
  public int Count
  {
    get
    {
      Reading();
      _shownCount = _keys.Count > 0 ? _context.CountOf(_keys[0]) : 0;
      return _shownCount;
    }
  }

  /// <summary>Sets every picked key's count; 0 starts them over.</summary>
  public void SetCount(int count)
  {
    count = Mathf.Max(0, count);
    // The screen reads the pick again after each count it takes.
    foreach (int key in _keys.ToArray())
      _actions.SetCount(key, count);
    Changed();
  }

  // ---- The viewer ----

  /// <summary>Whether this viewer keeps notes of its own rather than every viewer's.</summary>
  public bool OwnNotes
  {
    get
    {
      Reading();
      return _tab != null && _tab.OwnNotes;
    }
  }

  /// <summary>The notes this viewer draws: its own, or every viewer's.</summary>
  public T Notes<T>(KeyViewerNotesField<T> field)
  {
    Reading();
    KeyViewerNoteSettings notes = _tab?.NotesOr(_viewers?.Notes) ?? _viewers?.Notes;
    return notes == null ? default : field.Get(notes);
  }

  /// <summary>
  /// Changes this viewer's notes. The first change makes them its own,
  /// starting from every viewer's; every viewer's are never changed here.
  /// </summary>
  public void SetNotes<T>(KeyViewerNotesField<T> field, T value)
  {
    if (_tab == null)
      return;
    if (EqualityComparer<T>.Default.Equals(Notes(field), value))
      return;
    if (!_tab.OwnNotes)
    {
      _tab.Notes = (_viewers?.Notes ?? new KeyViewerNoteSettings()).Clone();
      _tab.OwnNotes = true;
    }
    field.Set(_tab.Notes, value);
    Changed();
    _actions.Edited(field);
  }

  /// <summary>This viewer drops its own notes and draws every viewer's again.</summary>
  public void SameAsEveryViewer()
  {
    if (_tab == null || !_tab.OwnNotes)
      return;
    _tab.OwnNotes = false;
    _tab.Notes = (_viewers?.Notes ?? new KeyViewerNoteSettings()).Clone();
    Changed();
    _actions.Edited(null);
  }

  /// <summary>The room around a viewer's keys.</summary>
  public float Padding
  {
    get
    {
      Reading();
      return _viewers?.Padding ?? 0;
    }
    set
    {
      if (_viewers == null || _viewers.Padding == value)
        return;
      _viewers.Padding = Mathf.Max(0, value);
      Changed();
      _actions.Edited(nameof(Padding));
    }
  }

  // ---- Adding ----

  /// <summary>A new key right of everything on the viewer; its place in the tab.</summary>
  public int AddKey()
  {
    if (_tab == null)
      return -1;
    _tab.Keys ??= new();
    Vector2 at = NextPlace();
    _tab.Keys.Add(
      new KeyViewerKey
      {
        Id = NewId(_tab.Id + "-k"),
        X = at.x,
        Y = at.y,
        Width = NewSize,
        Height = NewSize,
      }
    );
    Changed();
    _actions.Edited(null);
    return _tab.Keys.Count - 1;
  }

  /// <summary>A new stat box right of everything on the viewer; its place in the tab.</summary>
  public int AddStat(KeyViewerStatKind kind)
  {
    if (_tab == null)
      return -1;
    _tab.Stats ??= new();
    Vector2 at = NextPlace();
    _tab.Stats.Add(
      new KeyViewerStat
      {
        Id = NewId(_tab.Id + "-s"),
        Kind = kind,
        X = at.x,
        Y = at.y,
        Width = NewSize,
        Height = NewSize,
      }
    );
    Changed();
    _actions.Edited(null);
    return _tab.Stats.Count - 1;
  }

  // Past the right end of the keys and stats, on the top line; at 0, 0 on an empty viewer.
  private Vector2 NextPlace()
  {
    bool any = false;
    float right = 0,
      top = 0;
    void Take(float x, float y, float width)
    {
      right = any ? Mathf.Max(right, x + width) : x + width;
      top = any ? Mathf.Min(top, y) : y;
      any = true;
    }
    foreach (KeyViewerKey key in _tab.Keys)
      if (key != null)
        Take(key.X, key.Y, key.Width);
    foreach (KeyViewerStat stat in _tab.Stats ?? new())
      if (stat != null)
        Take(stat.X, stat.Y, stat.Width);
    return any ? new Vector2(right + NewGap, top) : Vector2.zero;
  }

  private string NewId(string prefix)
  {
    for (int n = (_tab.Keys?.Count ?? 0) + (_tab.Stats?.Count ?? 0); ; n++)
    {
      string id = prefix + n;
      if (!Taken(id))
        return id;
    }
  }

  private bool Taken(string id)
  {
    foreach (KeyViewerKey key in _tab.Keys ?? new())
      if (key != null && key.Id == id)
        return true;
    foreach (KeyViewerStat stat in _tab.Stats ?? new())
      if (stat != null && stat.Id == id)
        return true;
    return false;
  }

  // ---- Faces ----

  // A ghost page styles the picked keys' ghosts; any other the keys, then the stats.
  private int FaceCount(bool ghost) => ghost ? _keys.Count : _keys.Count + _stats.Count;

  private KeyViewerFace FaceAt(int index, bool ghost) =>
    index < _keys.Count
      ? new KeyViewerFace(_tab.Keys[_keys[index]], ghost)
      : new KeyViewerFace(_tab.Stats[_stats[index - _keys.Count]]);
}
