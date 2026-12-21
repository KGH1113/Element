using HarmonyLib;

namespace Element.Infrastructure.Game.Patches;

/// <summary>
/// Judgment text sync stays installed when the optional key limiter hooks come and go.
/// </summary>
internal static class SettingsMenuPatches
{
  [HarmonyPatch(typeof(SettingsMenu), nameof(SettingsMenu.UpdateSetting))]
  [PatchGroup(PatchGroupNames.JudgmentTextSync)]
  private static class UpdateSettingForJudgmentText
  {
    [HarmonyPostfix]
    private static void Postfix(SettingsMenu __instance, PauseSettingButton setting, SettingsMenu.Interaction action) =>
      GameHooks.HitTextHide?.OnMenuRow(__instance, setting, action);
  }
}
