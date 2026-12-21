using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Element.Infrastructure.Game.Input;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.Game.Input;

/// <summary>
/// The Mac keyboard's held keys: Carbon virtual key codes for ordinary keys and IOLLEvent.h's per-side device
/// masks for the four modifiers, with the system's answers given so no Quartz call is made.
/// </summary>
internal static class MacViewerKeyStateTests
{
  private static bool Never(ushort code) => throw new InvalidOperationException("Quartz was asked for a key");

  private static ulong NoFlags() => throw new InvalidOperationException("Quartz was asked for flags");

  [Suite("number, letter, punctuation, function, arrow and keypad keys map to their Carbon codes")]
  public static void RepresentativeKeys()
  {
    Maps(KeyCode.A, 0x00);
    Maps(KeyCode.Z, 0x06);
    Maps(KeyCode.M, 0x2E);
    // The number row is not in order: 5 is before 6, and 7 before 8 and 9.
    Maps(KeyCode.Alpha1, 0x12);
    Maps(KeyCode.Alpha5, 0x17);
    Maps(KeyCode.Alpha6, 0x16);
    Maps(KeyCode.Alpha0, 0x1D);
    Maps(KeyCode.Minus, 0x1B);
    Maps(KeyCode.Equals, 0x18);
    Maps(KeyCode.Comma, 0x2B);
    Maps(KeyCode.Slash, 0x2C);
    Maps(KeyCode.Semicolon, 0x29);
    Maps(KeyCode.Backslash, 0x2A);
    Maps(KeyCode.Quote, 0x27);
    Maps(KeyCode.Space, 0x31);
    Maps(KeyCode.Return, 0x24);
    Maps(KeyCode.Escape, 0x35);
    Maps(KeyCode.Backspace, 0x33);
    Maps(KeyCode.Delete, 0x75);
    Maps(KeyCode.F1, 0x7A);
    Maps(KeyCode.F5, 0x60);
    Maps(KeyCode.F12, 0x6F);
    Maps(KeyCode.LeftArrow, 0x7B);
    Maps(KeyCode.RightArrow, 0x7C);
    Maps(KeyCode.DownArrow, 0x7D);
    Maps(KeyCode.UpArrow, 0x7E);
    Maps(KeyCode.Keypad0, 0x52);
    Maps(KeyCode.Keypad7, 0x59);
    Maps(KeyCode.Keypad8, 0x5B);
    Maps(KeyCode.KeypadEnter, 0x4C);
    Maps(KeyCode.KeypadPlus, 0x45);
  }

  [Suite("each side of Shift, Control, Option and Command is its own device flag, never the generic one")]
  public static void Modifiers()
  {
    // IOLLEvent.h: NX_DEVICEL/R{CTL,SHIFT,CMD,ALT}KEYMASK.
    var sides = new (KeyCode[] Keys, ulong Mask)[]
    {
      (new[] { KeyCode.LeftControl }, 0x0001),
      (new[] { KeyCode.LeftShift }, 0x0002),
      (new[] { KeyCode.RightShift }, 0x0004),
      (new[] { KeyCode.LeftCommand, KeyCode.LeftMeta, KeyCode.LeftApple, KeyCode.LeftWindows }, 0x0008),
      (new[] { KeyCode.RightCommand, KeyCode.RightMeta, KeyCode.RightApple, KeyCode.RightWindows }, 0x0010),
      (new[] { KeyCode.LeftAlt }, 0x0020),
      (new[] { KeyCode.RightAlt }, 0x0040),
      (new[] { KeyCode.RightControl }, 0x2000),
    };
    foreach (var (keys, mask) in sides)
    foreach (KeyCode key in keys)
    {
      Check(!MacViewerKeyState.TryMap(key, out _), key + " is read by flags, not by a key code");
      // Only its own side's flag says it is held.
      foreach (var other in sides)
      foreach (KeyCode otherKey in other.Keys)
      {
        Check(
          MacViewerKeyState.TryRead(otherKey, Never, () => mask, out bool held) && held == (other.Mask == mask),
          otherKey + " with only the flag of " + key
        );
      }
      Check(MacViewerKeyState.TryRead(key, Never, () => 0, out bool up) && !up, key + " up with no flags");
      // Every flag at once holds every side.
      Check(
        MacViewerKeyState.TryRead(key, Never, () => ulong.MaxValue, out bool all) && all,
        key + " held with all flags"
      );
    }

    // The generic flags, the lock and the other bits say nothing about a side.
    const ulong generic = 0x00020000 | 0x00040000 | 0x00080000 | 0x00100000 | 0x00010000 | 0x00000080;
    foreach (var (keys, _) in sides)
      Check(
        MacViewerKeyState.TryRead(keys[0], Never, () => generic, out bool held) && !held,
        keys[0] + " is not any generic flag"
      );
  }

