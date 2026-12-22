using System;
using System.Diagnostics;
using Element.Application.Rendering;
using Element.Domain.Overlay.Values;

namespace Element.Presentation.Overlay.Values;

/// <summary>
/// Puts the clock and the frame time into the values once a frame. Texts and
/// shapes that read them are drawn again every frame; the rest never notice.
/// </summary>
internal sealed class ClockValues
{
  private readonly OverlayValues _values;
  private readonly OverlayClock _clock = new();

  public ClockValues(OverlayValues values) => _values = values;

  /// <summary>A video rendering offline, whose frames the clock follows while it renders; null for none.</summary>
  public IRenderVideo Video { get; set; }

  public double Now => _clock.Now;
  public int Frame => _clock.Frame;

  public void Tick(int frame)
  {
    if (_clock.IsCurrent(frame))
      return;
    int fps = Video is { IsRendering: true } ? Math.Max(1, Video.FramesPerSecond) : 0;
    double real = (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;
    // The wall clock only seeds the timeline. Stopwatch drives all later frames.
    _clock.Advance(frame, real, _clock.Started ? 0 : DateTime.Now.TimeOfDay.TotalSeconds, fps);
    _values.SetClock(_clock.Now);
  }
}
