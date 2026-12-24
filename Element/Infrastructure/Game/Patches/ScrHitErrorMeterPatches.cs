using HarmonyLib;

namespace Element.Infrastructure.Game.Patches;

/// <summary>scrHitErrorMeter: a meter laid out after its scene loaded, as OrbitRender's for a video.</summary>
internal static class ScrHitErrorMeterPatches
{
  [HarmonyPatch(typeof(scrHitErrorMeter), nameof(scrHitErrorMeter.UpdateLayout))]
  [PatchGroup(PatchGroupNames.Hud)]
  private static class UpdateLayout
  {
    [HarmonyPostfix]
    private static void Postfix(scrHitErrorMeter __instance) => GameHooks.Hud?.OnMeterLaidOut(__instance);
  }
}
