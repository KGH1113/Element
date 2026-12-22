using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Serialization;
using Element.Application.Profiles;
using Element.Application.Settings;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Configuration.Profiles;
using Element.Domain.KeyViewer;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.KeyViewer;

/// <summary>
/// Settings version 14: a graph is a box of its own. Stats that carried a graph are split
/// in two, the untouched stock hand viewers gain the stock graph, and it all happens once.
/// </summary>
internal static class KeyViewerGraphUpgradeTests
{
  [Suite("a stat that carried a graph is split into a stat and a graph box behind it, once")]
  public static void SplitsCombinedStats()
  {
    KeyViewerStat combined = Combined("kps");
    combined.Label = "Speed";
    combined.Kind = KeyViewerStatKind.KpsMax;
    combined.Rotation = 12;
    combined.Hidden = true;
    combined.LayerName = "Top";
    combined.Counter.FontSize = 33;
    combined.Style.IdleText = Color.cyan;
    combined.Style.IdleBackground = new Color(.2f, .4f, .6f, .8f);
    combined.Style.ActiveBackground = new Color(.6f, .4f, .2f, .5f);
    combined.Style.IdleBorder = Color.green;
    combined.Graph.Speed = 3000;
    combined.Graph.Bars = true;
    KeyViewerStat plain = new() { Id = "other", X = 5 };
    ElementSettings settings = Settings(13, new KeyViewerTab { Id = "hand", Stats = { plain, combined } });

    SettingsMigrator.Migrate(settings);
    KeyViewerTab tab = settings.KeyViewers.Tabs[0];
    Check(settings.SettingsVersion == ElementSettings.CurrentSettingsVersion, "the settings are current");
    Check(
      tab.Stats.Select(s => s.Id).SequenceEqual(new[] { "other", "kps-graph", "kps" }),
      "the graph lies just behind its stat"
    );
    KeyViewerStat graph = tab.Stats[1],
      stat = tab.Stats[2];
    Check(
      tab.Stats[0] == plain && plain.X == 5 && plain.Visual.Kind == KeyViewerVisualKind.Statistic,
      "other boxes stay"
    );

    Check(
      graph.Visual.Kind == KeyViewerVisualKind.Graph && graph.Kind == KeyViewerStatKind.KpsMax,
      "the graph box has its metric"
    );
    Check(
      graph.Graph.Speed == 3000 && graph.Graph.Bars && graph.Graph.Animated && !graph.Graph.LegacyCombined,
      "and its graph"
    );
    Check(
      graph.X == combined.X
        && graph.Y == combined.Y
        && graph.Width == combined.Width
        && graph.Height == combined.Height,
      "at the same place and size"
    );
    Check(graph.Rotation == 12 && graph.Hidden && graph.LayerName == "Top", "turned, hidden and layered the same");
    Check(!graph.Counter.Enabled && graph.Label.Length == 0, "the graph box shows no text");
    Check(
      KeyViewerCopy.Same(graph.Style.IdleBackground, new Color(.2f, .4f, .6f, .8f))
        && KeyViewerCopy.Same(graph.Style.ActiveBackground, new Color(.6f, .4f, .2f, .5f))
        && KeyViewerCopy.Same(graph.Style.IdleBorder, Color.green)
        && graph.Style.IdleImage.Length == 0,
      "the graph box owns the background and border"
    );

    Check(
      stat.Id == "kps" && stat.Label == "Speed" && stat.Kind == KeyViewerStatKind.KpsMax,
      "the stat keeps id, label and metric"
    );
    Check(stat.Counter.FontSize == 33 && KeyViewerCopy.Same(stat.Style.IdleText, Color.cyan), "and counter and text");
    Check(stat.Rotation == 12 && stat.Hidden, "and place and rotation");
    Check(
      stat.Style.IdleBackground.a == 0
        && stat.Style.ActiveBackground.a == 0
        && stat.Style.IdleBorder.a == 0
        && stat.Style.ActiveBorder.a == 0
        && stat.Style.IdleBackground.r == .2f,
      "the stat's box and border are clear, so the color shows once"
    );
    Check(
      stat.Visual.Kind == KeyViewerVisualKind.Statistic
        && stat.Graph.SameAs(new KeyViewerGraph())
        && !stat.Graph.LegacyCombined,
      "it is a plain stat"
    );

    string once = Xml(settings);
    SettingsMigrator.Migrate(settings);
    Check(Xml(settings) == once && tab.Stats.Count == 3, "migrating again changes nothing");
    settings.SettingsVersion = 13;
    SettingsMigrator.Migrate(settings);
    Check(tab.Stats.Count == 3, "and nothing is split twice");
    ElementSettings read = SettingsXml.Clone(settings);
    Check(read.KeyViewers.SameAs(settings.KeyViewers), "the split viewers survive a settings file");
  }

