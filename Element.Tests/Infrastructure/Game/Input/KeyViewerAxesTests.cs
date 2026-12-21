using System;
using System.Collections.Generic;
using Element.Infrastructure.Game.Input;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.Game.Input;

/// <summary>
/// The knobs a key viewer follows: controller axes and the mouse wheel as turns,
/// and how a binding screen catches the one that was moved.
/// </summary>
internal static class KeyViewerAxesTests
{
  [Suite("a controller axis reads as its place along the travel, then goes on past the end for every turn")]
  public static void Turns()
  {
    Rig rig = new();
    rig.Devices.Add("rw:knob:0", "Knob · X", .25f);
    Check(!rig.Axes.TryRead(null, out _) && !rig.Axes.TryRead("", out _), "no id is no axis");
    Check(!rig.Axes.TryRead("rw:knob:9", out float none) && none == 0, "an unknown axis is not there");

    Check(rig.Axes.TryRead("rw:knob:0", out float turns), "a plugged-in axis");
    Equal(.25f, turns, 1e-5f, "it begins where it sits");
    rig.Devices.Set(0, .4f);
    rig.Axes.TryRead("rw:knob:0", out turns);
    Equal(.25f, turns, 1e-5f, "a frame's reading is the same wherever it is asked");

    rig.Next();
    rig.Devices.Set(0, .6f);
    rig.Axes.TryRead("rw:knob:0", out turns);
    Equal(.6f, turns, 1e-5f, "it follows the axis");
    rig.Next();
    rig.Devices.Set(0, .9f);
    rig.Axes.TryRead("rw:knob:0", out turns);
    Equal(.9f, turns, 1e-5f, "on to the end");

    // Over the end of the travel: on to 1.05 rather than back to .05.
    rig.Next();
    rig.Devices.Set(0, .05f);
    rig.Axes.TryRead("rw:knob:0", out turns);
    Equal(1.05f, turns, 1e-5f, "past the end is more turns");
    rig.Next();
    rig.Devices.Set(0, .8f);
    rig.Axes.TryRead("rw:knob:0", out turns);
    Equal(.8f, turns, 1e-5f, "and back across it");
    rig.Next();
    rig.Devices.Set(0, .1f);
    rig.Axes.TryRead("rw:knob:0", out turns);
    Equal(1.1f, turns, 1e-5f, "forward across it again");

    // Five full turns in steps of a fifth.
    Rig spin = new();
    spin.Devices.Add("rw:knob:0", "Knob · X", 0);
    spin.Axes.TryRead("rw:knob:0", out turns);
    float position = 0;
    for (int i = 0; i < 25; i++)
    {
      spin.Next();
      position = (position + .2f) % 1;
      spin.Devices.Set(0, position);
      spin.Axes.TryRead("rw:knob:0", out turns);
    }
    Equal(5f, turns, 1e-3f, "twenty-five fifths");

    // Turning back the way it came.
    for (int i = 0; i < 10; i++)
    {
      spin.Next();
      position = (position + .8f) % 1;
      spin.Devices.Set(0, position);
      spin.Axes.TryRead("rw:knob:0", out turns);
    }
    Equal(3f, turns, 1e-3f, "ten fifths back");
  }

  [Suite("an axis that is unplugged reads false, and starts again from where it sits when it returns")]
  public static void Unplugging()
  {
    Rig rig = new();
    rig.Devices.Add("rw:knob:0", "Knob · X", .2f);
    rig.Axes.TryRead("rw:knob:0", out float turns);
    rig.Next();
    rig.Devices.Set(0, .9f);
    rig.Axes.TryRead("rw:knob:0", out turns);
    Equal(-.1f, turns, 1e-5f, "turned back past the beginning");

    rig.Next();
    rig.Devices.Clear();
    Check(!rig.Axes.TryRead("rw:knob:0", out turns) && turns == 0, "an unplugged axis is not there");

    rig.Next();
    rig.Devices.Add("rw:knob:0", "Knob · X", .6f);
    Check(rig.Axes.TryRead("rw:knob:0", out turns), "plugged in again");
    Equal(.6f, turns, 1e-5f, "it starts over from where it sits");

    // Another axis coming and going leaves it alone.
    rig.Next();
    rig.Devices.Add("rw:other:0", "Other · X", .3f);
    rig.Devices.Set(0, .7f);
    rig.Axes.TryRead("rw:knob:0", out turns);
    Equal(.7f, turns, 1e-5f, "carried on");
    Check(rig.Axes.TryRead("rw:other:0", out turns) && Near(turns, .3f, 1e-5f), "the new one reads too");
  }

