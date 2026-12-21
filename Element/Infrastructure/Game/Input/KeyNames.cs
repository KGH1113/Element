using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using SkyHook;
using UnityEngine;

namespace Element.Infrastructure.Game.Input;

internal static class KeyNames
{
  private static readonly Dictionary<KeyCode, string> Bindings = new();
  private static readonly Dictionary<string, KeyCode> NamedKeys = CreateNamedKeys();

  public static string Binding(KeyCode key) => Bindings.TryGetValue(key, out string name) ? name : UnityName(key);

  // Presets may spell a physical key using any of the same aliases as the limiter.
  internal static string CanonicalBinding(string name) =>
    NamedKeys.TryGetValue(Normalize(name), out KeyCode key) ? Binding(key) : null;

  private static readonly Dictionary<KeyCode, string> UnityNames = CreateUnityNames();

  public static string UnityName(KeyCode key) => UnityNames.TryGetValue(key, out string name) ? name : string.Empty;

  private static Dictionary<KeyCode, string> CreateUnityNames()
  {
    Dictionary<KeyCode, string> names = new();
    foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
      names[key] = key.ToString();
    return names;
  }

  private static readonly Dictionary<KeyLabel, KeyCode> Labels = CreateLabels();
  private static readonly bool Windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
  private static readonly bool Mac = RuntimeInformation.IsOSPlatform(OSPlatform.OSX);

  private static Dictionary<KeyLabel, KeyCode> CreateLabels()
  {
    // The game maps both ':' and ';' to Semicolon. Prefer the physical
    // key even though Colon appears first in Unity's numeric enum.
    Dictionary<KeyLabel, KeyCode> labels = new()
    {
      [KeyLabel.Apostrophe] = KeyCode.Quote,
      [KeyLabel.Semicolon] = KeyCode.Semicolon,
    };
    foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
    {
      if (key <= KeyCode.None || key >= KeyCode.Mouse0)
        continue;
      KeyLabel label = SkyHookKeyMapper.UnityKeyToSkyHookKey(key);
      if (label != KeyLabel.Unknown && !labels.ContainsKey(label))
        labels.Add(label, key);
    }
    return labels;
  }

  // Mac polling and the hardware-state check must use one held-key identity.
  public static KeyCode MacPhysicalKey(KeyCode key) =>
    key switch
    {
      KeyCode.Colon => KeyCode.Semicolon,
      KeyCode.Pipe => KeyCode.Backslash,
      KeyCode.LeftWindows => KeyCode.LeftMeta,
      KeyCode.RightWindows => KeyCode.RightMeta,
      _ => key,
    };

  public static KeyCode FromHook(KeyLabel label, ushort native) => FromHook(label, native, Windows, Mac);

  internal static KeyCode FromHook(KeyLabel label, ushort native, bool windows, bool mac)
  {
    if (windows)
    {
      if (native == 0x5D)
        return KeyCode.Menu;
      if (native == 0x5B)
        return KeyCode.LeftMeta;
      if (native == 0x5C)
        return KeyCode.RightMeta;
    }
    if (mac)
    {
      if (native == 0x31 || native == 0x64)
        return KeyCode.Backslash;
      // Some ISO and Korean keyboards send the physical backslash as
      // Non-US # or International3. Keep a real label when one is supplied.
#pragma warning disable CS0618 // The game's older SkyHook can still report IgnoredInternal.
      if ((native is 0x32 or 0x89) && (label is KeyLabel.Unknown or KeyLabel.IgnoredInternal))
        return KeyCode.Backslash;
#pragma warning restore CS0618
      if (native == 0x28)
        return KeyCode.Return;
      if (native == 0x58)
        return KeyCode.KeypadEnter;
      if (native >= 0xE0 && native <= 0xE7)
        return MacModifiers[native - 0xE0];
    }
    return Labels.TryGetValue(label, out KeyCode key) ? key : KeyCode.None;
  }

  private static readonly KeyCode[] MacModifiers =
  {
    KeyCode.LeftControl,
    KeyCode.LeftShift,
    KeyCode.LeftAlt,
    KeyCode.LeftMeta,
    KeyCode.RightControl,
    KeyCode.RightShift,
    KeyCode.RightAlt,
    KeyCode.RightMeta,
  };