  [Suite("a split curve is painted above a custom picture and below the next item")]
  public static void PicturedGraph()
  {
    KeyViewerStat original = Combined("pictured");
    original.Style.IdleImage = "opaque.png";
    original.Style.ActiveImage = "pressed.png";
    original.Style.IdleBackground = Color.white;
    original.Style.IdleBorder = Color.red;
    original.Style.BorderWidth = 4;
    var tab = new KeyViewerTab
    {
      Id = "images",
      Stats =
      {
        original,
        new KeyViewerStat { Id = "next" },
      },
    };
    var settings = Settings(13, tab);
    SettingsMigrator.Migrate(settings);
    tab = SettingsXml.Clone(settings).KeyViewers.Tabs[0];
    Check(tab.Stats.Select(s => s.Id).SequenceEqual(new[] { "pictured", "pictured-graph", "next" }), "paint order");
    var picture = tab.Stats[0];
    var curve = tab.Stats[1];
    Check(
      picture.Style.IdleImage == "opaque.png" && picture.Style.ActiveImage == "pressed.png",
      "the stat keeps its image"
    );
    Check(
      KeyViewerCopy.Same(picture.Style.IdleBackground, Color.white)
        && KeyViewerCopy.Same(picture.Style.IdleBorder, Color.red),
      "the original frame remains"
    );
    Check(
      curve.Visual.Kind == KeyViewerVisualKind.Graph
        && curve.Style.IdleBackground.a == 0
        && curve.Style.IdleBorder.a == 0
        && curve.Style.IdleImage == ""
        && curve.Style.BorderWidth == 4,
      "only the inset curve lies above the image"
    );
  }

  [Suite("a split graph gets an id nothing else has, and an old file's switch is read from its XML")]
  public static void SplitIds()
  {
    KeyViewerStat combined = Combined("kps");
    KeyViewerTab tab = new()
    {
      Id = "hand",
      Stats =
      {
        new KeyViewerStat { Id = "kps-graph" },
        new KeyViewerStat { Id = "kps-graph2" },
        combined,
      },
      Keys = { new KeyViewerKey { Id = "kps-graph3" } },
    };
    SettingsMigrator.Migrate(Settings(13, tab));
    Check(
      tab.Stats[2].Id == "kps-graph4" && tab.Stats[3].Id == "kps",
      "the new id skips every taken one: " + tab.Stats[2].Id
    );
    Check(tab.Stats.Select(s => s.Id).Distinct().Count() == 4, "ids stay unique");

    // The way an older Element saved it.
    KeyViewerStat read = (KeyViewerStat)
      new XmlSerializer(typeof(KeyViewerStat)).Deserialize(
        new StringReader(
          "<KeyViewerStat><Id>old</Id><Graph><Enabled>true</Enabled><Speed>2000</Speed></Graph></KeyViewerStat>"
        )
      );
    KeyViewerTab saved = new() { Id = "hand", Stats = { read } };
    SettingsMigrator.Migrate(Settings(13, saved));
    Check(
      saved.Stats.Count == 2
        && saved.Stats[0].Visual.Kind == KeyViewerVisualKind.Graph
        && saved.Stats[0].Graph.Speed == 2000
        && saved.Stats[1].Id == "old",
      "a combined stat read from an old file is split"
    );

    KeyViewerStat off = (KeyViewerStat)
      new XmlSerializer(typeof(KeyViewerStat)).Deserialize(
        new StringReader(
          "<KeyViewerStat><Id>off</Id><Graph><Enabled>false</Enabled><Bars>true</Bars></Graph></KeyViewerStat>"
        )
      );
    KeyViewerTab quiet = new() { Id = "hand", Stats = { off } };
    SettingsMigrator.Migrate(Settings(13, quiet));
    Check(
      quiet.Stats.Count == 1 && quiet.Stats[0].Visual.Kind == KeyViewerVisualKind.Statistic,
      "a stat whose graph was off stays one box"
    );

    KeyViewerStat image = Combined("img");
    image.Visual.Kind = KeyViewerVisualKind.Image;
    KeyViewerTab pictures = new() { Id = "hand", Stats = { image } };
    SettingsMigrator.Migrate(Settings(13, pictures));
    Check(pictures.Stats.Count == 1 && !pictures.Stats[0].Graph.LegacyCombined, "an image is never split");
  }

