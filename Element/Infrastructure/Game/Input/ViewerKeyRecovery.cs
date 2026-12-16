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
  private readonly Func<KeyCode, bool?> _read;
  private readonly HashSet<string> _bindings = new(StringComparer.OrdinalIgnoreCase);
  private readonly List<KeyCode> _watched = new();
  private readonly ViewerKeyState[] _state = new ViewerKeyState[(int)KeyCode.Mouse0];
  private int _version = -1;

  public ViewerKeyRecovery(Func<KeyCode, bool?> read) => _read = read;

  public void Reset() => Array.Clear(_state, 0, _state.Length);

  public void Edge(KeyCode key, bool down, double now)
  {
    if ((uint)key < _state.Length)
      _state[(int)key].Edge(down, now);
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
    foreach (var key in keyboard)
    {
      if (key != KeyNames.MacPhysicalKey(key))
        continue;
      if (_bindings.Remove(KeyNames.Binding(key)))
        _watched.Add(key);
    }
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
      return _read(key) == false && _read(right) == true ? right : key;
    if (_state[(int)right].Down && _read(right) == false && (!_state[(int)key].Down || _read(key) == true))
      return right;
    return key;
  }

  public void Reconcile(OverlayKeyPump pump, double now)
  {
    foreach (KeyCode key in _watched)
    {
      if (_read(key) is bool held && _state[(int)key].Changed(held, now))
        pump.Accept(new OverlayKeyEvent(KeyNames.UnityName(key), KeyNames.Binding(key), held, now));
    }
  }
}
