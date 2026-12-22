using System.Text;
using Element.Application.Overlay;
using Element.Domain.Overlay.Values;
using Element.Domain.Status;
using Element.Presentation.Localization;

namespace Element.Presentation.Overlay.Values;

// Progress, accuracy, time and FPS, with the labels in the language shown.
internal sealed class StatusValues : IOverlayView<StatusSnapshot>
{
  private static readonly OverlayValueId[] Live =
  {
    OverlayValueId.ProgressStart,
    OverlayValueId.ProgressCurrent,
    OverlayValueId.Accuracy,
    OverlayValueId.CurrentTime,
    OverlayValueId.TotalTime,
    OverlayValueId.MapTime,
    OverlayValueId.MapTotalTime,
    OverlayValueId.Fps,
  };
  private readonly OverlayValues _values;

  private readonly StringBuilder _builder = new(32);
  private bool _labelled;
  private bool _timeLabelled;
  private bool _hasLastTime;
  private bool _lastWasMapTime;
  private int _lastCurrentSeconds = -1;
  private int _lastTotalSeconds = -1;
  private int _lastMapSeconds = -1;
  private int _lastMapTotalSeconds = -1;

  public StatusValues(OverlayValues values)
  {
    _values = values;
    // A play paused or over changes no number, so the labels follow the language on their own.
    Locale.Changed += Relabel;
  }

  public void Show() { }

  public void Hide()
  {
    foreach (OverlayValueId id in Live)
      _values.Clear(id);
    _hasLastTime = false;
    _lastMapSeconds = _lastMapTotalSeconds = -1;
  }

  public void Render(StatusSnapshot snapshot)
  {
    if (!_labelled)
    {
      _labelled = true;
      Relabel();
    }
    if (snapshot.HasMetrics)
      RenderMetrics(snapshot);
    if (snapshot.HasTime)
      RenderTime(snapshot);
    if (snapshot.HasMapTime)
      RenderMapTime(snapshot);
    if (snapshot.HasFps && snapshot.Fps == StatusSnapshot.UnknownFps)
      _values.Set(OverlayValueId.Fps, "-");
    else if (snapshot.HasFps)
      _values.Set(OverlayValueId.Fps, _builder.Clear().AppendInt(snapshot.Fps), snapshot.Fps);
    else
      _values.Clear(OverlayValueId.Fps);
  }

  public void Dispose() => Locale.Changed -= Relabel;

  // The labels stay after a play, so they are written again wherever they were.
  private void Relabel()
  {
    if (!_labelled)
      return;
    OverlayLabels labels = OverlayLocalization.Current;
    _values.Set(OverlayValueId.ProgressLabel, labels.Progress);
    _values.Set(OverlayValueId.AccuracyLabel, labels.XAccuracy);
    if (_timeLabelled)
      _values.Set(OverlayValueId.TimeLabel, _lastWasMapTime ? labels.MapTime : labels.MusicTime);
  }

  // Progress and X-Accuracy go in whole, as the game has them (its float percentages); they are
  // written and cut the game's way, and change only when they do at the finest a place reads them.
  private void RenderMetrics(StatusSnapshot snapshot)
  {
    _values.SetNumber(OverlayValueId.ProgressStart, snapshot.StartProgress * 100f);
    _values.SetNumber(OverlayValueId.ProgressCurrent, snapshot.Progress * 100f);
    _values.SetNumber(OverlayValueId.Accuracy, snapshot.XAccuracy * 100f);
  }

  private void RenderTime(StatusSnapshot snapshot)
  {
    if (
      _hasLastTime
      && _lastWasMapTime == snapshot.IsMapTime
      && _lastCurrentSeconds == snapshot.CurrentSeconds
      && _lastTotalSeconds == snapshot.TotalSeconds
    )
      return;

    OverlayLabels labels = OverlayLocalization.Current;
    _values.Set(OverlayValueId.TimeLabel, snapshot.IsMapTime ? labels.MapTime : labels.MusicTime);
    _values.Set(
      OverlayValueId.CurrentTime,
      AppendTime(_builder.Clear(), snapshot.CurrentSeconds, snapshot.TotalSeconds),
      snapshot.CurrentSeconds
    );
    _values.Set(
      OverlayValueId.TotalTime,
      AppendTime(_builder.Clear(), snapshot.TotalSeconds, snapshot.TotalSeconds),
      snapshot.TotalSeconds
    );

    _hasLastTime = true;
    _timeLabelled = true;
    _lastWasMapTime = snapshot.IsMapTime;
    _lastCurrentSeconds = snapshot.CurrentSeconds;
    _lastTotalSeconds = snapshot.TotalSeconds;
  }

  private void RenderMapTime(StatusSnapshot snapshot)
  {
    if (_lastMapSeconds == snapshot.MapCurrentSeconds && _lastMapTotalSeconds == snapshot.MapTotalSeconds)
      return;

    _values.Set(
      OverlayValueId.MapTime,
      AppendTime(_builder.Clear(), snapshot.MapCurrentSeconds, snapshot.MapTotalSeconds),
      snapshot.MapCurrentSeconds
    );
    _values.Set(
      OverlayValueId.MapTotalTime,
      AppendTime(_builder.Clear(), snapshot.MapTotalSeconds, snapshot.MapTotalSeconds),
      snapshot.MapTotalSeconds
    );
    _lastMapSeconds = snapshot.MapCurrentSeconds;
    _lastMapTotalSeconds = snapshot.MapTotalSeconds;
  }

  private static StringBuilder AppendTime(StringBuilder builder, int seconds, int totalSeconds) =>
    builder.AppendClock(seconds, totalSeconds);
}
