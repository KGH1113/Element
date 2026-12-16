using System;
using System.Collections.Generic;

// A stand-in with the members of the game's input library (Rewired) that
// Element binds to, so the binding can be run without the game. It is looked up by name
// like the real one; RewiredAxisDevicesTests also checks the real library for the same members.
namespace Rewired;

public enum AxisCoordinateMode
{
  Absolute,
  Relative,
}

public static class ReInput
{
  public static bool isReady { get; set; }

  public static bool Throwing { get; set; }

  public static ControllerHelper Helper { get; } = new();

  public static ControllerHelper controllers => Throwing ? throw new InvalidOperationException("not ready") : Helper;

  public static void Reset()
  {
    isReady = false;
    Throwing = false;
    Helper.Joysticks.Clear();
  }

  public static Joystick Add(string name, Guid model, params Axis[] axes)
  {
    Joystick joystick = new() { hardwareName = name, hardwareTypeGuid = model };
    foreach (Axis axis in axes)
      joystick.Axes.Add(axis);
    Helper.Joysticks.Add(joystick);
    return joystick;
  }
}

public sealed class ControllerHelper
{
  public int joystickCount => Joysticks.Count;

  public IList<Joystick> Joysticks { get; } = new List<Joystick>();
}

public abstract class Controller
{
  public bool isConnected { get; set; } = true;

  public string hardwareName { get; set; }

  public Guid hardwareTypeGuid { get; set; }
}

public abstract class ControllerWithAxes : Controller
{
  public bool Throws { get; set; }

  public int axisCount => Axes.Count;

  public IList<Axis> Axes { get; } = new List<Axis>();

  public float GetAxisRaw(int index) => Throws ? throw new InvalidOperationException("read failed") : Axes[index].Raw;
}

public sealed class Joystick : ControllerWithAxes { }

public sealed class Axis
{
  public readonly int id;
  public readonly string name;

  public Axis(int id, string name)
  {
    this.id = id;
    this.name = name;
  }

  public AxisCoordinateMode axisCoordinateMode { get; set; }

  public float Raw { get; set; }
}
