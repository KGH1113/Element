using HarmonyLib;

namespace Element.Infrastructure.Game.Patches;

/// <summary>
/// HitMarginHelper: whether a judgment passes a tile. ADOFAI's own Limit Judgments is answered
/// here first; the mod's limit can only refuse more. The game asks once per press, and once per
/// judgment as a level starts, to work out the X-Accuracy still possible.
/// </summary>
internal static class HitMarginHelperPatches
{
  [HarmonyPatch(typeof(HitMarginHelper), nameof(HitMarginHelper.IsCounted))]
  [PatchGroup(PatchGroupNames.JudgementLimit)]
  private static class IsCounted
  {
    [HarmonyPostfix]
    private static void Postfix(HitMargin hitMargin, ref bool __result)
    {
      if (__result && GameHooks.JudgementLimit?.Refuses(hitMargin) == true)
        __result = false;
    }
  }
}
