using System.IO;
using System.Text;
using System.Xml.Serialization;
using Element.Application.Settings;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Configuration.Profiles;
using Element.Domain.KeyViewer;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Application.Settings;

/// <summary>
/// Settings from version 12 gain the default key viewers once and keep
/// everything else; viewers a player already has, or deleted, stay as they are.
/// </summary>
internal static class KeyViewerMigrationTests
{
  [Suite("settings before Element's own key viewers gain the first viewers and keep the rest")]
  public static void Run()
  {
    NewPlayersStartWithFirstViewers();
    UpgradeKeepsEverythingElse();
    ViewersAlreadyThereStay();
    OldProfilesGainThemToo();
  }

  private static void NewPlayersStartWithFirstViewers()
  {
    ElementSettings fresh = new();
    SettingsMigrator.Migrate(fresh);
    Check(fresh.SettingsVersion == ElementSettings.CurrentSettingsVersion, "a new player's settings are current");
    Check(fresh.KeyViewers.SameAs(KeyViewerFirstRun.Settings()), "a new player starts with the default viewers");
  }

  private static void UpgradeKeepsEverythingElse()
  {
    ElementSettings settings = new();
    SettingsMigrator.Migrate(settings);
    settings.SettingsVersion = 12;
    settings.KeyViewers = new KeyViewerSettings();
    settings.HighlightColor = "#123456";
    settings.OverlayFont = OverlayFontKey.Create("Pretendard", "Bold");
    settings.Gameplay.Judgement.HidePerfect = false;
    settings.OverlayLayouts[0].OffsetX = 77;
    settings.OverlayLayouts.Add(
      new OverlayLayoutSettings { Id = "old-viewer", TemplateId = OverlayElementKinds.HandKeyViewer }
    );
    string before = Xml(settings);

    SettingsMigrator.Migrate(settings);
    Check(
      settings.SettingsVersion == ElementSettings.CurrentSettingsVersion,
      "the settings are brought to the current version"
    );
    Check(settings.KeyViewers.Tabs.Count == 10, "the ten first viewers arrive: " + settings.KeyViewers.Tabs.Count);
    Check(settings.KeyViewers.SameAs(KeyViewerFirstRun.Settings()), "they are the default viewers");

    settings.SettingsVersion = 12;
    settings.KeyViewers = new KeyViewerSettings();
    Check(Xml(settings) == before, "nothing else in the settings changes");

    SettingsMigrator.Migrate(settings);
    settings.KeyViewers.Tabs.Clear();
    SettingsMigrator.Migrate(settings);
    Check(settings.KeyViewers.Tabs.Count == 0, "viewers the player deleted stay deleted after the upgrade");
  }

  private static void ViewersAlreadyThereStay()
  {
    ElementSettings settings = new() { SettingsVersion = 12 };
    settings.KeyViewers.Tabs.Add(new KeyViewerTab { Id = "mine", Name = "Mine" });
    SettingsMigrator.Migrate(settings);
    Check(
      settings.KeyViewers.Tabs.Count == 1 && settings.KeyViewers.Tabs[0].Id == "mine",
      "viewers already there are kept alone"
    );

    ElementSettings broken = new() { SettingsVersion = 13, KeyViewers = null };
    SettingsMigrator.Migrate(broken);
    Check(broken.KeyViewers != null && broken.KeyViewers.Notes != null, "missing key viewer settings are made empty");
  }

  // A profile saved before carries no key viewers; using it gives the first ones.
  private static void OldProfilesGainThemToo()
  {
    ProfileContent content = new() { SettingsVersion = 12, KeyViewers = null };
    ElementSettings settings = content.ToSettings();
    SettingsMigrator.Migrate(settings);
    Check(settings.KeyViewers.SameAs(KeyViewerFirstRun.Settings()), "an old profile gains the first viewers when used");
  }

  private static string Xml(ElementSettings settings)
  {
    using MemoryStream stream = new();
    using (StreamWriter writer = new(stream, new UTF8Encoding(false), 1024, true))
      new XmlSerializer(typeof(ElementSettings)).Serialize(writer, settings);
    return Encoding.UTF8.GetString(stream.ToArray());
  }
}
