using System;
using System.Collections.Generic;
using Element.Configuration.KeyViewer;

namespace Element.Domain.KeyViewer;

/// <summary>One viewer's play state for the keys, bindings and note settings of a tab.</summary>
internal sealed class KeyViewerPlay : IKeyViewerLive
{
  private readonly string[] _ids;
  private readonly bool[] _noteEnabled;
  private readonly KeyViewerStatKind[] _kinds;
  private readonly KeyViewerBinding[] _bindings;
  private readonly bool[] _down;
  private readonly bool[] _ghost;
  private readonly int[] _counts;
  private readonly double[] _countedAt;
  private readonly double[] _stats;
  private readonly KeyViewerStats _samples = new();
  private readonly KeyViewerNotes _notes;
  private readonly double _delay;
  private readonly Queue<(int Slot, bool Down, double Time)> _waiting;
  private int _total;

  public KeyViewerPlay(KeyViewerTab tab, KeyViewerNoteSettings notes)
  {
    notes = tab.NotesOr(notes);
    // A tab can be edited in place before the viewer saves its previous counts.
    _ids = new string[tab.Keys.Count];
    _kinds = new KeyViewerStatKind[tab.Stats.Count];
    for (int i = 0; i < _kinds.Length; i++)
      _kinds[i] = tab.Stats[i].Kind;
    int slots = tab.Keys.Count * 2;
    _bindings = new KeyViewerBinding[slots];
    _noteEnabled = new bool[slots];
    _counts = new int[slots];
    _countedAt = new double[slots];
    _down = new bool[slots];
    _ghost = new bool[tab.Keys.Count];
    _stats = new double[tab.Stats.Count];
    _notes = new KeyViewerNotes(notes, slots);
    _delay = Math.Max(0, notes.KeyDisplayDelayMs) / 1000d;
    if (_delay > 0)
      _waiting = new Queue<(int, bool, double)>(4096);
    for (int i = 0; i < tab.Keys.Count; i++)
    {
      KeyViewerKey key = tab.Keys[i];
      _ids[i] = key.Id;
      _noteEnabled[2 * i] = key.Note.Enabled;
      _bindings[2 * i] = new KeyViewerBinding(key.Binding);
      if (key.Ghost != null && key.Ghost.IsActiveFor(key.Binding))
      {
        _bindings[2 * i + 1] = new KeyViewerBinding(key.Ghost.Binding);
        _noteEnabled[2 * i + 1] = key.Ghost.Note.Enabled;
      }
      _countedAt[2 * i] = _countedAt[2 * i + 1] = -1;
    }
  }

  public event Action<int, bool, int> CountChanged;

  public double Now { get; private set; }
  public int Revision { get; private set; }

  public bool IsDown(int key) => _down[2 * key];

  public bool GhostDown(int key) => _down[2 * key + 1];

  public bool ShowsGhost(int key) => _ghost[key];

  public int Count(int key) => _counts[2 * key];

  public int GhostCount(int key) => _counts[2 * key + 1];

  public double CountedAt(int key) => _countedAt[2 * key];

  public double GhostCountedAt(int key) => _countedAt[2 * key + 1];

  public double Stat(int stat) => _kinds[stat] == KeyViewerStatKind.Total ? _total : _stats[stat];

  public int NoteCount => _notes.Count;

  public KeyViewerNote Note(int index) => _notes.Note(index);

  public void Press(string binding, double time) => Change(binding, true, time);

  public void Release(string binding, double time) => Change(binding, false, time);

  private void Change(string binding, bool down, double time)
  {
    if (string.IsNullOrEmpty(binding))
      return;
    for (int slot = 0; slot < _bindings.Length; slot++)
    {
      KeyViewerBinding match = _bindings[slot];
      if (match == null)
        continue;
      bool previous = match.Down;
      if (!match.Change(binding, down))
        continue;
      if (match.Down != previous)
      {
        if (down)
        {
          _samples.Press(time);
          if (_noteEnabled[slot])
            _notes.Press(slot, time);
        }
        else
          _notes.Release(slot, time);
      }
      if (_waiting == null)
        Display(slot, down, time);
      else
        _waiting.Enqueue((slot, down, time + _delay));
    }
  }

  private void Display(int slot, bool down, double time)
  {
    _down[slot] = down;
    if (down)
    {
      _ghost[slot / 2] = slot % 2 != 0;
      _counts[slot]++;
      _countedAt[slot] = time;
      _total++;
      CountChanged?.Invoke(slot / 2, slot % 2 != 0, _counts[slot]);
    }
    Revision++;
  }

  public void Advance(double now)
  {
    Now = now;
    while (_waiting != null && _waiting.Count > 0 && _waiting.Peek().Time <= now + 1e-9)
    {
      var next = _waiting.Dequeue();
      Display(next.Slot, next.Down, next.Time);
    }
    _samples.Advance(now);
    for (int i = 0; i < _stats.Length; i++)
    {
      double value = _samples.Value(_kinds[i]);
      if (_stats[i] == value)
        continue;
      _stats[i] = value;
      Revision++;
    }
    _notes.Advance(now);
  }

  public Dictionary<string, (int Count, int GhostCount)> SnapshotCounts()
  {
    Dictionary<string, (int, int)> result = new(StringComparer.Ordinal);
    for (int i = 0; i < _ids.Length; i++)
      result[_ids[i]] = (Count(i), GhostCount(i));
    return result;
  }

  /// <summary>Missing keys start at zero. Restoring a counter never plays its bounce.</summary>
  public void RestoreCounts(IReadOnlyDictionary<string, (int Count, int GhostCount)> counts)
  {
    _total = 0;
    for (int i = 0; i < _ids.Length; i++)
    {
      (int Count, int GhostCount) saved = default;
      counts?.TryGetValue(_ids[i], out saved);
      if (Count(i) != saved.Count || GhostCount(i) != saved.GhostCount)
        Revision++;
      _counts[2 * i] = saved.Count;
      _counts[2 * i + 1] = saved.GhostCount;
      _countedAt[2 * i] = _countedAt[2 * i + 1] = -1;
      _total += saved.Count + saved.GhostCount;
    }
  }
}
