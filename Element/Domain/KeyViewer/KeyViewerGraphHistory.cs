using System;
using Element.Configuration.KeyViewer;

namespace Element.Domain.KeyViewer;

/// <summary>
/// What a stat's graph remembers: the last few samples of its number, one
/// every 50 ms of play time, as ElementNote's graph takes them. The play time
/// decides every sample (never the frame rate), so the same play draws the
/// same graph. Between slow frames the missed samples hold the last number, a
/// jump past what the graph remembers empties it, and going back in time
/// starts it over. A ring: nothing is allocated after the graph is made or
/// its speed changes.
/// </summary>
internal sealed class KeyViewerGraphHistory : IKeyViewerGraphSamples
{
  /// <summary>Seconds between two samples.</summary>
  public const double TickSeconds = .05;

  /// <summary>How many milliseconds of speed one sample stands for.</summary>
  public const float MillisecondsPerSample = 100;

  private float[] _ring;
  private int _head;
  private long _last;
  private bool _started;
  private float _max = 1;
  private double _sum;
  private long _counted;

  public KeyViewerGraphHistory(float speed = KeyViewerGraph.DefaultSpeed) => _ring = new float[SamplesFor(speed)];

  /// <summary>How many samples a speed shows.</summary>
  public static int SamplesFor(float speed) =>
    Math.Max(1, (int)Math.Ceiling(KeyViewerGraph.NormalizeSpeed(speed) / MillisecondsPerSample));

  /// <summary>The samples it holds; the oldest is first.</summary>
  public int Count => _ring.Length;

  /// <summary>Counts up each time the samples, the biggest number or the average change.</summary>
  public int Version { get; private set; }

  /// <summary>Counts up each time everything is forgotten: a reset, or a seek back in time.</summary>
  public int Resets { get; private set; }

  /// <summary>The sample <paramref name="index"/> places from the oldest.</summary>
  public float this[int index] => _ring[(_head + index) % _ring.Length];

  /// <summary>The biggest number since the start; the graph's top. Never below 1.</summary>
  public float Max => _max;

  /// <summary>The average of the samples above zero, rounded to a whole number; 0 before any.</summary>
  public float Average => _counted > 0 ? (float)Math.Floor(_sum / _counted + .5) : 0;

  /// <summary>Shows a speed's number of samples, keeping the newest ones and filling the rest with zeros before them.</summary>
  public void Resize(float speed)
  {
    int count = SamplesFor(speed);
    if (count == _ring.Length)
      return;
    float[] ring = new float[count];
    int keep = Math.Min(count, _ring.Length);
    for (int i = 0; i < keep; i++)
      ring[count - keep + i] = this[_ring.Length - keep + i];
    _ring = ring;
    _head = 0;
    Version++;
  }

  /// <summary>Forgets everything, the biggest number and the average too.</summary>
  public void Reset()
  {
    Array.Clear(_ring, 0, _ring.Length);
    _head = 0;
    _started = false;
    _max = 1;
    _sum = 0;
    _counted = 0;
    Resets++;
    Version++;
  }

  /// <summary>
  /// Takes the number at play time <paramref name="now"/> (seconds). One
  /// sample belongs to each 50 ms of play time and is the first number to
  /// arrive in it. True when the samples changed.
  /// </summary>
  public bool Tick(double now, double value)
  {
    if (double.IsNaN(now) || double.IsInfinity(now))
      return false;
    long tick = (long)Math.Floor(now / TickSeconds + 1e-8);
    float number = Number(value);
    if (!_started)
    {
      _started = true;
      _last = tick;
      Push(number);
      return true;
    }
    long gap = tick - _last;
    // A little jitter backwards is still the same moment; further back is a seek.
    if (gap <= 0)
    {
      if (gap >= -1)
        return false;
      Reset();
      return Tick(now, value);
    }
    _last = tick;
    if (gap > _ring.Length)
    {
      // Past all it remembers: whatever came between is unknown.
      Array.Clear(_ring, 0, _ring.Length);
      _head = 0;
      Push(number);
      return true;
    }
    float held = _ring[(_head + _ring.Length - 1) % _ring.Length];
    for (long i = 1; i < gap; i++)
      Push(held);
    Push(number);
    return true;
  }

  private void Push(float number)
  {
    _ring[_head] = number;
    _head = (_head + 1) % _ring.Length;
    if (number > _max)
      _max = number;
    if (number > 0)
    {
      _sum += number;
      _counted++;
    }
    Version++;
  }

  // The whole numbers the graph draws; a broken one counts as none.
  private static float Number(double value) =>
    double.IsNaN(value) || double.IsInfinity(value) || value <= 0 ? 0 : (float)Math.Truncate(value);
}