  [Suite("the mouse wheel counts notches, 24 to a turn, once a frame")]
  public static void Wheel()
  {
    Rig rig = new() { Wheel = 1 };
    Check(rig.Axes.TryRead("wheel", out float turns), "the wheel is always there");
    Equal(1f / 24, turns, 1e-6f, "a notch up");
    rig.Wheel = 99;
    rig.Axes.TryRead("wheel", out turns);
    Equal(1f / 24, turns, 1e-6f, "asked again in the frame, it counts nothing more");

    rig.Next();
    rig.Wheel = 2;
    rig.Axes.TryRead("wheel", out turns);
    Equal(3f / 24, turns, 1e-6f, "the next frame's notches add on");
    rig.Next();
    rig.Wheel = -.5f;
    rig.Axes.TryRead("wheel", out turns);
    Equal(2.5f / 24, turns, 1e-6f, "a smooth wheel counts part notches, and down takes away");
    rig.Next();
    rig.Wheel = float.NaN;
    rig.Axes.TryRead("wheel", out turns);
    rig.Next();
    rig.Wheel = float.PositiveInfinity;
    rig.Axes.TryRead("wheel", out turns);
    Equal(2.5f / 24, turns, 1e-6f, "nothing broken counts");

    // A frame nobody asked in is not counted.
    rig.Next();
    rig.Next();
    rig.Wheel = 24;
    rig.Axes.TryRead("wheel", out turns);
    Equal(26.5f / 24, turns, 1e-5f, "24 more is a turn more");

    Rig without = new() { WheelThrows = true };
    Check(!without.Axes.TryRead("wheel", out turns) && turns == 0, "no wheel where the game leaves the old input out");
    int asked = without.WheelCalls;
    without.Next();
    Check(!without.Axes.TryRead("wheel", out _) && without.WheelCalls == asked, "and it does not try again");
  }

  [Suite("a binding screen catches the axis that moved, not the ones at rest or jittering")]
  public static void Capture()
  {
    Rig rig = new();
    rig.Devices.Add("rw:a:0", "A · X", .9f);
    rig.Devices.Add("rw:b:0", "B · X", .5f);
    Check(!rig.Axes.TryCapture(out string id) && id == null, "the first look only notes where things rest");

    rig.Next();
    rig.Devices.Set(0, .91f);
    rig.Devices.Set(1, .47f);
    Check(!rig.Axes.TryCapture(out id), "jitter, and an axis resting anywhere, are not a move");
    rig.Next();
    rig.Devices.Set(0, .88f);
    Check(!rig.Axes.TryCapture(out id), "still not");

    // One stray reading is not a move; two in a row are.
    rig.Next();
    rig.Devices.Set(1, .8f);
    Check(!rig.Axes.TryCapture(out id), "it moved");
    rig.Next();
    rig.Devices.Set(1, .5f);
    Check(!rig.Axes.TryCapture(out id), "and came right back: one stray reading");
    rig.Next();
    rig.Devices.Set(1, .8f);
    Check(!rig.Axes.TryCapture(out id), "moves again");
    rig.Next();
    rig.Devices.Set(1, .81f);
    Check(rig.Axes.TryCapture(out id) && id == "rw:b:0", "and keeps going: that is the one");

    // After an answer the next look rests where things are now, so asking on does not bind again.
    rig.Next();
    Check(!rig.Axes.TryCapture(out id) && id == null, "noted again");
    rig.Next();
    Check(!rig.Axes.TryCapture(out id), "nothing moved");
    rig.Next();
    Check(!rig.Axes.TryCapture(out id), "nothing moved");

    // Two moving together: the one that moved most.
    rig.Next();
    rig.Devices.Set(0, .6f);
    rig.Devices.Set(1, .95f);
    rig.Axes.TryCapture(out id);
    rig.Next();
    rig.Devices.Set(0, .61f);
    rig.Devices.Set(1, .96f);
    Check(rig.Axes.TryCapture(out id) && id == "rw:a:0", "the larger move wins: " + id);
  }

  [Suite("a capture starts over after a pause, and one frame is asked once")]
  public static void CaptureArming()
  {
    Rig rig = new();
    rig.Devices.Add("rw:a:0", "A · X", .1f);
    rig.Axes.TryCapture(out string id);
    Check(!rig.Axes.TryCapture(out id), "the same frame has nothing new to say");

    // Moved while nobody asked: the next ask is a new beginning.
    rig.Next(1);
    rig.Devices.Set(0, .7f);
    Check(!rig.Axes.TryCapture(out id), "noted after a pause");
    rig.Next();
    Check(!rig.Axes.TryCapture(out id), "and resting there is no move");
    rig.Next();
    rig.Devices.Set(0, .1f);
    Check(!rig.Axes.TryCapture(out id), "moves");
    rig.Next();
    Check(rig.Axes.TryCapture(out id) && id == "rw:a:0", "moved far enough, twice");

    // A device plugged in while waiting rests where it first shows.
    rig.Next();
    rig.Axes.TryCapture(out id);
    rig.Next();
    rig.Devices.Add("rw:c:0", "C · X", .95f);
    Check(!rig.Axes.TryCapture(out id), "a newcomer is not a move");
    rig.Next();
    Check(!rig.Axes.TryCapture(out id), "resting");
    rig.Next();
    rig.Devices.Set(1, .5f);
    rig.Axes.TryCapture(out id);
    rig.Next();
    rig.Devices.Set(1, .52f);
    Check(rig.Axes.TryCapture(out id) && id == "rw:c:0", "then it moves");

    // Nothing plugged in: no answer, no trouble.
    Rig empty = new() { WheelThrows = true };
    for (int i = 0; i < 5; i++)
    {
      empty.Next();
      Check(!empty.Axes.TryCapture(out id), "nothing to catch");
    }
  }

