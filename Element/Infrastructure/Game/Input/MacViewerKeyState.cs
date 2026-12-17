using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Element.Infrastructure.Game.Input;

/// <summary>
/// Samples macOS HID state for viewer bindings when a hook edge is missing.
/// A keyboard must still report the physical press to the OS.
/// </summary>
/// <remarks>
/// Carbon key positions come from Events.h. For left/right modifiers use the
/// NX_DEVICE* masks in IOLLEvent.h. The backslash position depends on the HID
/// usage that started the press. Leave toggles and ambiguous keys such as
/// backquote to the input events.
/// </remarks>
internal static class MacViewerKeyState
{
  private const int HidSystemState = 1;

  // By Unity key code, so no lookup allocates: a key's code plus one (0 is none), or a modifier's device mask.
  private static readonly ushort[] Codes = new ushort[(int)KeyCode.Mouse0];
  private static readonly ushort[] Masks = new ushort[(int)KeyCode.Mouse0];
  private static readonly bool Mac = RuntimeInformation.IsOSPlatform(OSPlatform.OSX);
  private static readonly Func<ushort, bool> QuartzKey = KeyState;
  private static readonly Func<ulong> QuartzFlags = Flags;
  private static bool _failed;

  static MacViewerKeyState() => Fill();

  /// <summary>Whether this platform can be asked at all: a Mac whose Quartz answered every time so far.</summary>
  internal static bool Supported => Mac && !_failed;

  /// <summary>
  /// Whether <paramref name="key"/> is held on the Mac's keyboard. False, with <paramref name="held"/> false,
  /// when it cannot be known: another platform, a key left out (see the type's remarks), or Quartz not answering.
  /// </summary>
  public static bool TryRead(KeyCode key, out bool held, ushort usage = 0)
  {
    held = false;
    if (!Supported)
      return false;
    try
    {
      return TryRead(key, QuartzKey, QuartzFlags, out held, usage);
    }
    catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
    {
      // Never try again: a library that is not there costs an exception each frame.
      _failed = true;
      held = false;
      return false;
    }
  }

  /// <summary>The same with the system's answers given (a key code's state and the device flags), for checking without a Mac.</summary>
  internal static bool TryRead(
    KeyCode key,
    Func<ushort, bool> keyState,
    Func<ulong> flagsState,
    out bool held,
    ushort usage = 0
  )
  {
    held = false;
    int index = (int)key;
    if ((uint)index >= (uint)Codes.Length)
      return false;
    if (Masks[index] != 0)
    {
      held = (flagsState() & Masks[index]) != 0;
      return true;
    }
    if (Codes[index] == 0)
      return false;
    ushort position = (ushort)(Codes[index] - 1);
    // SkyHook uses USB usages. macOS uses different virtual key codes.
    // Only check a regional alternate when that position sent the press.
    if (key == KeyCode.Backslash)
      position = usage switch
      {
        0x64 => 0x0A, // kVK_ISO_Section
        0x89 => 0x5D, // kVK_JIS_Yen
        _ => position,
      };
    held = keyState(position);
    return true;
  }

  /// <summary>The Carbon virtual key code for the physical key; false for a modifier (read by flags) and any key that cannot be read.</summary>
  internal static bool TryMap(KeyCode key, out ushort virtualKey)
  {
    int index = (int)key;
    if ((uint)index >= (uint)Codes.Length || Codes[index] == 0)
    {
      virtualKey = 0;
      return false;
    }
    virtualKey = (ushort)(Codes[index] - 1);
    return true;
  }