  [Suite(
    "the untouched stock hand viewers gain the stock graph once; edited or graphed ones, and deleted graphs, stay"
  )]
  public static void AddsStockGraphs()
  {
    KeyViewerSettings stockNow = KeyViewerFirstRun.Settings();
    ElementSettings upgrade = Settings(13, WithoutGraphs(KeyViewerFirstRun.Settings()).Tabs.ToArray());
    string[] before = upgrade.KeyViewers.Tabs.Select(t => t.Id + ":" + t.Stats.Count).ToArray();
    SettingsMigrator.Migrate(upgrade);
    Check(upgrade.KeyViewers.SameAs(stockNow), "stock viewers come to exactly the new first-run viewers");
    Check(before.Take(5).All(b => b.EndsWith(":1")), "(they had only the KPS box)");
    string done = Xml(upgrade);
    SettingsMigrator.Migrate(upgrade);
    Check(Xml(upgrade) == done, "idempotent");

    // A graph the player deleted after the upgrade does not come back.
    KeyViewerTab twelveK = upgrade.KeyViewers.Tabs[1];
    twelveK.Stats.RemoveAll(s => s.Visual.Kind == KeyViewerVisualKind.Graph);
    upgrade.SettingsVersion = ElementSettings.CurrentSettingsVersion;
    SettingsMigrator.Migrate(upgrade);
    Check(twelveK.Stats.Count == 1, "a deleted graph stays deleted");

    // Full-width 16K strips keep their extra pixel. A moved key or a custom
    // extra box occupying the intended graph area must not be covered.
    KeyViewerSettings aligned = WithoutGraphs(KeyViewerFirstRun.Settings());
    KeyViewerStat full = aligned.Tabs[0].Stats[0];
    full.Width = 562;
    var savedStrip = full.Clone();
    savedStrip.KeysBelow = 0;
    aligned.Tabs[1].Keys[0].X = 706;
    aligned.Tabs[1].Keys[0].Y = 161;
    aligned.Tabs[2].Stats.Add(new KeyViewerStat { Id = "another" });
    aligned.Tabs[3].Name = "custom";
    var rotated = aligned.Tabs[4].Keys[0];
    rotated.X = 730;
    rotated.Y = 136;
    rotated.Width = 70;
    rotated.Height = 20;
    rotated.Rotation = 90;
    KeyViewerGraphUpgrade.Run(aligned, 13);
    Check(
      aligned.Tabs[0].Stats.Count == 2 && aligned.Tabs[0].Stats[1].SameAs(savedStrip),
      "an aligned KPS keeps its exact dimensions"
    );
    Check(
      aligned.Tabs[1].Stats.Count == 1
        && aligned.Tabs[2].Stats.Count == 2
        && aligned.Tabs[3].Stats.Count == 1
        && aligned.Tabs[4].Stats.Count == 1,
      "a graph never covers a custom layout, including the tip of a rotated key"
    );

    // Edited, graphed, renamed or deleted stock stats get nothing.
    KeyViewerSettings mine = WithoutGraphs(KeyViewerFirstRun.Settings());
    mine.Tabs[0].Stats[0].X += 3;
    mine.Tabs[1].Stats[0].Style.FontSize = 31;
    KeyViewerStat own = new() { Id = "mine" };
    own.Visual.Kind = KeyViewerVisualKind.Graph;
    mine.Tabs[2].Stats.Add(own);
    mine.Tabs[3].Stats.Clear();
    mine.Tabs[4].Id = "my-4k";
    mine.Tabs[4].Stats[0].Id = "my-4k-s0";
    mine.Tabs[4].Name = "Mine";
    ElementSettings edited = Settings(13, mine.Tabs.ToArray());
    int[] counts = mine.Tabs.Select(t => t.Stats.Count).ToArray();
    SettingsMigrator.Migrate(edited);
    Check(
      edited.KeyViewers.Tabs.Select(t => t.Stats.Count).SequenceEqual(counts),
      "edited, graphed, emptied and renamed viewers get no graph"
    );
    Check(edited.KeyViewers.Tabs[0].Stats[0].X == 263, "and nothing is moved");
    Check(edited.KeyViewers.Tabs.Skip(5).All(t => t.Stats.Count == 0), "foot viewers are left alone");

    // Viewers that were never the stock ones and viewers at the current version are left as they are.
    KeyViewerSettings stockCopy = WithoutGraphs(KeyViewerFirstRun.Settings());
    ElementSettings current = Settings(ElementSettings.CurrentSettingsVersion, stockCopy.Tabs.ToArray());
    SettingsMigrator.Migrate(current);
    Check(current.KeyViewers.Tabs.Take(5).All(t => t.Stats.Count == 1), "a current file never gains a graph");

    // A new player and a player with no viewers get the stock viewers once.
    ElementSettings fresh = new();
    SettingsMigrator.Migrate(fresh);
    Check(fresh.KeyViewers.SameAs(stockNow), "a new player starts with the graphs");
    ElementSettings from12 = new() { SettingsVersion = 12 };
    SettingsMigrator.Migrate(from12);
    Check(from12.KeyViewers.SameAs(stockNow), "version 12 settings with no viewers get them too");
  }