  [Suite("keys that cannot be read honestly are left unanswered, not answered as up")]
  public static void Unavailable()
  {
    KeyCode[] left =
    {
      KeyCode.None,
      // A lock: its state is a toggle, not whether the key is down.
      KeyCode.CapsLock,
      // macOS swaps the backquote and section positions on some layouts.
      KeyCode.BackQuote,
      // The Mac reports these under F13 to F15's codes.
      KeyCode.Print,
      KeyCode.ScrollLock,
      KeyCode.Pause,
      KeyCode.Clear,
      KeyCode.Help,
      KeyCode.AltGr,
      KeyCode.Mouse0,
      KeyCode.Mouse4,
      KeyCode.Mouse6,
      KeyCode.JoystickButton0,
      KeyCode.Joystick8Button19,
      KeyCode.Hash,
      KeyCode.Colon,
      (KeyCode)(-1),
      (KeyCode)100000,
    };
    foreach (KeyCode key in left)
    {
      Check(!MacViewerKeyState.TryMap(key, out ushort code) && code == 0, key + " has no code");
      // Neither a key nor the flags are asked about it.
      Check(!MacViewerKeyState.TryRead(key, Never, NoFlags, out bool held) && !held, key + " is not answered");
    }
  }

  [Suite("a key's state is the system's answer for its own code only, among any number held")]
  public static void Reading()
  {
    var asked = new List<ushort>();
    Func<ushort, bool> onlyA = code =>
    {
      asked.Add(code);
      return code == 0x00;
    };
    Check(MacViewerKeyState.TryRead(KeyCode.A, onlyA, NoFlags, out bool held) && held, "A held");
    Check(MacViewerKeyState.TryRead(KeyCode.S, onlyA, NoFlags, out held) && !held, "S up");
    Sequence(new[] { "0", "1" }, asked.ConvertAll(code => code.ToString()).ToArray());

    // Ten keys at once: each answered by itself.
    KeyCode[] chord =
    {
      KeyCode.A,
      KeyCode.S,
      KeyCode.D,
      KeyCode.F,
      KeyCode.J,
      KeyCode.K,
      KeyCode.L,
      KeyCode.Semicolon,
      KeyCode.Space,
      KeyCode.Keypad5,
    };
    var down = new HashSet<ushort>();
    foreach (KeyCode key in chord)
    {
      MacViewerKeyState.TryMap(key, out ushort code);
      down.Add(code);
    }
    Equal(chord.Length, down.Count);
    foreach (KeyCode key in chord)
      Check(MacViewerKeyState.TryRead(key, down.Contains, NoFlags, out held) && held, key + " held among the others");
    Check(
      MacViewerKeyState.TryRead(KeyCode.G, down.Contains, NoFlags, out held) && !held,
      "and the one left out is up"
    );

    // Left Shift and Right Command together: each side separately.
    ulong flags = 0x0002 | 0x0010;
    Check(MacViewerKeyState.TryRead(KeyCode.LeftShift, Never, () => flags, out held) && held, "left shift");
    Check(MacViewerKeyState.TryRead(KeyCode.RightCommand, Never, () => flags, out held) && held, "right command");
    Check(
      MacViewerKeyState.TryRead(KeyCode.RightShift, Never, () => flags, out held) && !held,
      "right shift is another key"
    );
    Check(
      MacViewerKeyState.TryRead(KeyCode.LeftCommand, Never, () => flags, out held) && !held,
      "left command is another key"
    );
  }

  [Suite("outside macOS nothing is read and nothing native is called")]
  public static void OtherPlatforms()
  {
    if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
    {
      Check(MacViewerKeyState.Supported, "a Mac can be asked");
      // Keys left out are answered before Quartz is ever asked.
      Check(!MacViewerKeyState.TryRead(KeyCode.CapsLock, out bool lockHeld) && !lockHeld, "caps lock");
      Check(!MacViewerKeyState.TryRead(KeyCode.Mouse0, out lockHeld) && !lockHeld, "a mouse button");
      return;
    }
    Check(!MacViewerKeyState.Supported, "not a Mac");
    Check(!MacViewerKeyState.TryRead(KeyCode.A, out bool held) && !held, "A is unavailable");
    Check(!MacViewerKeyState.TryRead(KeyCode.LeftShift, out held) && !held, "a modifier is unavailable");
  }

