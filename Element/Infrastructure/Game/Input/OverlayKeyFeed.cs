using System;
using System.Collections.Generic;
using Element.Application.Input;
using SkyHook;
using UnityEngine;

namespace Element.Infrastructure.Game.Input;

/// <summary>Live keys or the recorded keys of a video, timed on the overlay clock.</summary>
internal sealed class OverlayKeyFeed : IOverlayKeyEvents
{
  private const int Room = 256;
  private static readonly KeyCode[] Keyboard = KeyboardKeys();
  private readonly object _gate = new();
  private (HookKey Key, bool Down, long Ticks)[] _live = new (HookKey, bool, long)[Room];
  private (HookKey Key, bool Down, long Ticks)[] _snapshot = new (HookKey, bool, long)[Room];
  private readonly (KeyCode Key, bool Down, long Ticks)[] _replay = new (KeyCode, bool, long)[Room];
  private readonly Func<bool> _rendering;
  private readonly Func<bool> _async;
  private readonly Func<long> _ticks;
  private readonly Func<KeyCode, bool> _down;
  private readonly Func<KeyCode, bool> _up;
  private readonly Func<bool> _keyboardActive;
  private readonly bool[] _polledDown;
  private int _count;
  private int _replayCount;
  private long _videoTicks;
  private bool _focused = true;
  private bool _reset;
  private bool _resetReplay;
  private bool _playingReplay;
  private bool _testing;
  private bool _blocked;
  private readonly ViewerKeyRecovery _recovery;

  public void SetReplayPlayback(bool active)
  {
    _playingReplay = active;
    BeginReplay();
  }

  private bool _wasRendering;
  private bool _wasPolling;

  public OverlayKeyFeed(Func<bool> rendering)
    : this(
      rendering,
      () => AsyncInputManager.isActive,
      () => DateTime.Now.Ticks,
      UnityEngine.Input.GetKeyDown,
      UnityEngine.Input.GetKeyUp,
      MacViewerKeyState.Supported ? ReadMacKey : null,
      () => UnityEngine.Input.anyKey || UnityEngine.Input.anyKeyDown
    ) { }

  private static bool? ReadMacKey(KeyCode key, ushort usage) =>
    MacViewerKeyState.TryRead(key, out bool held, usage) ? held : null;

  internal OverlayKeyFeed(
    Func<bool> rendering,
    Func<bool> asyncActive,
    Func<long> ticks,
    Func<KeyCode, bool> down,
    Func<KeyCode, bool> up,
    Func<KeyCode, ushort, bool?> physical = null,
    Func<bool> keyboardActive = null
  )
  {
    // Prepare the name tables before the player hits the first key.
    _ = KeyNames.UnityName(KeyCode.None);
    _rendering = rendering;
    _async = asyncActive;
    _ticks = ticks;
    _down = down;
    _up = up;
    _keyboardActive = keyboardActive;
    if (physical != null)
      _recovery = new ViewerKeyRecovery(physical);
    else
      _polledDown = new bool[(int)KeyCode.Mouse0];
  }

  // Discard hidden input before the first visible frame starts collecting keys.
  public void Resume()
  {
    lock (_gate)
    {
      _count = 0;
      _reset = true;
    }
  }

  // Change ownership with the hook queue locked. In particular a last key
  // pressed in the test cannot be drained into the overlay after the editor closes.
  public void SetTest(bool active)
  {
    lock (_gate)
    {
      _testing = active;
      _count = 0;
      _reset = true;
      if (active)
        _wasRendering = false;
    }
  }

  public void SetFocus(bool focused)
  {
    lock (_gate)
    {
      _focused = focused;
      if (!focused)
      {
        _count = 0;
        _reset = true;
      }
    }
  }

  public void OnHook(SkyHookEvent ev, bool passes)
  {
    if (ev.Type == SkyHook.EventType.KeyPressed || ev.Type == SkyHook.EventType.KeyReleased)
      OnHook(ev.Label, ev.Key, ev.Type == SkyHook.EventType.KeyPressed, ev.GetTimeInTicks(), passes);
  }

  internal void OnHook(KeyLabel label, ushort native, bool down, long ticks, bool passes = true)
  {
    lock (_gate)
    {
      if (!_focused || (!passes && !_testing))
        return;
      if (_count == Room)
      {
        _reset = true;
        _count = 0;
      }
      _live[_count++] = (new HookKey(label, native), down, ticks);
    }
  }

  public void BeginReplay()
  {
    _resetReplay = true;
    _videoTicks = 0;
    _replayCount = 0;
  }

  public void ReplayClock(long ticks) => _videoTicks = ticks;

  public void OnReplay(KeyCode key, bool down, long ticks)
  {
    if (key == KeyCode.None)
      return;
    if (_replayCount == Room)
    {
      _replayCount = 0;
      _resetReplay = true;
    }
    _replay[_replayCount++] = (key, down, ticks);
  }

