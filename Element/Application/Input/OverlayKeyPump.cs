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

  // A new placement inherits the held state without replaying presses.
  // Never seed a regular placement from the editor's private test.
  internal IReadOnlyList<OverlayKeyEvent> Held => _tester == null ? _held : System.Array.Empty<OverlayKeyEvent>();

  // A release still needs polling even when the held keys belong to a private test.
  internal bool HasHeldKeys => _held.Count != 0;

  /// <summary>
  /// Counts up whenever the keys that <see cref="CollectBindings"/> would give may have changed: a subscriber that
  /// names its keys comes or goes, a test starts or ends, or a viewer says its keys changed.
  /// </summary>
  internal int BindingVersion { get; private set; }

  /// <summary>A subscriber's keys changed: whoever follows <see cref="BindingVersion"/> asks again.</summary>
  internal void BindingsChanged() => BindingVersion++;

  public void Subscribe(IOverlayKeySubscriber subscriber)
  {
    if (_subscribers.Contains(subscriber))
      return;
    _subscribers.Add(subscriber);
    if (subscriber is IOverlayKeyBindings)
      BindingVersion++;
  }

  public void Unsubscribe(IOverlayKeySubscriber subscriber)
  {
    if (_subscribers.Remove(subscriber) && subscriber is IOverlayKeyBindings)
      BindingVersion++;
  }

  /// <summary>
  /// Adds the keys the overlay listens for now to <paramref name="target"/>, without clearing it: while a test runs
  /// only the viewer being tested, otherwise every subscriber that names its keys.
  /// </summary>
  internal void CollectBindings(ISet<string> target)
  {
    if (_tester != null)
    {
      (_tester as IOverlayKeyBindings)?.CollectBindings(target);
      return;
    }
    for (int i = 0; i < _subscribers.Count; i++)
      (_subscribers[i] as IOverlayKeyBindings)?.CollectBindings(target);
  }

  // The full-screen test owns input until it closes. Even a sub-frame tap
  // belongs to one side of the switch, never to both the viewer and the game.
  public void SetTest(IOverlayKeySubscriber viewer, bool active, double now)
  {
    if (viewer == null || (active ? _tester == viewer : _tester != viewer))
      return;
    ReleaseAll(now);
    _tester = active ? viewer : null;
    BindingVersion++;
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