  [Suite("on a Mac with Xcode's SDK, every code and mask is the one its headers give")]
  public static void AgainstTheSdk()
  {
    if (!RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
      return;
    string root = Sdk();
    if (root == null)
    {
      Console.WriteLine("  (macOS SDK headers not found: skipped)");
      return;
    }
    var codes = Constants(
      Path.Combine(
        root,
        "System/Library/Frameworks/Carbon.framework/Versions/A/Frameworks/HIToolbox.framework/Versions/A/Headers/Events.h"
      ),
      @"^\s*(kVK_\w+)\s*=\s*0x([0-9A-Fa-f]+)"
    );
    foreach (var (key, name) in Names())
    {
      Check(codes.TryGetValue(name, out int value), name + " is not in Events.h");
      Check(MacViewerKeyState.TryMap(key, out ushort code) && code == value, key + " is not " + name);
    }
    // Everything mapped is named here.
    var named = new HashSet<KeyCode>();
    foreach (var (key, _) in Names())
      named.Add(key);
    foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
      Check(!MacViewerKeyState.TryMap(key, out _) || named.Contains(key), key + " is mapped without a name");

    var masks = Constants(
      Path.Combine(root, "System/Library/Frameworks/IOKit.framework/Versions/A/Headers/hidsystem/IOLLEvent.h"),
      @"^\s*#define\s+(NX_DEVICE\w+KEYMASK)\s+0x([0-9A-Fa-f]+)"
    );
    var sides = new (KeyCode Key, string Name)[]
    {
      (KeyCode.LeftControl, "NX_DEVICELCTLKEYMASK"),
      (KeyCode.RightControl, "NX_DEVICERCTLKEYMASK"),
      (KeyCode.LeftShift, "NX_DEVICELSHIFTKEYMASK"),
      (KeyCode.RightShift, "NX_DEVICERSHIFTKEYMASK"),
      (KeyCode.LeftCommand, "NX_DEVICELCMDKEYMASK"),
      (KeyCode.RightCommand, "NX_DEVICERCMDKEYMASK"),
      (KeyCode.LeftAlt, "NX_DEVICELALTKEYMASK"),
      (KeyCode.RightAlt, "NX_DEVICERALTKEYMASK"),
    };
    foreach (var (key, name) in sides)
    {
      Check(masks.TryGetValue(name, out int mask), name + " is not in IOLLEvent.h");
      Check(
        MacViewerKeyState.TryRead(key, Never, () => (ulong)mask, out bool held) && held && !Held(key, ~(ulong)mask),
        key + " is not " + name
      );
    }
  }

  [Suite("mapping and reading a key allocates nothing")]
  public static void NoAllocation()
  {
    Func<ushort, bool> keys = static code => code == 0x00;
    Func<ulong> flags = static () => 0x0002;
    for (int i = 0; i < 1000; i++)
    {
      MacViewerKeyState.TryRead(KeyCode.A, keys, flags, out _);
      MacViewerKeyState.TryRead(KeyCode.LeftShift, keys, flags, out _);
      MacViewerKeyState.TryRead(KeyCode.CapsLock, out _);
    }
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 100000; i++)
    {
      MacViewerKeyState.TryMap((KeyCode)(i % 330), out _);
      MacViewerKeyState.TryRead((KeyCode)(i % 330), keys, flags, out _);
      MacViewerKeyState.TryRead(KeyCode.CapsLock, out _);
    }
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(allocated == 0, "allocated " + allocated + " bytes");
  }

  private static void Maps(KeyCode key, ushort expected)
  {
    Check(MacViewerKeyState.TryMap(key, out ushort code), key + " has a code");
    Check(code == expected, key + " is 0x" + code.ToString("X2") + ", not 0x" + expected.ToString("X2"));
    // And a key's own state is asked by that code, never the flags.
    Check(
      MacViewerKeyState.TryRead(key, c => c == expected, NoFlags, out bool held) && held,
      key + " asks for its code"
    );
  }

  private static bool Held(KeyCode key, ulong flags) =>
    MacViewerKeyState.TryRead(key, Never, () => flags, out bool held) && held;

