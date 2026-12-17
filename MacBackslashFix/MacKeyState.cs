using System;
using System.Runtime.InteropServices;

namespace MacBackslashFix;

internal static class MacKeyState
{
  private const int HidSystemState = 1;
  private static bool _unavailable;

  [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
  [return: MarshalAs(UnmanagedType.I1)]
  private static extern bool CGEventSourceKeyState(int stateId, ushort key);

  internal static bool IsDown(ushort virtualKey) =>
    !_unavailable && UnityEngine.Application.isFocused && Read(virtualKey);

  private static bool Read(ushort virtualKey)
  {
    try
    {
      return CGEventSourceKeyState(HidSystemState, virtualKey);
    }
    catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException)
    {
      _unavailable = true;
      UnityEngine.Debug.LogWarning("[Mac Backslash Fix] Cannot read macOS key state. Using the game's input.");
      return false;
    }
  }
}
