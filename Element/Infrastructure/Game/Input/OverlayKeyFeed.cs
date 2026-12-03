using System;
using System.Collections.Generic;
using Element.Application.Input;
using SkyHook;
using UnityEngine;

namespace Element.Infrastructure.Game.Input;

/// <summary>
/// The keys the overlay sees, as the game does: SkyHook's presses (after the
/// chatter blocker), or the game's Unity input while async input is off.
/// While a video renders, the replay's recorded keys instead. SkyHook's
/// thread only writes two numbers into a ring kept from the start; the main
/// thread names them.
/// </summary>
internal sealed class OverlayKeyFeed : IOverlayKeyEvents
{
  private const int Room = 256;

  private static readonly Dictionary<KeyLabel, string> Names = NameKeys();
  private static readonly KeyCode[] Keyboard = KeyboardKeys();

  private readonly object _gate = new();
  private readonly KeyLabel[] _labels = new KeyLabel[Room];
  private readonly bool[] _downs = new bool[Room];
  private readonly Queue<(string Key, bool Down)> _replay = new();
  private readonly Func<bool> _rendering;
  private int _head;
  private int _count;
  private int _polled = -1;

  /// <param name="rendering">Whether a video renders: then only the replay's keys count.</param>
  public OverlayKeyFeed(Func<bool> rendering) => _rendering = rendering;

  /// <summary>SkyHook's thread: no Unity calls, no allocation. A full ring drops the newest.</summary>
  public void OnHook(SkyHookEvent ev)
  {
    if (ev.Type != SkyHook.EventType.KeyPressed && ev.Type != SkyHook.EventType.KeyReleased)
      return;
    lock (_gate)
    {
      if (_count == Room)
        return;
      int at = (_head + _count) % Room;
      _labels[at] = ev.Label;
      _downs[at] = ev.Type == SkyHook.EventType.KeyPressed;
      _count++;
    }
  }

  /// <summary>A recorded key of the run a video renders.</summary>
  public void OnReplay(KeyCode key, bool down)
  {
    if (key != KeyCode.None)
      _replay.Enqueue((key.ToString(), down));
  }

  public bool TryTake(out string key, out bool down)
  {
    key = null;
    down = false;
    if (_rendering())
    {
      DropLive();
      if (_replay.Count == 0)
        return false;
      (key, down) = _replay.Dequeue();
      return true;
    }
    _replay.Clear();
    PollUnity();
    while (true)
    {
      KeyLabel label;
      lock (_gate)
      {
        if (_count == 0)
          return false;
        label = _labels[_head];
        down = _downs[_head];
        _head = (_head + 1) % Room;
        _count--;
      }
      if (Names.TryGetValue(label, out key))
        return true;
    }
  }

  private void DropLive()
  {
    lock (_gate)
    {
      _head = 0;
      _count = 0;
    }
  }

  // Async input off: the game reads Unity's input, and so does this, once a frame.
  private void PollUnity()
  {
    if (AsyncInputManager.isActive || _polled == Time.frameCount)
      return;
    _polled = Time.frameCount;
    foreach (KeyCode key in Keyboard)
    {
      bool down = UnityEngine.Input.GetKeyDown(key);
      if (!down && !UnityEngine.Input.GetKeyUp(key))
        continue;
      KeyLabel label = SkyHookKeyMapper.UnityKeyToSkyHookKey(key);
      if (label == KeyLabel.Unknown)
        continue;
      lock (_gate)
        if (_count < Room)
        {
          int at = (_head + _count) % Room;
          _labels[at] = label;
          _downs[at] = down;
          _count++;
        }
    }
  }

  // Each of SkyHook's keys by the first Unity key that is it, so one key always has one name.
  private static Dictionary<KeyLabel, string> NameKeys()
  {
    Dictionary<KeyLabel, string> names = new();
    foreach (KeyCode key in KeyboardKeys())
    {
      KeyLabel label;
      try
      {
        label = SkyHookKeyMapper.UnityKeyToSkyHookKey(key);
      }
      catch
      {
        continue;
      }
      if (label != KeyLabel.Unknown && !names.ContainsKey(label))
        names[label] = key.ToString();
    }
    return names;
  }

  // The keyboard's keys: everything before the mouse buttons.
  private static KeyCode[] KeyboardKeys()
  {
    List<KeyCode> keys = new();
    foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
      if (key > KeyCode.None && key < KeyCode.Mouse0 && !keys.Contains(key))
        keys.Add(key);
    return keys.ToArray();
  }
}
