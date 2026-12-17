using System;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityModManagerNet;

namespace MacBackslashFix;

public static class Main
{
  private static Harmony _harmony;

  public static bool Load(UnityModManager.ModEntry entry)
  {
    if (!RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
    {
      entry.Logger.Log("Mac Backslash Fix only runs on macOS.");
      return true;
    }

    entry.OnToggle = Toggle;
    entry.OnUnload = mod => Toggle(mod, false);
    return Toggle(entry, true);
  }

  private static bool Toggle(UnityModManager.ModEntry entry, bool enabled)
  {
    if (enabled == (_harmony != null))
      return true;

    try
    {
      if (enabled)
      {
        var harmony = new Harmony(entry.Info.Id);
        harmony.PatchAll(typeof(Main).Assembly);
        _harmony = harmony;
      }
      else
      {
        _harmony.UnpatchAll(_harmony.Id);
        _harmony = null;
      }
      return true;
    }
    catch (Exception error)
    {
      entry.Logger.Error(error.ToString());
      return false;
    }
  }
}