  [Suite("a saved profile from before gets the same upgrade when it is used")]
  public static void UpgradesProfiles()
  {
    ProfileContent content = new() { SettingsVersion = 13, KeyViewers = WithoutGraphs(KeyViewerFirstRun.Settings()) };
    content.KeyViewers.Tabs[3].Stats[0].Y += 1;
    ElementSettings settings = content.ToSettings();
    SettingsMigrator.Migrate(settings);
    Check(
      settings.SettingsVersion == ElementSettings.CurrentSettingsVersion,
      "the profile is brought to the current version"
    );
    Check(
      settings.KeyViewers.Tabs.Take(5).Select(t => t.Stats.Count).SequenceEqual(new[] { 2, 2, 2, 1, 2 }),
      "stock viewers gain a graph, the edited one does not"
    );

    // A profile file an older Element wrote: a stat whose graph was on, read from its XML.
    KeyViewerStat box = new() { Id = "kps" };
    box.Visual.Kind = KeyViewerVisualKind.Graph;
    box.Graph.Speed = 2000;
    ProfileContent written = new() { SettingsVersion = 13, KeyViewers = new KeyViewerSettings() };
    written.KeyViewers.Tabs.Add(new KeyViewerTab { Id = "mine", Stats = { box } });
    string file = Xml(written)
      .Replace("<Kind>Graph</Kind>", "<Kind>Statistic</Kind>")
      .Replace("<Graph>", "<Graph><Enabled>true</Enabled>");
    Check(file.Contains("<Graph><Enabled>true</Enabled>"), "the file says the graph is on");
    ProfileContent combined = (ProfileContent)
      new XmlSerializer(typeof(ProfileContent)).Deserialize(new StringReader(file));
    // A stored profile is split when the settings are migrated, before they are saved without the switch.
    ProfileContent stored = (ProfileContent)
      new XmlSerializer(typeof(ProfileContent)).Deserialize(new StringReader(file));
    ElementSettings holder = Settings(13);
    holder.Profiles.Add(new Element.Configuration.Profiles.ElementProfile { Name = "Other", Content = stored });
    SettingsMigrator.Migrate(holder);
    Check(
      stored.KeyViewers.Tabs[0].Stats.Count == 2 && stored.KeyViewers.Tabs[0].Stats[0].Graph.Speed == 2000,
      "a stored profile's combined stat is split with the settings"
    );

    // ToSettings copies through XML, which never writes the old switch, so a profile that is used or
    // imported is split before that copy (ProfileLibrary.Prepare and Import).
    KeyViewerGraphUpgrade.Run(combined.KeyViewers, combined.SettingsVersion);
    ElementSettings split = combined.ToSettings();
    SettingsMigrator.Migrate(split);
    Check(
      split.KeyViewers.Tabs[0].Stats.Count == 2
        && split.KeyViewers.Tabs[0].Stats[0].Visual.Kind == KeyViewerVisualKind.Graph
        && split.KeyViewers.Tabs[0].Stats[0].Graph.Speed == 2000,
      "a profile's combined stat is split"
    );
  }

