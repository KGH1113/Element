using System;
using Element.Configuration.KeyViewer;

namespace Element.Domain.KeyViewer;

/// <summary>Notes grow from their press time and travel away once the key lets go.</summary>
internal sealed class KeyViewerNotes
{
  private const int Capacity = 2048;
  private readonly (int Slot, double Press, double End)[] _notes = new (int, double, double)[Capacity];
  private readonly KeyViewerNote[] _visible = new KeyViewerNote[Capacity];
  private readonly int[] _active;
  private readonly double _speed;
  private readonly double _height;
  private readonly double _lifetime;
  private readonly double _minimum;
  private readonly double _threshold;
  private readonly double _delay;
  private int _count;

  public KeyViewerNotes(KeyViewerNoteSettings settings, int slots)
  {
    _active = new int[slots];
    _speed = Math.Max(1, settings.Speed);
    _height = Math.Max(0, settings.TrackHeight);
    _lifetime = _height / _speed + .05;
    if (settings.DelayedNotes && settings.ShortNoteThresholdMs > 0)
    {
      _minimum = Math.Min(_height, Math.Max(0, settings.ShortNoteMinLength)) / _speed;
      _threshold = settings.ShortNoteThresholdMs / 1000d;
      _delay = Math.Max(0, (_threshold - _minimum) / 2);
    }
  }

  public int Count { get; private set; }

  public KeyViewerNote Note(int index) => _visible[index];

  public void Press(int slot, double time)
  {
    if (_count == Capacity)
      return;
    // The tab stores keys back to front. Insert on press so every frame can
    // stream notes straight into the mesh in that order. A key and its ghost
    // share a layer, so a new note goes after both of their earlier notes.
    int key = slot / 2;
    int at = _count;
    while (at > 0 && _notes[at - 1].Slot / 2 > key)
    {
      var moved = _notes[at - 1];
      _notes[at] = moved;
      // A release can arrive before Advance rebuilds the held-note indices.
      if (double.IsPositiveInfinity(moved.End))
        _active[moved.Slot] = at + 1;
      at--;
    }
    _notes[at] = (slot, time, double.PositiveInfinity);
    _active[slot] = at + 1;
    _count++;
  }

  public void Release(int slot, double time)
  {
    int index = _active[slot] - 1;
    if (index < 0)
      return;
    _active[slot] = 0;
    double press = _notes[index].Press;
    double hold = Math.Max(0, time - press);
    _notes[index].End = press + _delay + Length(hold);
  }

  // Blend short taps into full-length holds without a jump at the threshold.
  private double Length(double hold)
  {
    if (_threshold == 0)
      return hold;
    if (_delay == 0)
      return Math.Max(hold, _minimum);
    if (hold <= _minimum + _delay)
      return _minimum;
    if (hold >= _threshold)
      return hold;
    double t = (hold - _minimum - _delay) / _delay;
    return hold - _delay + _delay * t * t * (3 - 2 * t);
  }

  public void Advance(double now)
  {
    Count = 0;
    int kept = 0;
    for (int i = 0; i < _count; i++)
    {
      var note = _notes[i];
      if (now >= note.End + _lifetime - 1e-9)
        continue;
      if (kept != i)
        _notes[kept] = note;
      kept++;
      if (double.IsPositiveInfinity(note.End))
        _active[note.Slot] = kept;
      double start = note.Press + _delay;
      if (now + 1e-9 < start)
        continue;
      double near = Math.Min(_height, Math.Max(0, now - note.End) * _speed);
      double far = Math.Min(_height, Math.Max(0, now - start) * _speed);
      _visible[Count++] = new KeyViewerNote(note.Slot / 2, note.Slot % 2 != 0, (float)near, (float)far);
    }
    _count = kept;
  }
}
