using System;
using System.IO;
using System.Text;
using System.Xml.Serialization;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Configuration;

/// <summary>
/// Element's key viewers are saved settings: they come back whole from the
/// settings file, copies stand alone, any change is noticed, and a profile
/// switch fills the lists in place.
/// </summary>
internal static class KeyViewerSettingsTests
{
  [Suite("key viewers save, copy, compare and switch with profiles")]
  public static void Run()
  {
    SettingsFileKeepsEverything();
    CopiesStandAlone();
    ChangesAreNoticed();
    ProfileSwitchFillsInPlace();
    OverlayElementNamesItsViewer();
  }

  private static void SettingsFileKeepsEverything()
  {
    ElementSettings settings = new() { KeyViewers = Full() };
    ElementSettings read = RoundTrip(settings);
    Check(read.KeyViewers.SameAs(settings.KeyViewers), "a settings file brings the key viewers back whole");
    Check(read.KeyViewers.Tabs.Count == settings.KeyViewers.Tabs.Count, "no viewer is doubled or lost on reading");
    KeyViewerKey key = read.KeyViewers.Tabs[0].Keys[0];
    Check(key.Binding == "LEFT CTRL+J" && key.Ghost.Binding == "W", "keys and ghost keys keep their bindings");
    Check(key.Style.IdleBackground == new Color(.1f, .2f, .3f, .4f), "colors keep every channel");
    Check(
      key.Note.OpacityTop == 30 && key.Note.GlowOpacityTop == KeyViewerNoteStyle.SameOpacity,
      "unset opacities stay unset"
    );

    // A file saved before key viewers reads with none; the migration fills them.
    ElementSettings empty = RoundTrip(new ElementSettings());
    Check(
      empty.KeyViewers != null && empty.KeyViewers.Tabs.Count == 0,
      "a file without key viewers reads with an empty list"
    );
  }

  private static void CopiesStandAlone()
  {
    KeyViewerSettings original = Full();
    KeyViewerSettings copy = original.Clone();
    Check(copy.SameAs(original) && original.SameAs(copy), "a copy is the same");
    copy.Tabs[0].Keys[0].Ghost.Style.FontSize = 99;
    copy.Tabs[0].Stats[0].Counter.CurveY1 = 2;
    copy.Tabs[0].Notes.Speed = 1000;
    copy.Tabs.Add(new KeyViewerTab { Id = "more" });
    Check(original.Tabs[0].Keys[0].Ghost.Style.FontSize != 99, "a copy's ghost style is its own");
    Check(original.Tabs[0].Stats[0].Counter.CurveY1 != 2, "a copy's stat is its own");
    Check(original.Tabs[0].Notes.Speed != 1000 && original.Tabs.Count == 2, "a copy's notes and list are its own");
  }

  private static void ChangesAreNoticed()
  {
    KeyViewerSettings original = Full();
    Action<KeyViewerSettings>[] changes =
    {
      s => s.Padding = 1,
      s => s.Notes.KeyDisplayDelayMs = 7,
      s => s.Tabs[0].Name = "x",
      s => s.Tabs[0].Limb = KeyViewerLimb.Foot,
      s => s.Tabs[0].OwnNotes = !s.Tabs[0].OwnNotes,
      s => s.Tabs[0].Keys[0].X += 1,
      s => s.Tabs[0].Keys[0].Hidden = !s.Tabs[0].Keys[0].Hidden,
      s => s.Tabs[0].Keys[0].Style.ActiveText = Color.red,
      s => s.Tabs[0].Keys[0].Style.Font = OverlayFontKey.Create("Other", "Bold"),
      s => s.Tabs[0].Keys[0].Style.IdleImageFit = OverlayImageFit.Stretch,
      s => s.Tabs[0].Keys[0].Note.GlowGradientBottom = Color.red,
      s => s.Tabs[0].Keys[0].Note.BorderSide = KeyViewerNoteBorderSide.Horizontal,
      s => s.Tabs[0].Keys[0].Counter.Arrangement = KeyViewerCounterArrangement.Center,
      s => s.Tabs[0].Keys[0].Counter.AnimationDurationMs = 1,
      s => s.Tabs[0].Keys[0].Ghost.Enabled = !s.Tabs[0].Keys[0].Ghost.Enabled,
      s => s.Tabs[0].Keys[0].Ghost.Note.Opacity = 3,
      s => s.Tabs[0].Stats[0].Kind = KeyViewerStatKind.Kps,
      s => s.Tabs[0].Stats[0].Label = "other",
      s => s.Tabs[0].Stats[0].Visual.Kind = KeyViewerVisualKind.Image,
      s => s.Tabs[0].Stats[0].Visual.Sensitivity = 3,
      s => s.Tabs[0].Stats[0].Visual.AxisId = "wheel",
      s => s.Tabs[0].Stats[0].Visual.Reverse = false,
      s => s.Tabs[0].Keys.RemoveAt(1),
    };
    for (int i = 0; i < changes.Length; i++)
    {
      KeyViewerSettings changed = original.Clone();
      changes[i](changed);
      Check(!changed.SameAs(original), "change " + i + " is noticed");
    }
  }

