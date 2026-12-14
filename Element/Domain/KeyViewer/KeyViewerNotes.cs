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
    _notes[_count] = (slot, time, double.PositiveInfinity);
    _active[slot] = ++_count;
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