  [Suite("an old profile file with a combined stat imports, switches and exports as two boxes through the library")]
  public static void ImportsOldProfileFiles()
  {
    KeyViewerStat old = new()
    {
      Id = "kps",
      Label = "Speed",
      Kind = KeyViewerStatKind.KpsMax,
      X = 40,
      Y = 50,
      Width = 200,
      Height = 70,
      Rotation = 8,
    };
    old.Visual.Kind = KeyViewerVisualKind.Graph;
    old.Graph.Speed = 2000;
    old.Graph.Bars = true;
    old.Style.IdleBackground = new Color(.2f, .4f, .6f, .8f);
    old.Style.IdleText = Color.cyan;
    old.Counter.FontSize = 33;
    ProfileContent content = new() { SettingsVersion = 13, KeyViewers = new KeyViewerSettings() };
    content.KeyViewers.Tabs.Add(
      new KeyViewerTab
      {
        Id = "mine",
        Name = "Mine",
        Stats = { old },
      }
    );

    // The way a version before graph boxes wrote it: the graph's switch on a plain stat.
    string text = FileText(new ProfileFile { Name = "Old", Content = content })
      .Replace("<Kind>Graph</Kind>", "<Kind>Statistic</Kind>")
      .Replace("<Graph>", "<Graph><Enabled>true</Enabled>");
    Check(
      text.Contains("<Graph><Enabled>true</Enabled>") && !text.Contains("<Kind>Graph</Kind>"),
      "the file is an old one"
    );
    ProfileFileResult read = ProfileFileCodec.Read(new MemoryStream(Encoding.UTF8.GetBytes(text)));
    Check(read.Ok, "the old file reads");

    ElementSettings live = Element.Tests.Application.Profiles.ProfileFixtures.Fresh();
    ProfileLibrary library = new(live, () => "Default");
    string home = library.Active.Id;
    ElementProfile imported = library.Import(read.File);
    Check(library.Active == imported, "the import is in use");
    KeyViewerTab tab = live.KeyViewers.Tabs.Single(t => t.Id == "mine");
    Check(
      tab.Stats.Select(s => s.Id).SequenceEqual(new[] { "kps-graph", "kps" }),
      "both boxes arrive, the graph behind"
    );
    KeyViewerStat graph = tab.Stats[0],
      stat = tab.Stats[1];
    Check(
      graph.Visual.Kind == KeyViewerVisualKind.Graph
        && graph.Kind == KeyViewerStatKind.KpsMax
        && graph.Graph.Speed == 2000
        && graph.Graph.Bars
        && graph.Rotation == 8
        && KeyViewerCopy.Same(graph.Style.IdleBackground, new Color(.2f, .4f, .6f, .8f)),
      "the graph box has the metric, the graph and the look"
    );
    Check(
      stat.Visual.Kind == KeyViewerVisualKind.Statistic
        && stat.Label == "Speed"
        && stat.Kind == KeyViewerStatKind.KpsMax
        && stat.Counter.FontSize == 33
        && KeyViewerCopy.Same(stat.Style.IdleText, Color.cyan)
        && stat.Style.IdleBackground.a == 0,
      "the stat keeps its metric, label, counter and text over a clear box"
    );

    // Switching away stores the split viewers; switching back brings the same ones, split once.
    string live1 = Xml(live.KeyViewers);
    Check(library.Switch(home), "the first profile comes back");
    Check(Count(imported.Content, "mine") == 2, "the stored profile holds both boxes");
    Check(library.Switch(imported.Id), "and the imported one again");
    Check(Xml(live.KeyViewers) == live1, "the same viewers come back, nothing split twice");

    // Exporting writes the new form, and importing that gives the same viewers.
    ProfileFile exported = library.Export(imported.Id, "9.9.9");
    string exportedText = FileText(exported);
    int graphAt = exportedText.IndexOf("<Graph>", System.StringComparison.Ordinal);
    Check(
      graphAt >= 0
        && !exportedText
          .Substring(graphAt, exportedText.IndexOf("</Graph>", graphAt, System.StringComparison.Ordinal) - graphAt)
          .Contains("Enabled")
        && exportedText.Contains("<Kind>Graph</Kind>"),
      "the export has a graph box and no old switch"
    );
    ProfileFileResult again = ProfileFileCodec.Read(new MemoryStream(Encoding.UTF8.GetBytes(exportedText)));
    Check(again.Ok, "the export reads");
    ElementSettings other = Element.Tests.Application.Profiles.ProfileFixtures.Fresh();
    ProfileLibrary otherLibrary = new(other, () => "Default");
    otherLibrary.Import(again.File);
    Check(other.KeyViewers.SameAs(live.KeyViewers), "importing the export gives the same viewers");
    Check(
      FileText(otherLibrary.Export(otherLibrary.Active.Id, "9.9.9")) == exportedText,
      "and exporting them again is stable"
    );
  }

