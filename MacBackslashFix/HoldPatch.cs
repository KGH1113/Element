using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace MacBackslashFix;

[HarmonyPatch(typeof(scrPlayer), nameof(scrPlayer.ValidInputWasReleased))]
internal static class HoldPatch
{
  private static readonly Func<ushort, bool> PhysicalKeyDown = MacKeyState.IsDown;

  // Only the release check gets a corrected snapshot. Leave the global masks,
  // key limiter, press timestamps and other readers of RDInput untouched.
  private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
  {
    MethodInfo read = AccessTools.Method(typeof(RDInput), nameof(RDInput.GetMainHeldKeys));
    MethodInfo bridge = AccessTools.Method(typeof(HoldPatch), nameof(ReadHeldKeys));
    int matches = 0;
    foreach (CodeInstruction instruction in instructions)
    {
      if (!instruction.Calls(read))
      {
        yield return instruction;
        continue;
      }

      // The list is already on the stack. Keep any branches to the original call.
      matches++;
      yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(instruction);
      yield return new CodeInstruction(OpCodes.Call, bridge).MoveBlocksFrom(instruction);
    }

    if (matches != 1)
      throw new InvalidOperationException("Unexpected ADOFAI hold check. Could not locate a single held-key read.");
  }

  private static void ReadHeldKeys(List<AnyKeyCode> held, scrPlayer player)
  {
    RDInput.GetMainHeldKeys(held);
    if (player.holdKeys.Count > 0)
      BackslashHold.RestoreMissing(player.holdKeys, held, PhysicalKeyDown);
  }
}
