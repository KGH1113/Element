using Element.Infrastructure.Game.Input;
using Element.Infrastructure.Game.Settings;
using HarmonyLib;

namespace Element.Infrastructure.Game.Patches;

/// <summary>Owned for the lifetime of an applied set of keys. ElementNoteMod
/// builds this adapter too. Each assembly removes only its own hooks.</summary>
internal static class KeyLimiterPatches
{
  private static readonly Harmony Hooks = new(typeof(KeyLimiterPatches).Assembly.GetName().Name + ".KeyLimiter");
  private static GameKeyLimiter _owner;

  internal static void Enable(GameKeyLimiter owner)
  {
    if (_owner == owner)
      return;
    try
    {
      Hooks.CreateClassProcessor(typeof(UpdateSetting)).Patch();
      Hooks.CreateClassProcessor(typeof(GetDescriptionText)).Patch();
      _owner = owner;
    }
    catch
    {
      Hooks.UnpatchAll(Hooks.Id);
      throw;
    }
  }

  internal static void Disable(GameKeyLimiter owner)
  {
    if (_owner != owner)
      return;
    _owner = null;
    Hooks.UnpatchAll(Hooks.Id);
  }

  [HarmonyPatch(typeof(SettingsMenu), nameof(SettingsMenu.UpdateSetting))]
  [PatchGroup(PatchGroupNames.KeyLimiter)]
  private static class UpdateSetting
  {
    [HarmonyPrefix]
    private static bool Prefix(PauseSettingButton setting, SettingsMenu.Interaction action)
    {
      if (action != SettingsMenu.Interaction.Activate || _owner?.OwnsMenuRow(setting) != true)
        return true;
      setting.UpdateDescription();
      return false;
    }

    [HarmonyPostfix]
    private static void Postfix(SettingsMenu __instance, PauseSettingButton setting, SettingsMenu.Interaction action)
    {
      if (!KeyLimiterMenuRow.IsRow(setting))
        return;
      KeyLimiterMenuRow.Track(__instance, setting);
      if (action == SettingsMenu.Interaction.Refresh && _owner?.Active == true)
        setting.valueLabel.text = _owner.MenuLabel;
    }
  }

  // The game's "Press Enter to add/remove keys" doesn't hold while Element's keys apply.
  [HarmonyPatch(typeof(PauseSettingButton), nameof(PauseSettingButton.GetDescriptionText))]
  [PatchGroup(PatchGroupNames.KeyLimiter)]
  private static class GetDescriptionText
  {
    [HarmonyPrefix]
    private static bool Prefix(PauseSettingButton __instance, ref string __result)
    {
      GameKeyLimiter limiter = _owner;
      if (limiter == null || !limiter.OwnsMenuRow(__instance))
        return true;
      __result = limiter.MenuDescription;
      return false;
    }
  }
}
