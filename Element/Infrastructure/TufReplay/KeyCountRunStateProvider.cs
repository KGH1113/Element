using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Element.Application.KeyViewer;
using Element.Infrastructure.Game.Input;
using UnityEngine;

namespace Element.Infrastructure.TufReplay;

/// <summary>
/// TUFReplay calls these public methods by name on the Unity main thread.
/// </summary>
internal sealed class KeyCountRunStateProvider
{
  public const string Id = "Element.KeyCounts";

  private readonly KeyViewerCounts _viewers;
  private readonly OverlayKeyFeed _keys;
  private bool _replaying;
  private bool _rendering;

  public KeyCountRunStateProvider(KeyViewerCounts viewers = null, OverlayKeyFeed keys = null)
  {
    _viewers = viewers;
    _keys = keys;
  }

  /// <summary>
  /// A run starts with Element's current totals, before the first recorded key.
  /// </summary>
  public Task<KeyCountRunState> CaptureRunState()
  {
    var viewers = _viewers?.Capture();
    return Task.FromResult(viewers == null ? null : new KeyCountRunState { Viewers = viewers });
  }

  public void OnReplayBegin(bool render)
  {
    _replaying = true;
    _rendering = render;
    _keys?.SetReplayPlayback(!render);
    _viewers?.BeginReplay(null);
  }

  public void OnReplayState(KeyCountRunState state, long ticks)
  {
    if (!_replaying)
      return;
    _keys?.BeginReplay();
    _keys?.ReplayClock(ticks);
    _viewers?.BeginReplay(state?.Viewers);
  }

  // The render provider feeds video frames. Here playback follows the replay clock in game.
  public void OnReplayClock(long ticks)
  {
    if (_replaying && !_rendering)
      _keys?.ReplayClock(ticks);
  }

  public void OnReplayKey(KeyCode key, int? nativeKey, bool down, long ticks)
  {
    if (_replaying && !_rendering)
      _keys?.OnReplay(key, down, ticks);
  }

  public void OnReplayEnd()
  {
    _replaying = false;
    _keys?.SetReplayPlayback(false);
    _viewers?.EndReplay();
  }
}
