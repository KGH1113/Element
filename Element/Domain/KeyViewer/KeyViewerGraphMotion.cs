using System;

namespace Element.Domain.KeyViewer;

/// <summary>
/// The numbers a graph is drawn from while they glide to the ones in its history, as ElementNote's
/// graph panel does: every time a sample comes in, each number moves from where it is drawn now to
/// its new value in 150 ms, slowing as it arrives (cubic ease-out); a sample coming
/// before it has arrived sets off from wherever it had got to. The time is the play time the
/// owner gives, never a clock, so the same play draws the same frames; the biggest number and the
/// average are the history's own and do not glide. At most 60 steps a second are taken, and none
/// once everything has arrived. Everything is in fixed arrays that are only replaced when the
/// graph changes its length.
/// </summary>
internal sealed class KeyViewerGraphMotion : IKeyViewerGraphSamples
{
  /// <summary>Seconds a move takes.</summary>
  public const double Duration = .15;

  /// <summary>Seconds between two steps at the soonest.</summary>
  public const double Step = 1.0 / 60;

  // ElementNote does not animate a history that is this close already.
  private const float Close = .001f;

  private readonly KeyViewerGraphHistory _history;
  private float[] _shown;
  private float[] _from;
  private float[] _to;
  private bool _moving;
  private double _start;
  private double _lastStep;
  private float _drawnMax;
  private float _drawnAverage;

  public KeyViewerGraphMotion(KeyViewerGraphHistory history)
  {
    _history = history;
    _shown = new float[history.Count];
    _from = new float[history.Count];
    _to = new float[history.Count];
    Copy(history, _shown);
    _drawnMax = history.Max;
    _drawnAverage = history.Average;
  }

  public int Count => _shown.Length;

  /// <summary>The number drawn <paramref name="index"/> places from the oldest.</summary>
  public float this[int index] => _shown[index];

  public float Max => _history.Max;

  public float Average => _history.Average;

  /// <summary>Whether the numbers are still on their way.</summary>
  public bool Moving => _moving;

  /// <summary>
  /// The history has new numbers, at play time <paramref name="now"/>: sets off from what is drawn now.
  /// True when something that is drawn has changed (a number, the top or the average).
  /// </summary>
  public bool Retarget(double now)
  {
    if (!Finite(now))
      return false;
    int count = _history.Count;
    bool resized = _shown.Length != count;
    if (resized)
      Resample(count);
    Array.Copy(_shown, _from, count);
    bool close = true;
    for (int i = 0; i < count; i++)
    {
      _to[i] = _history[i];
      if (Math.Abs(_from[i] - _to[i]) > Close)
        close = false;
    }
    _start = now;
    _lastStep = now;
    if (!close)
    {
      _moving = true;
      return Moved() | resized;
    }
    // Nothing worth gliding: it is there.
    _moving = false;
    return Arrive() | Moved() | resized;
  }

  /// <summary>
  /// Moves on to play time <paramref name="now"/>. True when a number drawn has changed. Does nothing
  /// once they have arrived, or less than a 60th of a second after the last step.
  /// </summary>
  public bool Advance(double now)
  {
    if (!_moving || !Finite(now))
      return false;
    // Time going back a little restarts the move from here, rather than waiting for it to catch up.
    if (now < _start)
    {
      Array.Copy(_shown, _from, _shown.Length);
      _start = now;
    }
    double elapsed = now - _start;
    if (elapsed < Duration && now >= _lastStep && now - _lastStep < Step - 1e-9)
      return false;
    _lastStep = now;
    bool changed = false;
    if (elapsed >= Duration)
    {
      _moving = false;
      return Arrive();
    }
    float t = (float)(elapsed / Duration);
    float left = 1 - t;
    float eased = 1 - left * left * left;
    for (int i = 0; i < _shown.Length; i++)
    {
      float value = _from[i] + (_to[i] - _from[i]) * eased;
      if (value != _shown[i])
      {
        _shown[i] = value;
        changed = true;
      }
    }
    return changed;
  }

  /// <summary>Draws the history's numbers at once, with no glide: after a reset or a seek. True when that changes anything.</summary>
  public bool Snap()
  {
    bool resized = _shown.Length != _history.Count;
    if (resized)
      Resample(_history.Count);
    _moving = false;
    return Arrive() | Moved() | resized;
  }

  // Everything drawn is the history's now.
  private bool Arrive()
  {
    bool changed = false;
    for (int i = 0; i < _shown.Length; i++)
    {
      float value = _history[i];
      if (value != _shown[i])
      {
        _shown[i] = value;
        changed = true;
      }
    }
    return changed;
  }

  // Whether the top or the average moved since they were last told of.
  private bool Moved()
  {
    bool moved = _drawnMax != _history.Max || _drawnAverage != _history.Average;
    _drawnMax = _history.Max;
    _drawnAverage = _history.Average;
    return moved;
  }

  // A graph that changes length keeps its look: each place takes the nearest one of the old.
  private void Resample(int count)
  {
    float[] resampled = new float[count];
    int old = _shown.Length;
    if (count == 1)
      resampled[0] = old > 0 ? _shown[old - 1] : 0;
    else if (old > 0)
      for (int i = 0; i < count; i++)
        resampled[i] = _shown[(int)Math.Round((double)i / (count - 1) * (old - 1), MidpointRounding.AwayFromZero)];
    _shown = resampled;
    _from = new float[count];
    _to = new float[count];
  }

  private static void Copy(IKeyViewerGraphSamples from, float[] to)
  {
    for (int i = 0; i < to.Length; i++)
      to[i] = from[i];
  }

  private static bool Finite(double time) => !double.IsNaN(time) && !double.IsInfinity(time);
}
