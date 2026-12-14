using System;
using System.Collections.Generic;
using Element.Application.Attempts;
using UnityEngine;

namespace Element.Application.Rendering;

/// <summary>Capture the overlay canvas without counting an offline play as an attempt.</summary>
internal sealed class RenderSession : IRenderOverlay, IDisposable
{
  private const string SkipRuleOwner = "OfflineRender";
  private readonly Func<Canvas> _overlayCanvas;
  private readonly AttemptSkipRules _skipRules;
  private readonly List<Canvas> _canvases = new(1);

  public RenderSession(IRenderVideo video, Func<Canvas> overlayCanvas, AttemptSkipRules skipRules)
  {
    _overlayCanvas = overlayCanvas;
    _skipRules = skipRules;
    // The renderer plays the level itself; those plays are not attempts.
    _skipRules.Set(SkipRuleOwner, () => video.IsRendering);
  }

  public IEnumerable<Canvas> Canvases()
  {
    _canvases.Clear();
    Canvas overlay = _overlayCanvas?.Invoke();
    if (overlay != null)
      _canvases.Add(overlay);
    return _canvases;
  }

  public void Dispose() => _skipRules.Remove(SkipRuleOwner);
}
