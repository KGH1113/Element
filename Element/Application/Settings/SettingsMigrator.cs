using System;
using System.Collections.Generic;
using Element.Configuration;
using Element.Configuration.Gameplay;
using Element.Configuration.Overlay;
using Element.Configuration.Profiles;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Domain.Overlay.Defaults;
using UnityEngine;

namespace Element.Application.Settings;

/// <summary>
/// Brings saved settings from any earlier version up to
/// <see cref="ElementSettings.CurrentSettingsVersion"/> and normalizes them.
/// Runs on the settings file once it is read and on a profile's values before
/// they are used. Each step runs once, decided by the version the values were
/// saved in.
/// </summary>
internal static class SettingsMigrator
{
  // The chatter window before version 8, measured from the key's release.
  private const int ReleaseChatterWindowMs = 20;

  public static void Migrate(ElementSettings settings)
  {
    int version = settings.SettingsVersion;
    // Only replace the previous default. After the first migration users can
    // deliberately choose that green again without a later load changing it.
    if (
      version < 1
      && string.Equals(settings.HighlightColor?.Trim().TrimStart('#'), "7CCE00", StringComparison.OrdinalIgnoreCase)
    )
      settings.HighlightColor = "#BA712B";
    settings.Gameplay ??= new();
    settings.Gameplay.Judgement ??= new();
    if (version < 2)
    {
      settings.Gameplay.Judgement.HidePerfect = settings.HidePerfectJudgmentText;
    }
    MigrateGameplay(settings.Gameplay);
    settings.Effects ??= new();
    settings.Effects.Normalize();
    settings.OverlayLayouts ??= new();
    settings.OverlayFont = OverlayFontKey.Normalize(settings.OverlayFont);
    MigrateLayouts(settings.OverlayLayouts, version);
    // Left Alt + Tab was the old default and also switches windows on Windows.
    // Move only that untouched default; a custom shortcut stays as chosen.
    if (
      version < 7
      && settings.SettingsShortcutKey == KeyCode.Tab
      && settings.SettingsShortcutModifier == KeyCode.LeftAlt
    )
    {
      settings.SettingsShortcutKey = ElementSettings.DefaultSettingsShortcutKey;
      settings.SettingsShortcutModifier = ElementSettings.DefaultSettingsShortcutModifier;
    }
    // The chatter window used to count from the key's release; it now counts
    // from the last press, as KeyboardChatterBlocker does. Only the untouched
    // old default moves to the new one.
    if (version < 8 && settings.Gameplay.Chatter.WindowMs == ReleaseChatterWindowMs)
      settings.Gameplay.Chatter.WindowMs = ChatterBlockerOptions.DefaultWindowMs;
    // Animation became a switch on each value; the combos that always grew keep growing.
    if (version < 9)
      OverlayElementMigration.AnimateCombos(settings.OverlayLayouts);
    // A color that followed a value is a color with cases now, one per stop.
    if (version < 10)
      OverlayElementMigration.ConvertValueColors(settings.OverlayLayouts);
    // Growing on change is a storage and a size now; the values that grew keep growing.
    if (version < 12)
      OverlayElementMigration.ConvertAnimations(settings.OverlayLayouts);
    settings.OverlayStorages ??= new();
    OverlayElementMigration.CollectStorages(settings.OverlayLayouts, settings.OverlayStorages);
    // Element no longer saves a name it made up, and the storages it made for animation watch their values again.
    if (version < 16)
      OverlayElementMigration.UpgradeAnimationStorages(settings.OverlayStorages);
    // Element draws its own key viewers now. New players and players from
    // before start with the default viewers; viewers already there stay.
    settings.KeyViewers ??= new();
    settings.KeyViewers.Tabs ??= new();
    settings.KeyViewers.Notes ??= new();
    if (version < 13 && settings.KeyViewers.Tabs.Count == 0)
      settings.KeyViewers.Tabs.AddRange(KeyViewerFirstRun.Tabs());
    // A graph is a box of its own now: a stat that carried one is split in two, and the
    // untouched stock hand viewers gain their graph box once.
    KeyViewerGraphUpgrade.Run(settings.KeyViewers, version);
    KeyViewerScale.RememberMatching(settings.OverlayLayouts);
    settings.Profiles ??= new();
    // Stored profiles hold their own viewers; the old switch is only ever read, so each is split
    // now, before the settings are saved without it.
    foreach (ElementProfile profile in settings.Profiles)
    {
      if (profile?.Content == null)
        continue;
      if (profile.Content.SettingsVersion < 16)
        UpgradeAnimationStorages(profile.Content);
      if (profile.Content.KeyViewers != null)
      {
        KeyViewerGraphUpgrade.Run(profile.Content.KeyViewers, profile.Content.SettingsVersion);
        KeyViewerScale.RememberMatching(profile.Content.OverlayLayouts);
      }
    }
    // Element's own first profile used to be saved under the language of the moment.
    if (version < 16)
      UnnameDefaultProfile(settings.Profiles);
    settings.SettingsVersion = Math.Max(version, ElementSettings.CurrentSettingsVersion);
  }