  // Profiles copy the incoming values into the objects the mod already holds.
  private static void ProfileSwitchFillsInPlace()
  {
    ElementSettings live = new() { KeyViewers = KeyViewerFirstRun.Settings() };
    KeyViewerSettings held = live.KeyViewers;
    var heldTabs = held.Tabs;
    KeyViewerNoteSettings heldNotes = held.Notes;
    ElementSettings incoming = new() { KeyViewers = Full() };
    SettingsCopy.Into(live, incoming);
    Check(
      ReferenceEquals(live.KeyViewers, held) && ReferenceEquals(held.Tabs, heldTabs),
      "the viewers and their list stay the same objects"
    );
    Check(ReferenceEquals(held.Notes, heldNotes), "the shared note settings stay the same object");
    Check(held.SameAs(incoming.KeyViewers), "a profile switch brings the incoming viewers");
  }

  private static void OverlayElementNamesItsViewer()
  {
    OverlayLayoutSettings layout = new()
    {
      Id = "kv",
      TemplateId = OverlayElementKinds.KeyViewer,
      KeyViewer = new OverlayKeyViewerSettings { TabId = "hand-16k" },
    };
    OverlayLayoutSettings copy = layout.Clone();
    Check(
      copy.SameAs(layout) && copy.KeyViewer != layout.KeyViewer,
      "a copied element shows the same viewer with its own settings"
    );
    copy.KeyViewer.TabId = "hand-4k";
    Check(!copy.SameAs(layout), "showing another viewer is a change");
    ElementSettings settings = new();
    settings.OverlayLayouts.Add(layout);
    Check(RoundTrip(settings).OverlayLayouts[0].KeyViewer.TabId == "hand-16k", "the element's viewer is saved");
  }

  /// <summary>Every kind of part set away from its default.</summary>
  public static KeyViewerSettings Full()
  {
    KeyViewerSettings settings = KeyViewerFirstRun.Settings();
    settings.Tabs.RemoveRange(1, settings.Tabs.Count - 2);
    settings.Padding = 12;
    settings.Notes.Reverse = true;
    KeyViewerTab tab = settings.Tabs[0];
    tab.OwnNotes = true;
    tab.Notes.Speed = 700;
    KeyViewerKey key = tab.Keys[0];
    key.Binding = "LEFT CTRL+J";
    key.DisplayText = "Ctrl";
    key.LayerName = "Left hand";
    key.Rotation = -30;
    key.Hidden = true;
    key.LimiterExcluded = true;
    key.Style.IdleBackground = new Color(.1f, .2f, .3f, .4f);
    key.Style.Font = OverlayFontKey.Create("Pretendard", "Bold");
    key.Style.IdleImage = "idle.png";
    key.Style.ActiveImageFit = OverlayImageFit.Fit;
    key.Style.IdleTransparent = true;
    key.Note.Gradient = true;
    key.Note.GradientBottom = Color.blue;
    key.Note.OpacityTop = 30;
    key.Note.BorderSide = KeyViewerNoteBorderSide.Vertical;
    key.Note.GlowGradient = true;
    key.Counter.Placement = KeyViewerCounterPlacement.Outside;
    key.Counter.Side = KeyViewerCounterSide.Left;
    key.Counter.Arrangement = KeyViewerCounterArrangement.Between;
    key.Counter.Animated = true;
    key.Ghost.Enabled = true;
    key.Ghost.Binding = "W";
    key.Ghost.DisplayText = "W!";
    tab.Stats.Insert(0, new KeyViewerStat { Id = "custom-knob" });
    tab.Stats[0].Kind = KeyViewerStatKind.Total;
    tab.Stats[0].Label = "ALL";
    tab.Stats[0].Visual = new KeyViewerVisual
    {
      Kind = KeyViewerVisualKind.Knob,
      AxisId = "controller-1",
      Sensitivity = 2,
      Reverse = true,
    };
    return settings;
  }

  private static ElementSettings RoundTrip(ElementSettings settings)
  {
    using MemoryStream stream = new();
    using (StreamWriter writer = new(stream, new UTF8Encoding(false), 1024, true))
      new XmlSerializer(typeof(ElementSettings)).Serialize(writer, settings);
    stream.Position = 0;
    return SettingsXml.Read<ElementSettings>(stream);
  }
}
