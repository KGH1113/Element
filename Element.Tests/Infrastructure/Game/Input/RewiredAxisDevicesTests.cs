using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Element.Infrastructure.Game.Input;
using Element.Tests.Support;
using Rewired;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.Game.Input;

/// <summary>
/// The game's input library reached without a reference to it: its members are found by
/// name, once. Checked against a stand-in with the same members and against the
/// real Rewired_Core.dll when the game is installed.
/// </summary>
internal static class RewiredAxisDevicesTests
{
  private static readonly Guid Knob = new("11111111-2222-3333-4444-555555555555");

  [Suite("controllers' absolute axes become knobs with stable ids, labels and positions")]
  public static void Listing()
  {
    ReInput.Reset();
    RewiredAxisDevices devices = Devices();
    devices.Refresh();
    Check(devices.Bound, "the library fits");
    Equal(0, devices.Count);
    Equal(0, devices.Version);

    ReInput.isReady = true;
    Joystick knob = ReInput.Add("Sayo Knob", Knob, NewAxis(0, "X"), NewAxis(1, "Y", relative: true), NewAxis(7, ""));
    Joystick off = ReInput.Add("Gamepad", Guid.NewGuid(), NewAxis(0, "Left Stick X"));
    off.isConnected = false;
    devices.Refresh();
    Equal(2, devices.Count);
    Equal(1, devices.Version);
    string prefix = "rw:" + Knob.ToString("N") + "-";
    Check(devices.Id(0).StartsWith(prefix) && devices.Id(0).EndsWith(":0"), "model and axis: " + devices.Id(0));
    Check(devices.Id(1).StartsWith(prefix) && devices.Id(1).EndsWith(":7"), "the axis's own number: " + devices.Id(1));
    Equal("Sayo Knob · X", devices.Label(0));
    Equal("Sayo Knob · Axis 3", devices.Label(1));

    knob.Axes[0].Raw = -1;
    Equal(0f, devices.Position(0), 1e-6f, "the low end");
    knob.Axes[0].Raw = 0;
    Equal(.5f, devices.Position(0), 1e-6f, "the middle");
    knob.Axes[0].Raw = 1;
    Equal(1f, devices.Position(0), 1e-6f, "the high end");
    knob.Axes[0].Raw = 5;
    Equal(1f, devices.Position(0), 1e-6f, "never past it");
    knob.Axes[0].Raw = float.NaN;
    Equal(.5f, devices.Position(0), 1e-6f, "a broken reading is the middle");

    // Asking again changes nothing; a plug does.
    string id = devices.Id(0);
    devices.Refresh();
    devices.Refresh();
    Equal(1, devices.Version);
    off.isConnected = true;
    devices.Refresh();
    Equal(3, devices.Count);
    Equal(2, devices.Version);
    Equal(id, devices.Id(0));
    Equal("Gamepad · Left Stick X", devices.Label(2));
    ReInput.Helper.Joysticks.Remove(off);
    devices.Refresh();
    Equal(2, devices.Count);
    Equal(3, devices.Version);

    // The same model plugged in twice is told apart by order; the id does not depend on the port.
    Joystick twin = ReInput.Add("  SAYO knob ", Knob, NewAxis(0, "X"));
    devices.Refresh();
    Equal(3, devices.Count);
    Equal(id + "#2", devices.Id(2));
    Equal(id, devices.Id(0));

    // A name Rewired does not know: a long one is shortened for the label, not the id.
    ReInput.Reset();
    ReInput.isReady = true;
    ReInput.Add("A very long controller name indeed", Guid.Empty, NewAxis(3, "Dial"));
    RewiredAxisDevices fresh = Devices();
    fresh.Refresh();
    Equal(1, fresh.Count);
    Equal("A very long control… · Dial", fresh.Label(0));
    Check(fresh.Id(0).StartsWith("rw:" + Guid.Empty.ToString("N") + "-") && fresh.Id(0).EndsWith(":3"), fresh.Id(0));
    ReInput.Reset();
    ReInput.isReady = true;
    ReInput.Add("Another controller", Guid.Empty, NewAxis(3, "Dial"));
    RewiredAxisDevices other = Devices();
    other.Refresh();
    Check(other.Id(0) != fresh.Id(0), "two unknown controllers of different names are different");
    GC.KeepAlive(twin);
    ReInput.Reset();
  }

  [Suite("the library going away, or failing, leaves no axes and throws nothing")]
  public static void Failing()
  {
    ReInput.Reset();
    ReInput.isReady = true;
    Joystick knob = ReInput.Add("Sayo Knob", Knob, NewAxis(0, "X"));
    RewiredAxisDevices devices = Devices();
    devices.Refresh();
    Equal(1, devices.Count);

    ReInput.isReady = false;
    devices.Refresh();
    Equal(0, devices.Count);
    ReInput.isReady = true;
    devices.Refresh();
    Equal(1, devices.Count);

    // A read that throws drops the axes at once instead of throwing every frame.
    knob.Throws = true;
    Equal(0f, devices.Position(0), 0, "a failed read is nothing");
    Equal(0, devices.Count);
    int version = devices.Version;
    knob.Throws = false;
    for (int i = 0; i < 400; i++)
      devices.Refresh();
    Equal(1, devices.Count);
    Check(devices.Version > version, "and it looks again after a while");

    ReInput.Throwing = true;
    for (int i = 0; i < 400; i++)
      devices.Refresh();
    Equal(0, devices.Count);
    ReInput.Reset();

    // Another assembly entirely: no library, no axes, no trouble.
    RewiredAxisDevices missing = new(typeof(string).Assembly);
    for (int i = 0; i < 10; i++)
      missing.Refresh();
    Check(!missing.Bound && missing.Count == 0 && missing.Version == 0, "nothing to bind");
    RewiredAxisDevices none = new();
    none.Refresh();
    Equal(0, none.Count);
  }

  [Suite("the real Rewired_Core.dll has every member the binding needs")]
  public static void RealLibrary()
  {
    string path = RewiredPath();
    if (path == null)
    {
      Console.WriteLine("  (Rewired_Core.dll not found: skipped)");
      return;
    }
    RewiredAxisDevices devices = new(Assembly.LoadFrom(path));
    devices.Refresh();
    Check(devices.Bound, "Rewired_Core.dll at " + path + " does not look as the binding expects");
    Equal(0, devices.Count);
    Equal(0, devices.Version);
  }

  private static RewiredAxisDevices Devices() => new(typeof(ReInput).Assembly);

  private static Axis NewAxis(int id, string name, bool relative = false) =>
    new(id, name) { axisCoordinateMode = relative ? AxisCoordinateMode.Relative : AxisCoordinateMode.Absolute };

  private static string RewiredPath()
  {
    List<string> folders = new();
    try
    {
      folders.Add(Path.GetDirectoryName(typeof(scrController).Assembly.Location));
    }
    catch (Exception) { }
    folders.Add(Environment.GetEnvironmentVariable("ADOFAI_MANAGED"));
    folders.Add(
      Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Personal),
        "Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice/ADanceOfFireAndIce.app/Contents/Resources/Data/Managed"
      )
    );
    foreach (string folder in folders)
    {
      string file = folder == null ? null : Path.Combine(folder, "Rewired_Core.dll");
      if (file != null && File.Exists(file))
        return file;
    }
    return null;
  }
}
