using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Threading;
using HarmonyLib;
using SkyHook;
using UnityEngine;
using UnityModManagerNet;

namespace MacBackslashFix.Tests;

internal static class Program
{
  private static int _checks;
  private static bool _down;

  private static void Main()
  {
    AnyKeyCode backslash = Async(0x31);
    foreach (
      var (key, position) in new (AnyKeyCode, ushort)[]
      {
        (backslash, 0x2A),
        (Async(0x64), 0x0A),
        (Async(0x32, KeyLabel.Unknown), 0x2A),
        (Async(0x89, KeyLabel.Unknown), 0x5D),
        (new AnyKeyCode(new AsyncKeyCode(KeyLabel.BackSlash)), 0x2A),
        (new AnyKeyCode(KeyCode.Backslash), 0x2A),
        (new AnyKeyCode(KeyCode.Pipe), 0x2A),
      }
    )
      CheckHold(key, position);

    var others = new List<AnyKeyCode>
    {
      new AnyKeyCode(null),
      new AnyKeyCode(KeyCode.BackQuote),
      new AnyKeyCode(KeyCode.Slash),
      Async(0x32, KeyLabel.A),
      Async(0x35, KeyLabel.Unknown),
      Async(0x89, KeyLabel.A),
      Async(0x04, KeyLabel.A),
      Async(0x38, KeyLabel.Unknown),
    };
    var held = new List<AnyKeyCode>();
    BackslashHold.RestoreMissing(others, held, UnexpectedRead);
    Check(held.Count == 0, "unrelated keys");
    BackslashHold.RestoreMissing(new List<AnyKeyCode>(), held, UnexpectedRead);
    Check(held.Count == 0, "no accepted input");

    var chord = new List<AnyKeyCode> { backslash, Async(0x04, KeyLabel.A) };
    BackslashHold.RestoreMissing(chord, held, key => key == 0x2A);
    Check(held.Count == 1 && ReferenceEquals(held[0].value, backslash.value), "other key in chord released");
    Check(chord.Count == 2, "accepted chord unchanged");
    held[0] = Async(0x64);
    BackslashHold.RestoreMissing(chord, held, UnexpectedRead);
    Check(held.Count == 1, "existing SkyHook alias");
    CheckPatch();
    Console.WriteLine($"Mac Backslash Fix: {_checks} checks passed");
  }