  public void Drain(OverlayKeyPump pump, double now, bool missedFrames)
  {
    bool render = !_testing && (_playingReplay || _rendering());
    bool polling = !render && !_async();
    bool reset;
    int count;
    lock (_gate)
    {
      reset = missedFrames || render != _wasRendering || polling != _wasPolling || (render ? _resetReplay : _reset);
      count = missedFrames || render || polling || _wasRendering ? 0 : _count;
      (_snapshot, _live) = (_live, _snapshot);
      _count = 0;
      _reset = false;
    }
    _wasRendering = render;
    _wasPolling = polling;
    _resetReplay = false;
    int recorded = _replayCount;
    _replayCount = 0;
    if (render)
    {
      Sort(_replay, recorded);
      double start = now - _videoTicks / (double)TimeSpan.TicksPerSecond;
      if (reset)
        pump.ReleaseAll(recorded == 0 ? now : start + _replay[0].Ticks / (double)TimeSpan.TicksPerSecond);
      for (int i = 0; i < recorded; i++)
      {
        var key = _replay[i];
        Send(pump, key.Key, key.Down, start + key.Ticks / (double)TimeSpan.TicksPerSecond);
      }
      return;
    }

    bool blocked = !_focused || (!_testing && InputGate.BlocksAsyncKeyboard);
    reset |= blocked != _blocked;
    _blocked = blocked;
    if (reset)
    {
      _recovery?.Reset();
      if (_polledDown != null)
        Array.Clear(_polledDown, 0, _polledDown.Length);
    }
    if (blocked)
    {
      if (reset)
        pump.ReleaseAll(now);
      return;
    }

    long ticks = count > 0 ? _ticks() : 0;
    if (count > 0)
      Sort(_snapshot, count);
    if (reset)
      pump.ReleaseAll(count > 0 ? HookTime(now, ticks, _snapshot[0].Ticks) : now);
    _recovery?.FollowBindings(pump, Keyboard, now);
    int? lastBackslashPress = null;
    for (int i = 0; i < count; i++)
    {
      var (key, down, occurred) = _snapshot[i];
      var code = KeyNames.FromHook(key.Label, key.Native);
      if (_recovery != null)
      {
        bool pressedAgain =
          !down && code == KeyCode.Backslash && (lastBackslashPress ??= LastBackslashPress(count)) > i;
        if (!_recovery.AcceptEdge(code, down, now, key.Native, pressedAgain))
          continue;
      }
      Send(pump, code, down, HookTime(now, ticks, occurred));
    }
    // Skip hundreds of native calls only when there can be neither a press
    // nor an outstanding release. A tap within one frame can have both edges.
    // Always run physical-key reconciliation, even on a quiet Unity frame.
    if (polling && (pump.HasHeldKeys || _keyboardActive == null || _keyboardActive()))
      foreach (KeyCode code in Keyboard)
      {
        // An unheld key's release cannot reach the pump. Always ask for
        // both edges on a fresh press, including taps in a single frame.
        bool down = _down(code);
        if (!down && !(_recovery != null ? _recovery.MayRelease(code) : _polledDown[(int)code]))
          continue;
        bool up = _up(code);
        if (!down && !up)
          continue;
        if (_polledDown != null)
          _polledDown[(int)code] = !up;
        KeyCode key = _recovery?.PollKey(code, down, up) ?? code;
        if (down && _recovery?.AcceptEdge(key, true, now) != false)
          Send(pump, key, true, now);
        if (up && _recovery?.AcceptEdge(key, false, now) != false)
          Send(pump, key, false, now);
      }
    _recovery?.Reconcile(pump, now);
  }

  // A physical snapshot describes the end of the frame. Preserve earlier
  // releases when the player actually tapped the key more than once.
  private int LastBackslashPress(int count)
  {
    for (int i = count - 1; i >= 0; i--)
    {
      var (key, down, _) = _snapshot[i];
      if (down && KeyNames.FromHook(key.Label, key.Native) == KeyCode.Backslash)
        return i;
    }
    return -1;
  }

  private static double HookTime(double now, long ticks, long occurred) =>
    now - Math.Min(0.25, Math.Max(0, (ticks - occurred) / (double)TimeSpan.TicksPerSecond));

  private static void Send(OverlayKeyPump pump, KeyCode key, bool down, double time)
  {
    if (key != KeyCode.None)
      pump.Accept(new OverlayKeyEvent(KeyNames.UnityName(key), KeyNames.Binding(key), down, time));
  }

  // Keep simultaneous keys in the order the player hit them.
  private static void Sort<T>((T Key, bool Down, long Ticks)[] keys, int count)
  {
    for (int i = 1; i < count; i++)
    {
      var key = keys[i];
      int j = i;
      while (j > 0 && keys[j - 1].Ticks > key.Ticks)
      {
        keys[j] = keys[j - 1];
        j--;
      }
      keys[j] = key;
    }
  }

  private static KeyCode[] KeyboardKeys()
  {
    List<KeyCode> keys = new();
    foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
      if (key > KeyCode.None && key < KeyCode.Mouse0 && !keys.Contains(key))
        keys.Add(key);
    return keys.ToArray();
  }
}