  // Saved data from before 16, not texts: the names Element gave the first profile.
  private const string SavedKoreanDefaultName = "기본",
    SavedEnglishDefaultName = "Default";

  private static void UnnameDefaultProfile(List<ElementProfile> profiles)
  {
    ElementProfile made = profiles.Find(profile => profile?.Name is SavedKoreanDefaultName or SavedEnglishDefaultName);
    if (made != null)
      made.Name = "";
  }

  /// <summary>Normalizes gameplay tweaks and runs their own versioned steps.</summary>
  public static void MigrateGameplay(GameplayTweaksSettings gameplay)
  {
    gameplay.Normalize();
    MigrateJudgement(gameplay.Judgement);
  }

  /// <summary>
  /// Before version 1, Perfect −, X-Perfect and Perfect + shared HidePerfect.
  /// X-Perfect keeps that visibility on upgrade, then the two vary separately.
  /// </summary>
  public static void MigrateJudgement(JudgementVisualOptions judgement)
  {
    if (judgement.Version >= 1)
      return;
    judgement.HideXPerfect = judgement.HidePerfect;
    judgement.Version = 1;
  }

  // Stored values may still keep their storages inside the elements.
  private static void UpgradeAnimationStorages(ProfileContent content)
  {
    OverlayElementMigration.UpgradeAnimationStorages(content.OverlayStorages);
    if (content.OverlayLayouts != null)
      foreach (OverlayLayoutSettings layout in content.OverlayLayouts)
        OverlayElementMigration.UpgradeAnimationStorages(layout?.Storages);
  }

  private static void MigrateLayouts(List<OverlayLayoutSettings> layouts, int version)
  {
    // Presets from before 1.1 become texts already in the current form; texts
    // saved by 1.1.0 are rewritten for split values and units.
    if (version < 3)
      OverlayElementMigration.Migrate(layouts);
    else if (version < 4)
      OverlayElementMigration.MigrateFormulas(layouts);
    // Built-ins added by an update, such as the progress bar, arrive once;
    // deleting one afterwards keeps it gone.
    if (version < 6)
    {
      OverlayElementMigration.UpgradeProgressBar(layouts);
      OverlayElementDefaults.AddMissing(layouts);
    }
    // The list became the drawing order, back to front. Older layouts keep
    // drawing as they did (shapes, other mods' elements, texts, key viewers),
    // and the progress bar and the combo start as groups.
    if (version < 11)
    {
      LayoutLayers.SortByLegacyLayer(layouts);
      OverlayElementDefaults.GroupBuiltIns(layouts);
    }
    // The game's own HUD pieces each keep an entry at the back, so any layout,
    // a profile's or an imported one too, can move and hide them.
    GameParts.Sync(layouts);
  }
}
