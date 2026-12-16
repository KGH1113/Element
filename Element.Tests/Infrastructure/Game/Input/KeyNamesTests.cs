using Element.Infrastructure.Game.Input;
using Element.Tests.Support;
using SkyHook;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.Game.Input;

/// <summary>The key names, read as Unity keys and native async key codes.</summary>
internal static class KeyNamesTests
{
  [Suite("normalizes DM Note names")]
  public static void NormalizeNames()
  {
    Equal("LEFTSHIFT", KeyNames.Normalize(" left shift "));
    Equal("GPA", KeyNames.Normalize("GP_A"));
  }

  [Suite("maps representative keyboard, mouse, and gamepad keys")]
  public static void MapsRepresentativeKeys()
  {
    MapsTo("A", KeyCode.A);
    MapsTo("LEFT SHIFT", KeyCode.LeftShift);
    MapsTo("25", KeyCode.RightControl);
    MapsTo("FORWARD SLASH", KeyCode.Slash);
    MapsTo("NUMPAD RETURN", KeyCode.KeypadEnter);
    MapsTo("MOUSE5", KeyCode.Mouse4);
    MapsTo("GP_A", KeyCode.JoystickButton0);
    MapsTo("GP_RIGHT", KeyCode.JoystickButton15);
  }

  [Suite("maps the Windows context menu key independently of Alt")]
  public static void MapsContextMenu()
  {
    foreach (string name in new[] { "CONTEXT MENU", "ContextMenu", "Menu", "APPS", "93" })
      MapsTo(name, KeyCode.Menu);
    Check(KeyNames.TryGetWindowsAsyncKey(KeyCode.Menu, out ushort key), "Menu must reach async input");
    Equal((ushort)0x5D, key);
    Check(!KeyNames.TryGetWindowsAsyncKey(KeyCode.LeftAlt, out _), "Alt must keep its SkyHook code");
    Check(!KeyNames.TryGetWindowsAsyncKey(KeyCode.RightAlt, out _), "AltGr must keep its SkyHook code");
  }

  [Suite("maps macOS modifier async keys")]
  public static void MapsMacModifierAsyncKeys()
  {
    MacModifierMapsTo(KeyCode.LeftControl, 0xE0);
    MacModifierMapsTo(KeyCode.LeftShift, 0xE1);
    MacModifierMapsTo(KeyCode.LeftAlt, 0xE2);
    MacModifierMapsTo(KeyCode.LeftMeta, 0xE3);
    MacModifierMapsTo(KeyCode.RightControl, 0xE4);
    MacModifierMapsTo(KeyCode.RightShift, 0xE5);
    MacModifierMapsTo(KeyCode.RightAlt, 0xE6);
    MacModifierMapsTo(KeyCode.RightMeta, 0xE7);
    Check(!KeyNames.TryGetMacAsyncKey(KeyCode.A, out _), "ordinary keys must not use the modifier fallback");
    MapsAsyncTo("LEFT SHIFT", KeyCode.LeftShift, 0xE1);
    MapsAsyncTo("RIGHT SHIFT", KeyCode.RightShift, 0xE5);
  }

  [Suite("maps Enter async keys")]
  public static void MapsEnterAsyncKeys()
  {
    MapsAsyncTo("RETURN", KeyCode.Return, 0x28);
    MapsAsyncTo("NUMPAD RETURN", KeyCode.KeypadEnter, 0x58);
  }

  [Suite("viewer bindings round trip through the recorded and live keyboard names")]
  public static void RoundTrips()
  {
    foreach (
      string name in new[]
      {
        "A",
        "0",
        "NUMPAD 0",
        "LEFT CTRL",
        "SQUARE BRACKET OPEN",
        "21",
        "25",
        "91",
        "92",
        "NUMPAD RETURN",
        "GP_A",
        "CONTEXT MENU",
      }
    )
    {
      Check(KeyNames.TryResolve(name, out ResolvedLimiterKey key), name);
      Equal(name, KeyNames.Binding(key.UnityKey));
    }
    Equal("QUOTE", KeyNames.Binding(KeyNames.FromHook(KeyLabel.Apostrophe, 0, false, false)));
    Equal("SEMICOLON", KeyNames.Binding(KeyNames.FromHook(KeyLabel.Semicolon, 0, false, false)));
    Equal("91", KeyNames.Binding(KeyNames.FromHook(KeyLabel.Super, 0x5B, true, false)));
    Equal("92", KeyNames.Binding(KeyNames.FromHook(KeyLabel.Super, 0x5C, true, false)));
    Equal(KeyCode.Menu, KeyNames.FromHook(KeyLabel.Unknown, 0x5D, true, false));
    foreach (ushort usage in new ushort[] { 0x31, 0x64, 0x32, 0x89 })
    {
      Equal(KeyCode.Backslash, KeyNames.FromHook(KeyLabel.Unknown, usage, false, true));
      Equal(KeyCode.Backslash, KeyNames.FromHook(KeyLabel.IgnoredInternal, usage, false, true));
    }
    Equal(KeyCode.Semicolon, KeyNames.FromHook(KeyLabel.Semicolon, 0x32, false, true));
    Equal(KeyCode.None, KeyNames.FromHook(KeyLabel.Unknown, 0x89, true, false));
    foreach (KeyCode key in new[] { KeyCode.LeftShift, KeyCode.RightMeta, KeyCode.Return, KeyCode.KeypadEnter })
    {
      Check(KeyNames.TryGetMacAsyncKey(key, out ushort usage), "missing HID usage");
      Equal(key, KeyNames.FromHook(KeyLabel.Unknown, usage, false, true));
    }
  }

  private static void MapsTo(string input, KeyCode expected)
  {
    Check(KeyNames.TryResolve(input, out ResolvedLimiterKey actual), input + " should map");
    Equal(expected, actual.UnityKey);
  }

  private static void MacModifierMapsTo(KeyCode key, ushort expected)
  {
    Check(KeyNames.TryGetMacAsyncKey(key, out ushort actual), key + " should have a macOS async fallback");
    Equal(expected, actual);
  }

  private static void MapsAsyncTo(string input, KeyCode expectedKey, ushort expectedAsyncKey)
  {
    Check(KeyNames.TryResolve(input, out ResolvedLimiterKey actual), input + " should map");
    Equal(expectedKey, actual.UnityKey);
    Check(actual.HasAsyncKey, input + " should have an async key");
    Equal(expectedAsyncKey, actual.AsyncKey);
  }
}