  private static void CheckHold(AnyKeyCode key, ushort position)
  {
    var accepted = new List<AnyKeyCode> { key };
    var held = new List<AnyKeyCode> { key };
    BackslashHold.RestoreMissing(accepted, held, UnexpectedRead);
    Check(held.Count == 1, "already held");
    Func<ushort, bool> down = physical => physical == position;
    held.Clear();
    BackslashHold.RestoreMissing(accepted, held, down);
    long start = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 300; i++)
    {
      held.Clear();
      BackslashHold.RestoreMissing(accepted, held, down);
      Check(held.Count == 1 && ReferenceEquals(held[0].value, key.value), "missing hold");
    }
    Check(GC.GetAllocatedBytesForCurrentThread() == start, "no per-frame allocations during recovery");
    held.Clear();
    BackslashHold.RestoreMissing(accepted, held, _ => false);
    Check(held.Count == 0, "release without a grace period");
  }

  private static void CheckPatch()
  {
    // Resolve CoreGraphics on the host. No key state is recorded by this check.
    var read = AccessTools.Method(typeof(MacKeyState), "CGEventSourceKeyState");
    Check(read.Invoke(null, new object[] { 1, (ushort)0x2A }) is bool, "native macOS key state");

    // Use the installed game's async keyboard without a live pause menu or saved preferences.
    var keyboard = new Harmony("MacBackslashFix.Tests");
    keyboard.Patch(
      AccessTools.PropertyGetter(typeof(RDInput), nameof(RDInput.useKeyLimiter)),
      prefix: new HarmonyMethod(typeof(Program), nameof(NoLimiter))
    );
    AccessTools
      .Field(typeof(KeysSetting), "_asyncKeysCache")
      .SetValue(Persistence.keyLimiterKeys, new HashSet<ushort>());
    // No scene update loop runs in batch mode. Do not start the game's warning timer.
    using var warningLoop = new CancellationTokenSource();
    AccessTools
      .Field(typeof(RDInputType_AsyncKeyboard), "_warnDecayCancellationTokenSource")
      .SetValue(null, warningLoop);
    RDInput.inputs = new List<RDInputType>
    {
      new RDInputType_AsyncKeyboard(ControllerType.KeyboardFull) { isActive = true },
    };
    var player = (scrPlayer)FormatterServices.GetUninitializedObject(typeof(scrPlayer));
    AnyKeyCode backslash = Async(0x31);
    player.holdKeys = new List<AnyKeyCode> { backslash };
    AsyncInputManager.keyMask.Add((AsyncKeyCode)backslash.value);
    Check(!player.ValidInputWasReleased() && player.holding, "unmodified async hold");
    AsyncInputManager.keyMask.Clear();
    Check(player.ValidInputWasReleased() && !player.holding, "reproduce a dropped async hold");
    keyboard.Patch(
      AccessTools.Method(typeof(MacKeyState), nameof(MacKeyState.IsDown)),
      prefix: new HarmonyMethod(typeof(Program), nameof(ReadTestKey))
    );
    var assembly = typeof(HoldPatch).Assembly;
    string path = Path.GetDirectoryName(assembly.Location);
    var info = JsonUtility.FromJson<UnityModManager.ModInfo>(File.ReadAllText(Path.Combine(path, "Info.json")));
    Check(
      info.Id == assembly.GetName().Name && info.AssemblyName == Path.GetFileName(assembly.Location),
      "UMM identity"
    );
    Check(
      info.EntryMethod == typeof(MacBackslashFix.Main).FullName + "." + nameof(MacBackslashFix.Main.Load),
      "UMM entry point"
    );
    var entry = new UnityModManager.ModEntry(info, path);
    var method = AccessTools.Method(typeof(scrPlayer), nameof(scrPlayer.ValidInputWasReleased));
    Check(MacBackslashFix.Main.Load(entry), "UMM load");
    Check(Harmony.GetPatchInfo(method).Owners.Contains(info.Id), "patched installed scrPlayer");
    player.holdKeys.Add(backslash);
    AsyncInputManager.keyMask.Add((AsyncKeyCode)backslash.value);
    Check(!player.ValidInputWasReleased() && player.holding, "game still reports the async hold");
    AsyncInputManager.keyMask.Clear();
    _down = true;
    Check(!player.ValidInputWasReleased() && player.holding, "retain a dropped async hold");
    Check(AsyncInputManager.keyMask.Count == 0 && AsyncInputManager.keyDownMask.Count == 0, "game masks unchanged");
    player.holdKeys.Add(Async(0x04, KeyLabel.A));
    Check(player.ValidInputWasReleased() && player.holdKeys.Count == 1, "other key in chord released");
    _down = false;
    Check(player.ValidInputWasReleased() && !player.holding, "physical release");
    Check(!player.ValidInputWasReleased(), "no duplicate release");
    Check(entry.OnToggle(entry, false), "UMM disable");
    _down = true;
    player.holdKeys.Add(backslash);
    Check(player.ValidInputWasReleased(), "original behavior when disabled");
    Check(entry.OnToggle(entry, true) && entry.OnToggle(entry, true), "UMM re-enable");
    Check(entry.OnUnload(entry), "UMM unload");
    Check(Harmony.GetPatchInfo(method)?.Owners.Contains(info.Id) != true, "unpatched scrPlayer");
    keyboard.UnpatchAll(keyboard.Id);
  }

  private static bool NoLimiter() => false;

  private static bool ReadTestKey(ushort virtualKey, ref bool __result)
  {
    __result = _down && virtualKey == 0x2A;
    return false;
  }

  private static AnyKeyCode Async(ushort usage, KeyLabel label = KeyLabel.BackSlash) =>
    new AnyKeyCode(new AsyncKeyCode(usage, label));

  private static bool UnexpectedRead(ushort key) => throw new Exception($"Unexpected physical key read: {key}");

  private static void Check(bool condition, string name)
  {
    if (!condition)
      throw new Exception("Failed: " + name);
    _checks++;
  }
}
