using System;
using System.Diagnostics;
using System.Text;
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
  private readonly StringBuilder _shown = new(16);

  public ClockValues(OverlayValues values) => _values = values;

  /// <summary>A video rendering offline, whose frames the clock follows while it renders; null for none.</summary>
  public IRenderVideo Video { get; set; }

  public double Now => _clock.Now;

  public void Tick(int frame)
  {
    int fps = Video is { IsRendering: true } ? Math.Max(1, Video.FramesPerSecond) : 0;
    double real = (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;
    if (!_clock.Advance(frame, real, DateTime.Now.TimeOfDay.TotalSeconds, fps))
      return;
    _values.Set(OverlayValueId.Clock, _shown.Clear().AppendClock(_clock.Now), _clock.Now);
    _values.SetNumber(OverlayValueId.FrameTime, _clock.FrameTime);
  }
}
