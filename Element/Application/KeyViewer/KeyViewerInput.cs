using System;
using System.Collections.Generic;
using Element.Application.Input;
using Element.Domain.KeyViewer;

namespace Element.Application.KeyViewer;

/// <summary>Shares the overlay's key timing across the viewers currently shown.</summary>
internal sealed class KeyViewerInput : IOverlayKeySubscriber, IDisposable
{
  private readonly OverlayKeyPump _pump;
  private readonly List<KeyViewerPlay> _plays = new();

  public KeyViewerInput(OverlayKeyPump pump)
  {
    _pump = pump;
    pump.Subscribe(this);
  }

  public void Add(KeyViewerPlay play)
  {
    if (!_plays.Contains(play))
      _plays.Add(play);
  }

  public void Remove(KeyViewerPlay play) => _plays.Remove(play);

  public void OnKey(in OverlayKeyEvent key)
  {
    foreach (KeyViewerPlay play in _plays)
      if (key.Down)
        play.Press(key.Binding, key.Time);
      else
        play.Release(key.Binding, key.Time);
  }

  public void Dispose()
  {
    _pump.Unsubscribe(this);
    _plays.Clear();
  }
}
