using System;
using System.Collections.Generic;
using SkyHook;
using UnityEngine;

namespace MacBackslashFix;

internal static class BackslashHold
{
  // macOS virtual key positions (Events.h), distinct from SkyHook's USB HID usages.
  private const ushort AnsiBackslash = 0x2A;
  private const ushort IsoSection = 0x0A;
  private const ushort JisYen = 0x5D;

  internal static void RestoreMissing(List<AnyKeyCode> accepted, List<AnyKeyCode> held, Func<ushort, bool> isDown)
  {
    foreach (AnyKeyCode original in accepted)
    {
      int position = Position(original.value);
      if (position >= 0 && !AlreadyHeld(original.value, held) && isDown((ushort)position))
        held.Add(original);
    }
  }

  private static int Position(object key)
  {
    if (key is KeyCode.Backslash or KeyCode.Pipe)
      return AnsiBackslash;

    if (key is not AsyncKeyCode code || code.label is not (KeyLabel.BackSlash or KeyLabel.Unknown))
      return -1;

    return code.key switch
    {
      0x31 or 0x32 => AnsiBackslash,
      0x64 => IsoSection,
      0x89 => JisYen,
      ushort.MaxValue when code.label == KeyLabel.BackSlash => AnsiBackslash,
      _ => -1,
    };
  }

  // Match the game's comparison for each input mode without boxing a key every frame.
  private static bool AlreadyHeld(object original, List<AnyKeyCode> held)
  {
    foreach (AnyKeyCode candidate in held)
    {
      if (original is AsyncKeyCode asyncKey && candidate.value is AsyncKeyCode other && asyncKey == other)
        return true;
      if (original is KeyCode key && candidate.value is KeyCode otherKey && key == otherKey)
        return true;
    }
    return false;
  }
}
