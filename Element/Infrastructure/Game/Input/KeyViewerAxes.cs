using System;
using System.Collections.Generic;
using Element.Application.KeyViewer;
using UnityEngine;

namespace Element.Infrastructure.Game.Input;

/// <summary>
/// The knobs of the game's controllers (through its own input library, Rewired)
/// and the mouse wheel, as rotations. Nothing is read from the system behind the
/// game's back: no hooks, no polling in the background, no permissions. Everything
/// is read on the main thread the first time it is asked for in a frame, so a
/// frame's numbers agree wherever they are used and nothing is allocated after an
/// axis has been seen once.
/// </summary>
/// <remarks>
/// Controller axes: the id is the device's model (Rewired's hardware type and a
/// hash of its name) and the axis's own number, "rw:&lt;model&gt;:&lt;axis&gt;", so a knob
/// keeps its binding when it is plugged into another port; two of one model are
/// told apart by the order the game lists them in. A reading is where the axis sits
/// along its travel (0 to 1) to begin with, plus the turns it has made since: a step
/// of more than half the travel between two frames is the axis passing its end. The
/// wheel is "wheel": 24 notches make a turn, up is positive, and the turns stand
/// where the notches counted so far put them (only the frames it is asked for count).
/// Axes of a device that is unplugged read false, and start again from where they
/// sit when it returns.
/// </remarks>
internal sealed class KeyViewerAxes : IKeyViewerAxes
{
  public const string Wheel = "wheel";

  /// <summary>How many notches of the wheel make a turn.</summary>
  public const float NotchesPerTurn = 24;

  /// <summary>How much of its travel an axis must move from where it rested to count as moved in a capture.</summary>
  public const float CaptureTravel = .08f;

  /// <summary>Notches the wheel must turn in a capture.</summary>
  public const float CaptureNotches = 1;

  /// <summary>Seconds without a <see cref="TryCapture"/> after which the next one starts the capture over.</summary>
  public const double CaptureGap = .5;

  private readonly IAxisDevices _devices;
  private readonly Func<float> _wheelNotches;
  private readonly Func<int> _frame;
  private readonly Func<double> _clock;
  private readonly Dictionary<string, int> _index = new();
  private readonly Dictionary<string, Track> _tracks = new();
  private readonly Dictionary<string, string> _names = new();
  private readonly Dictionary<string, float> _resting = new();
  private int _version = -1;
  private int _devicesFrame = int.MinValue;
  private int _wheelFrame = int.MinValue;
  private bool _wheelWorks = true;
  private double _wheel;

  private bool _armed;
  private double _lastCapture;
  private int _captureFrame = int.MinValue;
  private double _restingWheel;
  private string _candidate;

  /// <summary>The game's controllers and the mouse wheel.</summary>
  public KeyViewerAxes()
    : this(new RewiredAxisDevices(), WheelNotches, GameFrame, GameClock) { }

  internal KeyViewerAxes(IAxisDevices devices, Func<float> wheelNotches, Func<int> frame, Func<double> clock)
  {
    _devices = devices;
    _wheelNotches = wheelNotches;
    _frame = frame;
    _clock = clock;
  }

  public bool TryRead(string axisId, out float turns)
  {
    turns = 0;
    if (string.IsNullOrEmpty(axisId))
      return false;
    int frame = _frame();
    if (axisId == Wheel)
    {
      if (!TakeWheel(frame))
        return false;
      turns = (float)(_wheel / NotchesPerTurn);
      return true;
    }
    Refresh(frame);
    if (!_index.TryGetValue(axisId, out int index))
      return false;
    if (!_tracks.TryGetValue(axisId, out Track track))
      _tracks[axisId] = track = new Track();
    if (track.Frame != frame)
    {
      track.Frame = frame;
      float position = _devices.Position(index);
      if (!track.Seen)
      {
        track.Seen = true;
        track.Turns = position;
      }
      else
      {
        float step = position - track.Position;
        // More than half the travel in one frame is the axis passing its end, not a leap.
        if (step > .5f)
          step -= 1;
        else if (step < -.5f)
          step += 1;
        track.Turns += step;
      }
      track.Position = position;
    }
    turns = (float)track.Turns;
    return true;
  }

