using System;
using Element.Configuration;

namespace Element.Application.Gameplay;

internal sealed class GameplaySession
{
  private readonly Func<ElementSettings> _settings;
  private readonly IPlayState _play;
  private readonly IGameplayOverlay _overlay;
  private readonly IRecordMode _recording;
  private readonly Action _applyLook;
  private readonly Action _applyLayouts;
  private bool _layoutsApplied;

  /// <param name="applyLook">Applies settings cheap enough for every sample of a color drag.</param>
  /// <param name="applyLayouts">Rebuilds the overlay's and the key viewers' layouts.</param>
  public GameplaySession(
    Func<ElementSettings> settings,
    IPlayState play,
    IGameplayOverlay overlay,
    IRecordMode recording,
    Action applyLook,
    Action applyLayouts
  )
  {
    _settings = settings;
    _play = play;
    _overlay = overlay;
    _recording = recording;
    _applyLook = applyLook;
    _applyLayouts = applyLayouts;
  }

  public bool IsRecording => _recording.IsActive;

  public void Show()
  {
    if (IsRecording)
    {
      Hide();
      _recording.ReapplyCurrentScene();
      return;
    }
    if (_play.IsCoop)
    {
      Hide();
      return;
    }

    _overlay.Show();
  }

  public void Hide()
  {
    _overlay.Hide();
  }

  public void ApplySettings()
  {
    ElementSettings settings = _settings();
    _applyLook();
    // Color drags only update the affected planet. Avoid rebuilding overlay
    // layouts, refreshing all counters or scanning the recording HUD per sample.
    if (_layoutsApplied && IsRecording == settings.RecordMode)
      return;
    _layoutsApplied = true;
    _applyLayouts();
    _recording.Apply(settings.RecordMode);
    if (IsRecording)
    {
      Hide();
      return;
    }

    if (_play.IsInGameWorld)
      Show();
  }

  /// <summary>The live settings got new layouts, as from a profile: the next apply builds them.</summary>
  public void LayoutsReplaced() => _layoutsApplied = false;
}