  private static int Count(ProfileContent content, string tab) =>
    content.KeyViewers.Tabs.Single(t => t.Id == tab).Stats.Count;

  private static string FileText(ProfileFile file)
  {
    using MemoryStream stream = new();
    ProfileFileCodec.Write(stream, file);
    return Encoding.UTF8.GetString(stream.ToArray());
  }

  private static KeyViewerStat Combined(string id)
  {
    KeyViewerStat stat = new()
    {
      Id = id,
      X = 40,
      Y = 50,
      Width = 200,
      Height = 70,
    };
    stat.Graph.LegacyCombined = true;
    return stat;
  }

  private static ElementSettings Settings(int version, params KeyViewerTab[] tabs)
  {
    ElementSettings settings = new() { SettingsVersion = version };
    settings.KeyViewers.Tabs.AddRange(tabs);
    return settings;
  }

  // The stock viewers as version 13 made them: no graph boxes.
  private static KeyViewerSettings WithoutGraphs(KeyViewerSettings viewers)
  {
    foreach (KeyViewerTab tab in viewers.Tabs)
    {
      tab.Stats.RemoveAll(s => s.Visual.Kind == KeyViewerVisualKind.Graph);
      foreach (var stat in tab.Stats)
        stat.KeysBelow = -1;
    }
    return viewers;
  }

  private static string Xml(ElementSettings settings) => Xml((object)settings);

  private static string Xml(object value)
  {
    using StringWriter writer = new();
    new XmlSerializer(value.GetType()).Serialize(writer, value);
    return writer.ToString();
  }
}
