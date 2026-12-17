using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Element.Infrastructure.Game.Input;

/// <summary>
/// The axes of the controllers ADOFAI's own input library (Rewired) has found.
/// Element holds no reference to Rewired: the library is looked up in the game's
/// assemblies the first time it is needed and its few members are bound once to
/// typed delegates, so asking for an axis in a frame costs a delegate call and
/// allocates nothing. Where the library is missing or does not look as expected
/// there are no axes, and nothing is thrown. Only absolute axes of joysticks
/// count (knobs, sticks, triggers); mice and keyboards are left to the game.
/// Main thread only.
/// </summary>
internal sealed class RewiredAxisDevices : IAxisDevices
{
  // Calls to wait before looking for the library again, or for the devices after an error.
  private const int RetryCalls = 300;
  private const int MaxDeviceName = 20;

  private readonly Assembly _assembly;
  private readonly List<object> _sticks = new();
  private readonly List<bool> _connected = new();
  private readonly List<string> _ids = new();
  private readonly List<string> _labels = new();
  private readonly List<object> _owners = new();
  private readonly List<int> _indices = new();
  private Api _api;
  private int _cooldown;

  /// <summary>Looks for the library among the game's assemblies.</summary>
  public RewiredAxisDevices() { }

  /// <summary>Uses the library in <paramref name="assembly"/>; for checking the binding.</summary>
  internal RewiredAxisDevices(Assembly assembly) => _assembly = assembly;

  public int Version { get; private set; }

  public int Count => _ids.Count;

  /// <summary>Whether the library was found and fits; false until the first <see cref="Refresh"/> finds it.</summary>
  internal bool Bound => _api != null;

  public string Id(int index) => _ids[index];

  public string Label(int index) => _labels[index];

  public float Position(int index)
  {
    try
    {
      float value = _api.Raw(_owners[index], _indices[index]);
      return float.IsNaN(value) ? .5f : Mathf.Clamp01((value + 1) * .5f);
    }
    catch (Exception)
    {
      Drop();
      return 0;
    }
  }

  public void Refresh()
  {
    if (_cooldown > 0)
    {
      _cooldown--;
      return;
    }
    try
    {
      _api ??= Bind(_assembly ?? Find());
      if (_api == null)
      {
        _cooldown = RetryCalls;
        return;
      }
      if (!_api.Ready())
      {
        if (_ids.Count > 0)
          Drop();
        return;
      }
      object helper = _api.Controllers();
      object list = _api.Joysticks(helper);
      if (!Changed(helper, list))
        return;
      Rebuild(helper, list);
    }
    catch (Exception)
    {
      Drop();
      _cooldown = RetryCalls;
    }
  }

  private bool Changed(object helper, object list)
  {
    int count = _api.JoystickCount(helper);
    if (count != _sticks.Count)
      return true;
    for (int i = 0; i < count; i++)
    {
      object stick = _api.JoystickAt(list, i);
      if (!ReferenceEquals(stick, _sticks[i]) || _api.Connected(stick) != _connected[i])
        return true;
    }
    return false;
  }

  private void Rebuild(object helper, object list)
  {
    Clear();
    int count = _api.JoystickCount(helper);
    for (int i = 0; i < count; i++)
    {
      object stick = _api.JoystickAt(list, i);
      bool connected = _api.Connected(stick);
      _sticks.Add(stick);
      _connected.Add(connected);
      if (connected)
        AddAxes(stick);
    }
    Version++;
  }

  private void AddAxes(object stick)
  {
    string name = _api.HardwareName(stick) ?? string.Empty;
    string model = "rw:" + _api.HardwareGuid(stick).ToString("N") + "-" + Hash(name).ToString("x8");
    string device = Shorten(name.Trim());
    object axes = _api.Axes(stick);
    int count = _api.AxisCount(stick);
    for (int i = 0; i < count; i++)
    {
      object axis = _api.AxisAt(axes, i);
      // A relative axis reports how far it moved since last time, not where it is.
      if (_api.IsRelative(axis))
        continue;
      string id = model + ":" + _api.AxisId(axis);
      // Two of the same kind of device are told apart by the order they were found in.
      for (int twin = 2; _ids.Contains(id); twin++)
        id = model + ":" + _api.AxisId(axis) + "#" + twin;
      string axisName = (_api.AxisName(axis) ?? string.Empty).Trim();
      if (axisName.Length == 0)
        axisName = "Axis " + (i + 1);
      _ids.Add(id);
      _labels.Add(device.Length == 0 ? axisName : device + " · " + axisName);
      _owners.Add(stick);
      _indices.Add(i);
    }
  }

  private void Drop()
  {
    if (_ids.Count == 0 && _sticks.Count == 0)
      return;
    Clear();
    Version++;
  }

  private void Clear()
  {
    _sticks.Clear();
    _connected.Clear();
    _ids.Clear();
    _labels.Clear();
    _owners.Clear();
    _indices.Clear();
  }

  // FNV-1a: the same on every run and every runtime, unlike string.GetHashCode.
  private static uint Hash(string text)
  {
    uint hash = 2166136261;
    foreach (char c in text.Trim().ToLowerInvariant())
      hash = (hash ^ c) * 16777619;
    return hash;
  }