  [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics", EntryPoint = "CGEventSourceKeyState")]
  [return: MarshalAs(UnmanagedType.I1)]
  private static extern bool CGEventSourceKeyState(int stateId, ushort key);

  [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics", EntryPoint = "CGEventSourceFlagsState")]
  private static extern ulong CGEventSourceFlagsState(int stateId);

  private static bool KeyState(ushort virtualKey) => CGEventSourceKeyState(HidSystemState, virtualKey);

  private static ulong Flags() => CGEventSourceFlagsState(HidSystemState);

  // Carbon Events.h, HIToolbox: kVK_ANSI_*, kVK_* and the keypad. Names in the comments are the header's.
  private static void Fill()
  {
    void Set(KeyCode key, ushort virtualKey) => Codes[(int)key] = (ushort)(virtualKey + 1);
    void Side(ushort mask, params KeyCode[] keys)
    {
      foreach (KeyCode key in keys)
        Masks[(int)key] = mask;
    }

    Set(KeyCode.A, 0x00); // kVK_ANSI_A
    Set(KeyCode.S, 0x01);
    Set(KeyCode.D, 0x02);
    Set(KeyCode.F, 0x03);
    Set(KeyCode.H, 0x04);
    Set(KeyCode.G, 0x05);
    Set(KeyCode.Z, 0x06);
    Set(KeyCode.X, 0x07);
    Set(KeyCode.C, 0x08);
    Set(KeyCode.V, 0x09);
    Set(KeyCode.B, 0x0B);
    Set(KeyCode.Q, 0x0C);
    Set(KeyCode.W, 0x0D);
    Set(KeyCode.E, 0x0E);
    Set(KeyCode.R, 0x0F);
    Set(KeyCode.Y, 0x10);
    Set(KeyCode.T, 0x11);
    Set(KeyCode.O, 0x1F);
    Set(KeyCode.U, 0x20);
    Set(KeyCode.I, 0x22);
    Set(KeyCode.P, 0x23);
    Set(KeyCode.L, 0x25);
    Set(KeyCode.J, 0x26);
    Set(KeyCode.K, 0x28);
    Set(KeyCode.N, 0x2D);
    Set(KeyCode.M, 0x2E);

    Set(KeyCode.Alpha1, 0x12);
    Set(KeyCode.Alpha2, 0x13);
    Set(KeyCode.Alpha3, 0x14);
    Set(KeyCode.Alpha4, 0x15);
    Set(KeyCode.Alpha6, 0x16);
    Set(KeyCode.Alpha5, 0x17);
    Set(KeyCode.Alpha9, 0x19);
    Set(KeyCode.Alpha7, 0x1A);
    Set(KeyCode.Alpha8, 0x1C);
    Set(KeyCode.Alpha0, 0x1D);

    Set(KeyCode.Equals, 0x18); // kVK_ANSI_Equal
    Set(KeyCode.Minus, 0x1B);
    Set(KeyCode.RightBracket, 0x1E);
    Set(KeyCode.LeftBracket, 0x21);
    Set(KeyCode.Quote, 0x27);
    Set(KeyCode.Semicolon, 0x29);
    Set(KeyCode.Backslash, 0x2A); // kVK_ANSI_Backslash
    Set(KeyCode.Comma, 0x2B);
    Set(KeyCode.Slash, 0x2C);
    Set(KeyCode.Period, 0x2F);

    Set(KeyCode.Return, 0x24);
    Set(KeyCode.Tab, 0x30);
    Set(KeyCode.Space, 0x31);
    Set(KeyCode.Backspace, 0x33); // kVK_Delete
    Set(KeyCode.Escape, 0x35);
    Set(KeyCode.Menu, 0x6E); // kVK_ContextualMenu
    Set(KeyCode.Insert, 0x72); // kVK_Help: the Mac keyboard's key in Insert's place
    Set(KeyCode.Home, 0x73);
    Set(KeyCode.PageUp, 0x74);
    Set(KeyCode.Delete, 0x75); // kVK_ForwardDelete
    Set(KeyCode.End, 0x77);
    Set(KeyCode.PageDown, 0x79);
    Set(KeyCode.LeftArrow, 0x7B);
    Set(KeyCode.RightArrow, 0x7C);
    Set(KeyCode.DownArrow, 0x7D);
    Set(KeyCode.UpArrow, 0x7E);

    // The two sides of each modifier, by IOLLEvent.h's device masks: NX_DEVICEL/R{CTL,SHIFT,CMD,ALT}KEYMASK.
    Side(0x0001, KeyCode.LeftControl);
    Side(0x2000, KeyCode.RightControl);
    Side(0x0002, KeyCode.LeftShift);
    Side(0x0004, KeyCode.RightShift);
    Side(0x0020, KeyCode.LeftAlt);
    Side(0x0040, KeyCode.RightAlt);
    Side(0x0008, KeyCode.LeftCommand, KeyCode.LeftMeta, KeyCode.LeftApple, KeyCode.LeftWindows);
    Side(0x0010, KeyCode.RightCommand, KeyCode.RightMeta, KeyCode.RightApple, KeyCode.RightWindows);

    Set(KeyCode.F1, 0x7A);
    Set(KeyCode.F2, 0x78);
    Set(KeyCode.F3, 0x63);
    Set(KeyCode.F4, 0x76);
    Set(KeyCode.F5, 0x60);
    Set(KeyCode.F6, 0x61);
    Set(KeyCode.F7, 0x62);
    Set(KeyCode.F8, 0x64);
    Set(KeyCode.F9, 0x65);
    Set(KeyCode.F10, 0x6D);
    Set(KeyCode.F11, 0x67);
    Set(KeyCode.F12, 0x6F);
    Set(KeyCode.F13, 0x69);
    Set(KeyCode.F14, 0x6B);
    Set(KeyCode.F15, 0x71);

    Set(KeyCode.Keypad0, 0x52);
    Set(KeyCode.Keypad1, 0x53);
    Set(KeyCode.Keypad2, 0x54);
    Set(KeyCode.Keypad3, 0x55);
    Set(KeyCode.Keypad4, 0x56);
    Set(KeyCode.Keypad5, 0x57);
    Set(KeyCode.Keypad6, 0x58);
    Set(KeyCode.Keypad7, 0x59);
    Set(KeyCode.Keypad8, 0x5B);
    Set(KeyCode.Keypad9, 0x5C);
    Set(KeyCode.KeypadPeriod, 0x41); // kVK_ANSI_KeypadDecimal
    Set(KeyCode.KeypadMultiply, 0x43);
    Set(KeyCode.KeypadPlus, 0x45);
    Set(KeyCode.Numlock, 0x47); // kVK_ANSI_KeypadClear: a key, not a lock, on a Mac keypad
    Set(KeyCode.KeypadDivide, 0x4B);
    Set(KeyCode.KeypadEnter, 0x4C);
    Set(KeyCode.KeypadMinus, 0x4E);
    Set(KeyCode.KeypadEquals, 0x51);
  }
}
