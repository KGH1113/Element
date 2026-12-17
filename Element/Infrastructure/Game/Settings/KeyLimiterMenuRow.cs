namespace Element.Infrastructure.Game.Settings;

/// <summary>
/// ADOFAI's pause menu names the mod supplying keys and says where to change
/// them. While those keys apply, the game's own key editor stays closed.
/// The row is the game's own object, so it is kept across the mod being turned off and on.
/// </summary>
internal static class KeyLimiterMenuRow
{
  private const string RowName = "keyLimiter";

  // The game builds its rows once per scene and doesn't redraw them on open,
  // so the row is kept to redraw it when Element's keys start or stop applying.
  // Unity reports both as null once their scene unloads.
  private static SettingsMenu _menu;
  private static PauseSettingButton _row;

  internal static bool IsRow(PauseSettingButton setting) => setting != null && setting.name == RowName;

  internal static void Track(SettingsMenu menu, PauseSettingButton row)
  {
    _menu = menu;
    _row = row;
  }

  /// <summary>Redraws the row, and its description when it's selected.</summary>
  /// <param name="viewerKeys">Whether Element's keys apply now.</param>
  internal static void Refresh(bool viewerKeys)
  {
    // Switching on after the menu was built: the first Refresh happened
    // without our hooks. Find the existing button just on that transition.
    if (viewerKeys && (_menu == null || _row == null))
      FindRow();
    if (_menu == null || _row == null)
      return;
    // Element took over mid-edit: the keys being edited wouldn't apply.
    if (viewerKeys && ReferenceEquals(_menu.selectedKeysSetting, Persistence.keyLimiterKeys))
      _menu.selectedKeysSetting = null;
    _menu.UpdateSetting(_row, SettingsMenu.Interaction.Refresh);
    // PauseSettingButton.SetFocus activates the arrows, even for a Keys row.
    // Only refresh the description on a visible, focused row: it can play a sound.
    if (
      _row.rightArrow != null
      && _row.rightArrow.gameObject.activeInHierarchy
      && _menu.isActiveAndEnabled
      && !_menu.editingKeys
    )
      _row.UpdateDescription();
  }

  private static void FindRow()
  {
    foreach (
      SettingsMenu menu in UnityEngine.Object.FindObjectsByType<SettingsMenu>(
        UnityEngine.FindObjectsInactive.Include,
        UnityEngine.FindObjectsSortMode.None
      )
    )
    {
      if (menu.settingsScrollRectContent == null)
        continue;
      var child = menu.settingsScrollRectContent.Find(RowName);
      if (child != null && child.TryGetComponent(out PauseSettingButton row))
      {
        Track(menu, row);
        return;
      }
    }
  }
}