  private static string Shorten(string name) =>
    name.Length <= MaxDeviceName ? name : name.Substring(0, MaxDeviceName - 1).TrimEnd() + "…";

  private static Assembly Find()
  {
    foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
      if (assembly.GetName().Name == "Rewired_Core")
        return assembly;
    return null;
  }

  // Everything the devices need from the library, bound once. Null when it does not fit.
  private static Api Bind(Assembly assembly)
  {
    if (assembly == null)
      return null;
    try
    {
      const BindingFlags Static = BindingFlags.Public | BindingFlags.Static;
      const BindingFlags Instance = BindingFlags.Public | BindingFlags.Instance;
      Type reInput = assembly.GetType("Rewired.ReInput", true);
      MethodInfo controllers = reInput.GetProperty("controllers", Static).GetMethod;
      Type helper = controllers.ReturnType;
      PropertyInfo joysticks = helper.GetProperty("Joysticks", Instance);
      Type stick = joysticks.PropertyType.GetGenericArguments()[0];
      PropertyInfo axes = stick.GetProperty("Axes", Instance);
      Type axis = axes.PropertyType.GetGenericArguments()[0];
      return new Api
      {
        Ready =
          (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), reInput.GetProperty("isReady", Static).GetMethod),
        Controllers = (Func<object>)Delegate.CreateDelegate(typeof(Func<object>), controllers),
        JoystickCount = Get<int>(helper.GetProperty("joystickCount", Instance).GetMethod),
        Joysticks = Get<object>(joysticks.GetMethod),
        JoystickAt = At<object>(joysticks.PropertyType.GetProperty("Item").GetMethod),
        Connected = Get<bool>(stick.GetProperty("isConnected", Instance).GetMethod),
        HardwareName = Get<string>(stick.GetProperty("hardwareName", Instance).GetMethod),
        HardwareGuid = Get<Guid>(stick.GetProperty("hardwareTypeGuid", Instance).GetMethod),
        Axes = Get<object>(axes.GetMethod),
        AxisCount = Get<int>(stick.GetProperty("axisCount", Instance).GetMethod),
        AxisAt = At<object>(axes.PropertyType.GetProperty("Item").GetMethod),
        Raw = At<float>(stick.GetMethod("GetAxisRaw", Instance, null, new[] { typeof(int) }, null)),
        AxisId = Member<int>(axis, "id"),
        AxisName = Member<string>(axis, "name"),
        IsRelative = Relative(axis),
      };
    }
    catch (Exception)
    {
      return null;
    }
  }

  // A getter taking the object it belongs to, without a reference to its type.
  private static Func<object, TResult> Get<TResult>(MethodInfo getter)
  {
    return (Func<object, TResult>)
      typeof(RewiredAxisDevices)
        .GetMethod(nameof(MakeGetter), BindingFlags.NonPublic | BindingFlags.Static)
        .MakeGenericMethod(getter.DeclaringType, typeof(TResult))
        .Invoke(null, new object[] { getter });
  }

  private static Func<object, int, TResult> At<TResult>(MethodInfo method) =>
    (Func<object, int, TResult>)
      typeof(RewiredAxisDevices)
        .GetMethod(nameof(MakeIndexer), BindingFlags.NonPublic | BindingFlags.Static)
        .MakeGenericMethod(method.DeclaringType, typeof(TResult))
        .Invoke(null, new object[] { method });

  private static Func<object, TResult> MakeGetter<TTarget, TResult>(MethodInfo method)
    where TTarget : class
  {
    Func<TTarget, TResult> typed =
      (Func<TTarget, TResult>)Delegate.CreateDelegate(typeof(Func<TTarget, TResult>), method);
    return target => typed((TTarget)target);
  }

  private static Func<object, int, TResult> MakeIndexer<TTarget, TResult>(MethodInfo method)
    where TTarget : class
  {
    Func<TTarget, int, TResult> typed =
      (Func<TTarget, int, TResult>)Delegate.CreateDelegate(typeof(Func<TTarget, int, TResult>), method);
    return (target, index) => typed((TTarget)target, index);
  }

  // A field or property read on an object, only when the axes are listed.
  private static Func<object, T> Member<T>(Type type, string name)
  {
    FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.Instance);
    if (field != null)
      return target => (T)field.GetValue(target);
    PropertyInfo property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
    return target => (T)property.GetValue(target);
  }

  private static Func<object, bool> Relative(Type axis)
  {
    PropertyInfo mode = axis.GetProperty("axisCoordinateMode", BindingFlags.Public | BindingFlags.Instance);
    return target => mode.GetValue(target).ToString() == "Relative";
  }

  private sealed class Api
  {
    public Func<bool> Ready;
    public Func<object> Controllers;
    public Func<object, int> JoystickCount;
    public Func<object, object> Joysticks;
    public Func<object, int, object> JoystickAt;
    public Func<object, bool> Connected;
    public Func<object, string> HardwareName;
    public Func<object, Guid> HardwareGuid;
    public Func<object, object> Axes;
    public Func<object, int> AxisCount;
    public Func<object, int, object> AxisAt;
    public Func<object, int, float> Raw;
    public Func<object, int> AxisId;
    public Func<object, string> AxisName;
    public Func<object, bool> IsRelative;
  }
}
