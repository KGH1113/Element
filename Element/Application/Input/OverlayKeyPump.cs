using System.Collections.Generic;

namespace Element.Application.Input;

/// <summary>Shares each press and release with every overlay on the main thread.</summary>
internal sealed class OverlayKeyPump
{
  private readonly List<IOverlayKeySubscriber> _subscribers = new();
  private readonly List<OverlayKeyEvent> _held = new(512);
  private IOverlayKeySubscriber _tester;
  private int _frame;
  private bool _started;
  private bool _resumed;

  public IOverlayKeyEvents Source { get; set; }

  public void Subscribe(IOverlayKeySubscriber subscriber)
  {
    if (!_subscribers.Contains(subscriber))
      _subscribers.Add(subscriber);
  }

  public void Unsubscribe(IOverlayKeySubscriber subscriber) => _subscribers.Remove(subscriber);

  // The full-screen test owns input until it closes. Even a sub-frame tap
  // belongs to one side of the switch, never to both the viewer and the game.
  public void SetTest(IOverlayKeySubscriber viewer, bool active, double now)
  {
    if (viewer == null || (active ? _tester == viewer : _tester != viewer))
      return;
    ReleaseAll(now);
    _tester = active ? viewer : null;
    Source?.SetTest(active);
    _resumed = true;
  }

  public void Resume()
  {
    Source?.Resume();
    _resumed = true;
  }

  public void Tick(int frame, double now)
  {
    if (Source == null || (_started && _frame == frame))
      return;
    bool missedFrames = !_resumed && _started && frame != _frame + 1;
    _resumed = false;
    _frame = frame;
    _started = true;
    Source.Drain(this, now, missedFrames);
  }

  internal void ReleaseAll(double time)
  {
    for (int i = 0; i < _held.Count; i++)
    {
      OverlayKeyEvent press = _held[i];
      Publish(new OverlayKeyEvent(press.Key, press.Binding, false, time));
    }
    _held.Clear();
  }

  internal void Accept(in OverlayKeyEvent key)
  {
    for (int i = 0; i < _held.Count; i++)
    {
      if (_held[i].Key != key.Key)
        continue;
      if (!key.Down)
      {
        _held.RemoveAt(i);
        Publish(key);
      }
      return;
    }
    if (key.Down)
    {
      _held.Add(key);
      Publish(key);
    }
  }

  private void Publish(in OverlayKeyEvent key)
  {
    if (_tester != null)
    {
      _tester.OnKey(key);
      return;
    }
    for (int i = 0; i < _subscribers.Count; i++)
      _subscribers[i].OnKey(key);
  }
}