  public bool TryCapture(out string axisId)
  {
    axisId = null;
    double now = _clock();
    bool continuing = _armed && now - _lastCapture <= CaptureGap;
    _lastCapture = now;
    int frame = _frame();
    // One look a frame: a second ask in the same frame has nothing new to say.
    if (frame == _captureFrame)
      return false;
    _captureFrame = frame;
    Refresh(frame);
    bool wheel = TakeWheel(frame);
    if (!continuing)
    {
      Arm(wheel);
      return false;
    }

    if (wheel && Math.Abs(_wheel - _restingWheel) >= CaptureNotches - 1e-6)
      return Captured(Wheel, out axisId);

    int best = -1;
    float moved = CaptureTravel;
    for (int i = 0; i < _devices.Count; i++)
    {
      string id = _devices.Id(i);
      float position = _devices.Position(i);
      // A device plugged in while waiting rests where it first shows up.
      if (!_resting.TryGetValue(id, out float resting))
      {
        _resting[id] = position;
        continue;
      }
      float away = Math.Abs(position - resting);
      if (away >= moved)
      {
        best = i;
        moved = away;
      }
    }
    if (best < 0)
    {
      _candidate = null;
      return false;
    }
    // Moved beyond the noise in two frames running, so one stray reading never binds.
    string moving = _devices.Id(best);
    if (_candidate != moving)
    {
      _candidate = moving;
      return false;
    }
    return Captured(moving, out axisId);
  }

  public string Label(string axisId)
  {
    if (string.IsNullOrEmpty(axisId))
      return string.Empty;
    if (axisId == Wheel)
      return "Mouse wheel";
    Refresh(_frame());
    if (_index.TryGetValue(axisId, out int index))
      return _names[axisId] = _devices.Label(index);
    return _names.TryGetValue(axisId, out string name) ? name + " (disconnected)" : "Unknown axis";
  }

  private bool Captured(string id, out string axisId)
  {
    axisId = id;
    // The next ask notes the resting places again, so a screen that keeps asking doesn't bind twice.
    _armed = false;
    _candidate = null;
    return true;
  }

  private void Arm(bool wheel)
  {
    _armed = true;
    _candidate = null;
    _restingWheel = wheel ? _wheel : 0;
    _resting.Clear();
    for (int i = 0; i < _devices.Count; i++)
      _resting[_devices.Id(i)] = _devices.Position(i);
  }

  private void Refresh(int frame)
  {
    if (_devicesFrame == frame)
      return;
    _devicesFrame = frame;
    _devices.Refresh();
    if (_devices.Version == _version)
      return;
    _version = _devices.Version;
    _index.Clear();
    for (int i = 0; i < _devices.Count; i++)
      _index[_devices.Id(i)] = i;
    // An axis that went away starts again from where it sits when it comes back.
    foreach (KeyValuePair<string, Track> track in _tracks)
      if (!_index.ContainsKey(track.Key))
        track.Value.Seen = false;
  }

  private bool TakeWheel(int frame)
  {
    if (!_wheelWorks)
      return false;
    if (_wheelFrame == frame)
      return true;
    _wheelFrame = frame;
    try
    {
      float notches = _wheelNotches();
      if (!float.IsNaN(notches) && !float.IsInfinity(notches))
        _wheel += notches;
    }
    catch (Exception)
    {
      // The game's input settings leave the old input class out: no wheel, and no trying again.
      _wheelWorks = false;
    }
    return _wheelWorks;
  }

  private static float WheelNotches() => UnityEngine.Input.mouseScrollDelta.y;

  private static int GameFrame() => Time.frameCount;

  private static double GameClock() => Time.realtimeSinceStartup;

  private sealed class Track
  {
    public int Frame = int.MinValue;
    public bool Seen;
    public float Position;
    public double Turns;
  }
}
