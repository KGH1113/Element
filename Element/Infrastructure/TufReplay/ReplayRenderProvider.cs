using System;
using System.Collections.Generic;
using Element.Application.Rendering;
using Element.Infrastructure.Game.Input;
using UnityEngine;

namespace Element.Infrastructure.TufReplay;

/// <summary>TUFReplay captures the overlay canvas and feeds the viewer its recorded keys.</summary>
internal sealed class ReplayRenderProvider
{
  public const string Id = "Element.Render";

  private readonly IRenderOverlay _overlay;
  private readonly OverlayKeyFeed _overlayKeys;
  private bool _rendering;

  /// <param name="overlayKeys">Where the recorded keys also go for the overlay's "눌린 키"; null for nowhere.</param>
  public ReplayRenderProvider(IRenderOverlay overlay, OverlayKeyFeed overlayKeys = null)
  {
    _overlay = overlay;
    _overlayKeys = overlayKeys;
  }

  public void OnReplayBegin(bool render)
  {
    _rendering = render;
    _overlayKeys?.BeginReplay();
  }

  public void OnReplayEnd()
  {
    _rendering = false;
  }

  public void OnReplayClock(long ticks)
  {
    if (_rendering)
    {
      _overlayKeys?.ReplayClock(ticks);
    }
  }

  public void OnReplayKey(KeyCode key, int? nativeKey, bool down, long ticks)
  {
    if (_rendering && key != KeyCode.None)
    {
      _overlayKeys?.OnReplay(key, down, ticks);
    }
  }

  // TUFReplay asks for these only while it renders.
  public IEnumerable<Canvas> GetReplayCanvases() => _overlay.Canvases();
}