  // Every key read by code and the Carbon constant that names it.
  private static IEnumerable<(KeyCode Key, string Name)> Names()
  {
    for (char letter = 'A'; letter <= 'Z'; letter++)
      yield return ((KeyCode)((int)KeyCode.A + letter - 'A'), "kVK_ANSI_" + letter);
    for (int digit = 0; digit <= 9; digit++)
    {
      yield return ((KeyCode)((int)KeyCode.Alpha0 + digit), "kVK_ANSI_" + digit);
      yield return ((KeyCode)((int)KeyCode.Keypad0 + digit), "kVK_ANSI_Keypad" + digit);
    }
    for (int number = 1; number <= 15; number++)
      yield return ((KeyCode)((int)KeyCode.F1 + number - 1), "kVK_F" + number);
    yield return (KeyCode.Equals, "kVK_ANSI_Equal");
    yield return (KeyCode.Minus, "kVK_ANSI_Minus");
    yield return (KeyCode.RightBracket, "kVK_ANSI_RightBracket");
    yield return (KeyCode.LeftBracket, "kVK_ANSI_LeftBracket");
    yield return (KeyCode.Quote, "kVK_ANSI_Quote");
    yield return (KeyCode.Semicolon, "kVK_ANSI_Semicolon");
    yield return (KeyCode.Backslash, "kVK_ANSI_Backslash");
    yield return (KeyCode.Comma, "kVK_ANSI_Comma");
    yield return (KeyCode.Slash, "kVK_ANSI_Slash");
    yield return (KeyCode.Period, "kVK_ANSI_Period");
    yield return (KeyCode.KeypadPeriod, "kVK_ANSI_KeypadDecimal");
    yield return (KeyCode.KeypadMultiply, "kVK_ANSI_KeypadMultiply");
    yield return (KeyCode.KeypadPlus, "kVK_ANSI_KeypadPlus");
    yield return (KeyCode.Numlock, "kVK_ANSI_KeypadClear");
    yield return (KeyCode.KeypadDivide, "kVK_ANSI_KeypadDivide");
    yield return (KeyCode.KeypadEnter, "kVK_ANSI_KeypadEnter");
    yield return (KeyCode.KeypadMinus, "kVK_ANSI_KeypadMinus");
    yield return (KeyCode.KeypadEquals, "kVK_ANSI_KeypadEquals");
    yield return (KeyCode.Return, "kVK_Return");
    yield return (KeyCode.Tab, "kVK_Tab");
    yield return (KeyCode.Space, "kVK_Space");
    yield return (KeyCode.Backspace, "kVK_Delete");
    yield return (KeyCode.Escape, "kVK_Escape");
    yield return (KeyCode.Menu, "kVK_ContextualMenu");
    yield return (KeyCode.Insert, "kVK_Help");
    yield return (KeyCode.Home, "kVK_Home");
    yield return (KeyCode.PageUp, "kVK_PageUp");
    yield return (KeyCode.Delete, "kVK_ForwardDelete");
    yield return (KeyCode.End, "kVK_End");
    yield return (KeyCode.PageDown, "kVK_PageDown");
    yield return (KeyCode.LeftArrow, "kVK_LeftArrow");
    yield return (KeyCode.RightArrow, "kVK_RightArrow");
    yield return (KeyCode.DownArrow, "kVK_DownArrow");
    yield return (KeyCode.UpArrow, "kVK_UpArrow");
  }

  private static Dictionary<string, int> Constants(string file, string pattern)
  {
    var values = new Dictionary<string, int>();
    foreach (Match match in Regex.Matches(File.ReadAllText(file), pattern, RegexOptions.Multiline))
      values[match.Groups[1].Value] = Convert.ToInt32(match.Groups[2].Value, 16);
    return values;
  }

  private static string Sdk()
  {
    const string Tools = "/Library/Developer/CommandLineTools/SDKs";
    List<string> roots = new()
    {
      "/Applications/Xcode.app/Contents/Developer/Platforms/MacOSX.platform/Developer/SDKs/MacOSX.sdk",
    };
    if (Directory.Exists(Tools))
      roots.AddRange(Directory.GetDirectories(Tools, "MacOSX*.sdk"));
    foreach (string root in roots)
      if (
        File.Exists(
          Path.Combine(root, "System/Library/Frameworks/IOKit.framework/Versions/A/Headers/hidsystem/IOLLEvent.h")
        )
      )
        return root;
    return null;
  }
}
