using System;

namespace Element.Domain.Overlay.Values;

/// <summary>
/// The overlay's clock. It reads the time of day, to the microsecond, and
/// never jumps back at midnight: it counts on past 24:00. While a video
/// renders offline it moves one game frame of the video at a time, so the
/// video shows what a player would have seen; afterwards it follows the
/// wall again. It moves at most once a frame, however often it is asked.
/// </summary>
internal sealed class OverlayClock
{
  private double _wallBase;
  private double _lastReal;
  private int _frame = int.MinValue;
  private bool _started;
  private bool _rendering;

  public bool Started => _started;

  public int Frame => _frame;

  public bool IsCurrent(int frame) => _started && frame == _frame;

  /// <summary>The time now, in seconds of the day the game started on.</summary>
  public double Now { get; private set; }

  /// <summary>How long the frame just drawn took, in seconds; 0 on the first.</summary>
  public double FrameTime { get; private set; }

  /// <summary>
  /// Moves on to frame <paramref name="frame"/>, at <paramref name="realSeconds"/>
  /// of a steady stopwatch when the day is <paramref name="secondsOfDay"/> in.
  /// While <paramref name="renderFps"/> is above 0 a video renders at that
  /// many game frames a second. False when it is still the same frame.
  /// </summary>
  public bool Advance(int frame, double realSeconds, double secondsOfDay, int renderFps)
  {
    if (IsCurrent(frame))
      return false;
    _frame = frame;
    if (!_started)
    {
      _started = true;
      _wallBase = secondsOfDay - realSeconds;
      _lastReal = realSeconds;
      Now = secondsOfDay;
      FrameTime = 0;
      return true;
    }
    if (renderFps > 0)
    {
      _rendering = true;
      FrameTime = 1d / renderFps;
      Now += FrameTime;
      _lastReal = realSeconds;
      return true;
    }
    FrameTime = Math.Max(0, realSeconds - _lastReal);
    _lastReal = realSeconds;
    if (_rendering)
    {
      // The video took longer than it shows: back to the wall from here.
      _rendering = false;
      FrameTime = 0;
    }
    Now = _wallBase + realSeconds;
    return true;
  }
}
