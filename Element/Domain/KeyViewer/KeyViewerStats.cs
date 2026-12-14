using System;
using Element.Configuration.KeyViewer;

namespace Element.Domain.KeyViewer;

/// <summary>Each press contributes to the next second of 50 ms samples, even between slow frames.</summary>
internal sealed class KeyViewerStats
{
  private const int Samples = 20;
  private readonly int[] _window = new int[Samples + 1];
  private long _last;
  private bool _started;
  private long _sum;
  private long _nonzero;
  private int _kps;
  private int _peak;
  private double _average;

  public double Value(KeyViewerStatKind kind) =>
    kind switch
    {
      KeyViewerStatKind.Kps => _kps,
      KeyViewerStatKind.KpsAverage => _average,
      KeyViewerStatKind.KpsMax => _peak,
      _ => 0,
    };

  public void Press(double time)
  {
    long first = (long)Math.Ceiling(time * Samples - 1e-8);
    long last = (long)Math.Floor(time * Samples + 1e-8) + Samples;
    // Sample the boundary after all the presses at that instant have arrived.
    AdvanceTo(first - 1);
    for (long sample = Math.Max(_last + 1, first); sample <= last; sample++)
      _window[Index(sample)]++;
  }

  public void Advance(double now) => AdvanceTo((long)Math.Floor(now * Samples + 1e-8));

  private static int Index(long sample) => (int)((sample % (Samples + 1) + Samples + 1) % (Samples + 1));

  private void AdvanceTo(long sample)
  {
    if (!_started)
    {
      _last = sample;
      _started = true;
      return;
    }
    if (sample <= _last)
      return;
    // After a second without input all remaining samples are zero.
    long end = Math.Min(sample, _last + _window.Length);
    for (long i = _last + 1; i <= end; i++)
    {
      int index = Index(i);
      _kps = _window[index];
      _window[index] = 0;
      if (_kps == 0)
        continue;
      _peak = Math.Max(_peak, _kps);
      _sum += _kps;
      _nonzero++;
      _average = Math.Round((double)_sum / _nonzero, MidpointRounding.AwayFromZero);
    }
    if (sample > end)
      _kps = 0;
    _last = sample;
  }
}