  internal static void AddAsyncKeys(ResolvedLimiterKey resolved, HashSet<ushort> keys)
  {
    if (resolved.HasAsyncKey)
      keys.Add(resolved.AsyncKey);

    // SkyHook maps both ANSI (0x31) and ISO (0x64) HID usages to BackSlash,
    // but its reverse lookup returns only the ANSI usage.
    if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX) && resolved.UnityKey == KeyCode.Backslash)
    {
      keys.Add(0x31);
      keys.Add(0x64);
    }
  }

  public static bool TryResolve(string rawKey, out ResolvedLimiterKey resolved)
  {
    resolved = default;
    string key = Normalize(rawKey);
    if (string.IsNullOrEmpty(key) || !NamedKeys.TryGetValue(key, out KeyCode unityKey))
      return false;
    resolved = Resolve(unityKey);
    return true;
  }

  /// <summary>The Unity key and, where SkyHook knows it, the code async input reports for it.</summary>
  public static ResolvedLimiterKey Resolve(KeyCode unityKey)
  {
    // SkyHook labels the context-menu key Unknown, but the Windows
    // keyboard still reports VK_APPS to the game's async key limiter.
    if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && TryGetWindowsAsyncKey(unityKey, out ushort windowsKey))
      return new ResolvedLimiterKey(unityKey, true, windowsKey);

    ResolvedLimiterKey resolved;
    KeyLabel label = unityKey == KeyCode.Quote ? KeyLabel.Apostrophe : SkyHookKeyMapper.UnityKeyToSkyHookKey(unityKey);
    if (label == KeyLabel.Unknown)
      return new ResolvedLimiterKey(unityKey, false, 0);

    try
    {
      if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX) && TryGetMacAsyncKey(unityKey, out ushort macAsyncKey))
        return new ResolvedLimiterKey(unityKey, true, macAsyncKey);

      ushort asyncKey = SkyHookKeyMapper.KeyLabelToNativeKeyCode(label);
      resolved =
        asyncKey == ushort.MaxValue
          ? new ResolvedLimiterKey(unityKey, false, 0)
          : new ResolvedLimiterKey(unityKey, true, asyncKey);
    }
    catch
    {
      // Unity input can still be limited when a platform has no SkyHook mapping.
      resolved = new ResolvedLimiterKey(unityKey, false, 0);
    }
    return resolved;
  }

  internal static bool TryGetWindowsAsyncKey(KeyCode unityKey, out ushort asyncKey)
  {
    asyncKey = unityKey == KeyCode.Menu ? (ushort)0x5D : (ushort)0;
    return unityKey == KeyCode.Menu;
  }

  // SkyHook's macOS reverse mapper does not resolve Return, returns
  // ushort.MaxValue for Shift, and does not preserve the left/right
  // distinction for Command. Its callback and RDInput AsyncKeyCode values use
  // USB HID usages directly.
  internal static bool TryGetMacAsyncKey(KeyCode unityKey, out ushort asyncKey)
  {
    if (unityKey == KeyCode.Return)
      asyncKey = 0x28;
    else if (unityKey == KeyCode.KeypadEnter)
      asyncKey = 0x58;
    else
    {
      int index = Array.IndexOf(MacModifiers, unityKey);
      asyncKey = index < 0 ? (ushort)0 : (ushort)(0xE0 + index);
      return index >= 0;
    }
    return true;
  }

  internal static string Normalize(string value) =>
    string.IsNullOrWhiteSpace(value)
      ? string.Empty
      : value.Trim().Replace(" ", string.Empty).Replace("_", string.Empty).ToUpperInvariant();

  private static Dictionary<string, KeyCode> CreateNamedKeys()
  {
    Dictionary<string, KeyCode> keys = new(StringComparer.OrdinalIgnoreCase);
    for (char value = 'A'; value <= 'Z'; value++)
      Add(keys, (KeyCode)((int)KeyCode.A + value - 'A'), value.ToString());
    for (int value = 0; value <= 9; value++)
      Add(keys, (KeyCode)((int)KeyCode.Alpha0 + value), value.ToString());

    Add(keys, KeyCode.LeftShift, "LEFT SHIFT", "LSHIFT");
    Add(keys, KeyCode.RightShift, "RIGHT SHIFT", "RSHIFT");
    Add(keys, KeyCode.LeftControl, "LEFT CTRL", "LEFTCONTROL", "LCTRL");
    Add(keys, KeyCode.RightControl, "25", "RIGHT CTRL", "RIGHTCONTROL", "RCTRL");
    Add(keys, KeyCode.LeftAlt, "LEFT ALT", "LALT");
    Add(keys, KeyCode.RightAlt, "21", "RIGHT ALT", "RALT");
    Add(keys, KeyCode.LeftMeta, "91", "LEFT META", "LEFTWIN", "LEFT WINDOWS");
    Add(keys, KeyCode.RightMeta, "92", "RIGHT META", "RIGHTWIN", "RIGHT WINDOWS");
    Add(keys, KeyCode.Menu, "CONTEXT MENU", "APPS", "MENU", "93");
    Add(keys, KeyCode.Backspace, "BACKSPACE");
    Add(keys, KeyCode.Tab, "TAB");
    Add(keys, KeyCode.Return, "RETURN", "ENTER");
    Add(keys, KeyCode.Pause, "19", "PAUSE");
    Add(keys, KeyCode.Escape, "ESCAPE", "ESC");
    Add(keys, KeyCode.Space, "SPACE");
    Add(keys, KeyCode.CapsLock, "CAPS LOCK");
    Add(keys, KeyCode.ScrollLock, "SCROLL LOCK");
    Add(keys, KeyCode.Numlock, "NUM LOCK");
    Add(keys, KeyCode.Print, "PRINT SCREEN");
    Add(keys, KeyCode.Insert, "INS", "INSERT");
    Add(keys, KeyCode.Delete, "DELETE", "DEL");
    Add(keys, KeyCode.Home, "HOME");
    Add(keys, KeyCode.End, "END");
    Add(keys, KeyCode.PageUp, "PAGE UP");
    Add(keys, KeyCode.PageDown, "PAGE DOWN");
    Add(keys, KeyCode.UpArrow, "UP ARROW");
    Add(keys, KeyCode.DownArrow, "DOWN ARROW");
    Add(keys, KeyCode.LeftArrow, "LEFT ARROW");
    Add(keys, KeyCode.RightArrow, "RIGHT ARROW");
    Add(keys, KeyCode.Minus, "MINUS", "-");
    Add(keys, KeyCode.Equals, "EQUALS", "EQUAL", "=");
    Add(keys, KeyCode.LeftBracket, "SQUARE BRACKET OPEN", "LEFTBRACKET", "[");
    Add(keys, KeyCode.RightBracket, "SQUARE BRACKET CLOSE", "RIGHTBRACKET", "]");
    Add(keys, KeyCode.Semicolon, "SEMICOLON", ";");
    Add(keys, KeyCode.Quote, "QUOTE", "'");
    Add(keys, KeyCode.BackQuote, "SECTION", "GRAVE", "BACKQUOTE", "`");
    Add(keys, KeyCode.Backslash, "BACKSLASH", "\\");
    Add(keys, KeyCode.Comma, "COMMA", ",");
    Add(keys, KeyCode.Period, "DOT", "PERIOD", ".");
    Add(keys, KeyCode.Slash, "FORWARD SLASH", "SLASH", "/");

    for (int value = 0; value <= 9; value++)
      Add(keys, (KeyCode)((int)KeyCode.Keypad0 + value), "NUMPAD " + value);
    Add(keys, KeyCode.KeypadMultiply, "NUMPAD MULTIPLY");
    Add(keys, KeyCode.KeypadPlus, "NUMPAD PLUS");
    Add(keys, KeyCode.KeypadMinus, "NUMPAD MINUS");
    Add(keys, KeyCode.KeypadPeriod, "NUMPAD DELETE", "NUMPADDOT", "NUMPADDECIMAL");
    Add(keys, KeyCode.KeypadDivide, "NUMPAD DIVIDE");
    Add(keys, KeyCode.KeypadEnter, "NUMPAD RETURN", "NUMPADENTER");

    for (int value = 1; value <= 15; value++)
      Add(keys, (KeyCode)((int)KeyCode.F1 + value - 1), "F" + value);

    Add(keys, KeyCode.Mouse0, "MOUSE1");
    Add(keys, KeyCode.Mouse1, "MOUSE2");
    Add(keys, KeyCode.Mouse2, "MOUSE3");
    Add(keys, KeyCode.Mouse3, "MOUSE4");
    Add(keys, KeyCode.Mouse4, "MOUSE5");

    Add(keys, KeyCode.JoystickButton0, "GP_A");
    Add(keys, KeyCode.JoystickButton1, "GP_B");
    Add(keys, KeyCode.JoystickButton2, "GP_X");
    Add(keys, KeyCode.JoystickButton3, "GP_Y");
    Add(keys, KeyCode.JoystickButton4, "GP_LB");
    Add(keys, KeyCode.JoystickButton5, "GP_RB");
    Add(keys, KeyCode.JoystickButton6, "GP_LT");
    Add(keys, KeyCode.JoystickButton7, "GP_RT");
    Add(keys, KeyCode.JoystickButton8, "GP_BACK");
    Add(keys, KeyCode.JoystickButton9, "GP_START");
    Add(keys, KeyCode.JoystickButton10, "GP_LS");
    Add(keys, KeyCode.JoystickButton11, "GP_RS");
    Add(keys, KeyCode.JoystickButton12, "GP_UP");
    Add(keys, KeyCode.JoystickButton13, "GP_DOWN");
    Add(keys, KeyCode.JoystickButton14, "GP_LEFT");
    Add(keys, KeyCode.JoystickButton15, "GP_RIGHT");
    Bindings[KeyCode.Colon] = Bindings[KeyCode.Semicolon];
    Bindings[KeyCode.LeftWindows] = Bindings[KeyCode.LeftMeta];
    Bindings[KeyCode.RightWindows] = Bindings[KeyCode.RightMeta];
    return keys;
  }

  private static void Add(Dictionary<string, KeyCode> target, KeyCode key, params string[] names)
  {
    Bindings[key] = names[0];
    foreach (string name in names)
      target[Normalize(name)] = key;
  }
}
