using System;
using System.Collections.Generic;
using Element.Application.Input;
using UnityEngine;

namespace Element.Infrastructure.Game.Input;

/// <summary>
/// Keep the hook's ordered, sub-frame edges. To recover missing transitions
/// on macOS, sample only the keys bound by a viewer currently on screen.
/// </summary>
internal sealed class ViewerKeyRecovery
{
  private readonly Func<KeyCode, ushort, bool?> _read;
  private readonly HashSet<string> _bindings = new(StringComparer.OrdinalIgnoreCase);
  private readonly List<KeyCode> _watched = new();
  private readonly bool[] _sampled = new bool[(int)KeyCode.Mouse0];
  private readonly ViewerKeyState[] _state = new ViewerKeyState[(int)KeyCode.Mouse0];
  private int _version = -1;

  public ViewerKeyRecovery(Func<KeyCode, ushort, bool?> read) => _read = read;

  public void Reset() => Array.Clear(_state, 0, _state.Length);

  private bool? Read(KeyCode key) => _read(key, _state[(int)key].Usage);

  public bool AcceptEdge(KeyCode key, bool down, double now, ushort usage = 0, bool pressedAgain = false)
  {
    if ((uint)key >= _state.Length)
      return true;
    ref var state = ref _state[(int)key];
    // Multiple SkyHook usages share this binding. Keep the press that started
    // the note if the keyboard still sees it. An up from that same usage
    // followed by a new press is a real transition within the frame.
    if (
      key == KeyCode.Backslash
      && !down
      && state.Down
      && (!pressedAgain || (state.Usage != 0 && usage != state.Usage))
      && _watched.Contains(key)
      && Read(key) == true
    )
    {
      state.KeepHeld(now);
      return false;
    }
    state.Edge(down, now, usage);
    return true;
  }

  public void FollowBindings(OverlayKeyPump pump, KeyCode[] keyboard, double now)
  {
    if (_version == pump.BindingVersion)
      return;
    _version = pump.BindingVersion;
    _bindings.Clear();
    pump.CollectBindings(_bindings);
    foreach (var key in _watched)
    {
      if (_bindings.Contains(KeyNames.Binding(key)))
        continue;
      ref var state = ref _state[(int)key];
      // A recovered down may never receive a hook up. Once we stop sampling
      // this key, retire the synthetic press for the other overlay listeners.
      if (state.Recovered)
        pump.Accept(new OverlayKeyEvent(KeyNames.UnityName(key), KeyNames.Binding(key), false, now));
      if (!state.Down || state.Recovered)
        state = default;
    }
    _watched.Clear();
    Array.Clear(_sampled, 0, _sampled.Length);
    foreach (var key in keyboard)
    {
      if (key != KeyNames.MacPhysicalKey(key))
        continue;
      if (_bindings.Remove(KeyNames.Binding(key)))
      {
        _watched.Add(key);
        _sampled[(int)key] = true;
      }
    }
  }

  // A sampled release can suppress a lagging physical press even before
  // we have seen a down. A folded left modifier can release its right twin.
  public bool MayRelease(KeyCode code)
  {
    var key = KeyNames.MacPhysicalKey(code);
    return _sampled[(int)key]
      || _state[(int)key].Down
      || key is KeyCode.LeftShift or KeyCode.LeftControl or KeyCode.LeftAlt or KeyCode.LeftMeta;
  }

  // Unity can report the left modifier when only its right twin moved.
  // Keep ordered hook events and same-frame taps as they arrived. A snapshot
  // cannot tell which side made a press that has already ended.
  public KeyCode PollKey(KeyCode code, bool down, bool up)
  {
    var key = KeyNames.MacPhysicalKey(code);
    if (down == up)
      return key;
    var right = key switch
    {
      KeyCode.LeftShift => KeyCode.RightShift,
      KeyCode.LeftControl => KeyCode.RightControl,
      KeyCode.LeftAlt => KeyCode.RightAlt,
      KeyCode.LeftMeta => KeyCode.RightMeta,
      _ => KeyCode.None,
    };
    if (right == KeyCode.None || (!_watched.Contains(key) && !_watched.Contains(right)))
      return key;
    if (down)
      return Read(key) == false && Read(right) == true ? right : key;
    if (_state[(int)right].Down && Read(right) == false && (!_state[(int)key].Down || Read(key) == true))
      return right;
    return key;
  }

  public void Reconcile(OverlayKeyPump pump, double now)
  {
    foreach (KeyCode key in _watched)
    {
      if (Read(key) is bool held && _state[(int)key].Changed(held, now))
        pump.Accept(new OverlayKeyEvent(KeyNames.UnityName(key), KeyNames.Binding(key), held, now));
    }
  }
}