  [Suite("the mouse wheel is caught by turning it a notch")]
  public static void CaptureWheel()
  {
    Rig rig = new();
    rig.Devices.Add("rw:a:0", "A · X", .5f);
    rig.Wheel = 3;
    Check(!rig.Axes.TryCapture(out string id), "what turned before the first look doesn't count");
    rig.Next();
    rig.Wheel = .4f;
    Check(!rig.Axes.TryCapture(out id), "less than a notch");
    rig.Next();
    rig.Wheel = .4f;
    Check(!rig.Axes.TryCapture(out id), "still less");
    rig.Next();
    rig.Wheel = .4f;
    Check(rig.Axes.TryCapture(out id) && id == "wheel", "a notch");
    rig.Next();
    rig.Wheel = -2;
    Check(!rig.Axes.TryCapture(out id), "noted again after an answer");
    rig.Next();
    rig.Wheel = -1;
    Check(rig.Axes.TryCapture(out id) && id == "wheel", "the other way too");
  }

  [Suite("labels name the device and axis, and say when it is gone")]
  public static void Labels()
  {
    Rig rig = new();
    rig.Devices.Add("rw:knob:0", "Sayo Knob · Axis 1", .5f);
    Equal("Mouse wheel", rig.Axes.Label("wheel"));
    Equal("Sayo Knob · Axis 1", rig.Axes.Label("rw:knob:0"));
    Equal(string.Empty, rig.Axes.Label(null));
    Equal("Unknown axis", rig.Axes.Label("rw:never:0"));
    rig.Next();
    rig.Devices.Clear();
    Equal("Sayo Knob · Axis 1 (disconnected)", rig.Axes.Label("rw:knob:0"));
  }

  [Suite("reading knobs allocates nothing once an axis has been seen")]
  public static void NoAllocation()
  {
    Rig rig = new();
    rig.Devices.Add("rw:knob:0", "Knob · X", .1f);
    rig.Devices.Add("rw:knob:1", "Knob · Y", .1f);
    rig.Wheel = 1;
    float position = 0;
    void Frame()
    {
      rig.Next();
      position = (position + .07f) % 1;
      rig.Devices.Set(0, position);
      rig.Axes.TryRead("rw:knob:0", out _);
      rig.Axes.TryRead("rw:knob:1", out _);
      rig.Axes.TryRead("wheel", out _);
      rig.Axes.TryRead("rw:gone:0", out _);
      rig.Axes.Label("rw:knob:0");
      rig.Axes.TryCapture(out _);
    }
    for (int i = 0; i < 500; i++)
      Frame();
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 20000; i++)
      Frame();
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(allocated == 0, "a frame of knobs allocated " + allocated + " bytes");
  }

  private sealed class Rig
  {
    private int _frame = 1;
    private double _clock;

    public Rig() => Axes = new KeyViewerAxes(Devices, ReadWheel, () => _frame, () => _clock);

    public FakeDevices Devices { get; } = new();
    public KeyViewerAxes Axes { get; }
    public float Wheel { get; set; }
    public bool WheelThrows { get; set; }
    public int WheelCalls { get; private set; }

    // A frame later, a sixtieth of a second on by default.
    public void Next(double seconds = 1 / 60.0)
    {
      _frame++;
      _clock += seconds;
      Wheel = 0;
    }

    private float ReadWheel()
    {
      WheelCalls++;
      if (WheelThrows)
        throw new InvalidOperationException("the old input class is switched off");
      return Wheel;
    }
  }

  private sealed class FakeDevices : IAxisDevices
  {
    private readonly List<(string Id, string Label, float Position)> _axes = new();

    public int Version { get; private set; }
    public int Count => _axes.Count;

    public void Refresh() { }

    public string Id(int index) => _axes[index].Id;

    public string Label(int index) => _axes[index].Label;

    public float Position(int index) => _axes[index].Position;

    public void Add(string id, string label, float position)
    {
      _axes.Add((id, label, position));
      Version++;
    }

    public void Clear()
    {
      _axes.Clear();
      Version++;
    }

    public void Set(int index, float position) => _axes[index] = (_axes[index].Id, _axes[index].Label, position);
  }
}
