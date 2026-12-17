using System;
using System.Collections.Generic;
using System.IO;
using Element.Application.KeyViewer;
using Element.Configuration.KeyViewer;
using Newtonsoft.Json.Linq;

namespace Element.Infrastructure.Storage.KeyViewer;

/// <summary>Save all and Save tab use the same maps, keyed by the original tab id.</summary>
internal static class NotePresetLayouts
{
  private static readonly string[] BuiltIn = { "4key", "5key", "6key", "8key" };

  public static KeyViewerPreset Convert(JObject root)
  {
    var preset = new KeyViewerPreset();
    var keys = root["keys"].ObjectOrNull();
    var positions = (root["keyPositions"] ?? root["positions"]).ObjectOrNull();
    var stats = root["statPositions"].ObjectOrNull();
    var graphs = root["graphPositions"].ObjectOrNull();
    var knobs = root["knobPositions"].ObjectOrNull();
    var sprites = root["spritePositions"].ObjectOrNull();
    if (positions == null && stats == null && graphs == null && knobs == null && sprites == null)
      return new() { Problem = KeyViewerPresetProblem.NotPreset };

    var ids = new HashSet<string>(StringComparer.Ordinal);
    var order = new List<string>();
    var metadata = new Dictionary<string, JObject>(StringComparer.Ordinal);
    foreach (var token in root["tabOrder"].ArrayOrNull() ?? new JArray())
      Include(token.Text());
    foreach (string id in BuiltIn)
      Include(id);
    // Some previous stores contain both. ElementNote's tabs supply the viewer kind.
    foreach (string field in new[] { "tabs", "customTabs" })
    foreach (var token in root[field].ArrayOrNull() ?? new JArray())
    {
      var tab = token.ObjectOrNull();
      string id = (tab?["id"]).Text();
      if (id.Length == 0)
        continue;
      metadata.TryAdd(id, tab);
      Include(id);
    }
    foreach (var map in new[] { keys, positions, stats, graphs, knobs, sprites })
      if (map != null)
        foreach (var pair in map)
          Include(pair.Key);

    var selection = root["selectedViewerTabs"].ObjectOrNull();
    string selected = root["selectedKeyType"].Text();
    string hand = (selection?["hand"]).Text();
    string foot = (selection?["foot"]).Text();
    var shared = root["noteSettings"].ObjectOrNull();
    var overrides = root["tabNoteOverrides"].ObjectOrNull();
    var paint = new NotePresetStyle(root, preset);
    if (
      root["useCustomCSS"].Flag()
      || root["useCustomJS"].Flag()
      || root["tabCssOverrides"] is JObject { Count: > 0 }
      || root["layerGroups"] is JObject groups && HasGroups(groups)
    )
      preset.Warnings |= KeyViewerPresetWarning.Effects;
    int total = 0,
      preference = 0;
    foreach (string id in order)
    {
      var bindings = (keys?[id]).ArrayOrNull();
      var boxes = (positions?[id]).ArrayOrNull();
      var values = (stats?[id]).ArrayOrNull();
      var plots = (graphs?[id]).ArrayOrNull();
      var dials = (knobs?[id]).ArrayOrNull();
      var images = (sprites?[id]).ArrayOrNull();
      int count =
        Math.Max(bindings?.Count ?? 0, boxes?.Count ?? 0)
        + (values?.Count ?? 0)
        + (plots?.Count ?? 0)
        + (dials?.Count ?? 0)
        + (images?.Count ?? 0);
      // Empty maps may remain after deleting a tab. A saved 0K tab, however, is real.
      if (count == 0 && (bindings == null || boxes == null))
        continue;
      total += count;
      if (
        preset.Tabs.Count >= NotePresetReader.MaxTabs
        || count > NotePresetReader.MaxPerTab
        || total > NotePresetReader.MaxElements
      )
        throw new NotePresetReader.TooLarge();
      metadata.TryGetValue(id, out var info);
      string name = (info?["name"]).Text().Trim();
      string kind = (info?["viewerKind"]).Text();
      bool isFoot =
        kind == "foot"
        || (kind.Length == 0 && (id == foot || id.StartsWith("foot-", StringComparison.OrdinalIgnoreCase)));
      var local = (overrides?[id]).ObjectOrNull();
      var tab = new KeyViewerTab
      {
        Id = Guid.NewGuid().ToString("N"),
        Name = name.Length != 0 ? name : NameOf(id, preset.Tabs.Count + 1),
        Limb = isFoot ? KeyViewerLimb.Foot : KeyViewerLimb.Hand,
        OwnNotes = shared != null || local != null,
        Notes = NotePresetNotes.Track(shared, local),
      };
      var elements = new NotePresetElements(tab, paint, preset);
      elements.Keys(bindings, boxes);
      elements.Boxes(values, KeyViewerVisualKind.Statistic);
      elements.Boxes(plots, KeyViewerVisualKind.Graph);
      elements.Boxes(dials, KeyViewerVisualKind.Knob);
      elements.Boxes(images, KeyViewerVisualKind.Image);
      elements.Arrange();
      preset.Tabs.Add(tab);
      int rank =
        id == selected ? 3
        : id == hand ? 2
        : id == foot ? 1
        : 0;
      if (rank > preference)
      {
        preset.Preferred = tab;
        preference = rank;
      }
    }
    if (preset.Tabs.Count == 0)
      preset.Problem = KeyViewerPresetProblem.NotPreset;
    else
      preset.Preferred ??= preset.Tabs[0];
    return preset;

    void Include(string id)
    {
      if (id.Length == 0 || id.Length > 256)
        throw new InvalidDataException();
      if (ids.Add(id))
        order.Add(id);
      if (order.Count > NotePresetReader.MaxTabs * 2)
        throw new NotePresetReader.TooLarge();
    }
  }

  private static bool HasGroups(JObject groups)
  {
    foreach (var group in groups)
      if (group.Value is JArray { Count: > 0 })
        return true;
    return false;
  }

  private static string NameOf(string id, int number)
  {
    if (Array.IndexOf(BuiltIn, id) >= 0)
      return id.Substring(0, 1) + "K";
    if (id.Length <= KeyViewerTab.MaxNameLength && !id.StartsWith("custom-", StringComparison.Ordinal))
      return System.Xml.XmlConvert.VerifyXmlChars(id);
    return "Custom " + number;
  }
}
