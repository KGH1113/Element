using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Element.Domain.KeyViewer.Import;

/// <summary>
/// Turns an ElementNote store.json, preset or single-viewer preset into
/// Element key viewers. The three share ElementNote's names (keys,
/// keyPositions, statPositions, customTabs or tabs, noteSettings,
/// tabNoteOverrides, fontSettings), so one reading covers them all. A setting
/// is read the way ElementNote reads it, with ElementNote's default when it
/// is missing; what Element can't show is named in <see cref="ElementNoteImport.Dropped"/>.
/// </summary>
internal static class ElementNoteConverter
{
  /// <summary>ElementNote's bundled font: Element bundles the same one, so it stays the default font.</summary>
  public const string BundledFont = "MAPLESTORY_OTF_BOLD";

  private const string EmbeddedImagePrefix = "dmnote-local-image://";

  // ElementNote's tabs before custom tabs: their ids are their names.
  private static readonly Dictionary<string, string> BuiltInTabNames = new()
  {
    ["4key"] = "4K",
    ["5key"] = "5K",
    ["6key"] = "6K",
    ["8key"] = "8K",
  };

  // Every key and stat setting Element reads (ghost and statType included);
  // any other one set to something is named as dropped.
  private static readonly HashSet<string> KeySettings = new()
  {
    "id",
    "dx",
    "dy",
    "width",
    "height",
    "rotation",
    "hidden",
    "keyLimiterExcluded",
    "displayText",
    "layerName",
    "zIndex",
    "ghost",
    "statType",
    "count",
    "backgroundColor",
    "activeBackgroundColor",
    "borderColor",
    "activeBorderColor",
    "fontColor",
    "activeFontColor",
    "borderWidth",
    "borderRadius",
    "fontSize",
    "fontFamily",
    "fontWeight",
    "fontBold",
    "fontItalic",
    "fontUnderline",
    "fontStrikethrough",
    "inactiveImage",
    "activeImage",
    "imageFit",
    "idleImageFit",
    "activeImageFit",
    "idleTransparent",
    "activeTransparent",
    "noteEffectEnabled",
    "noteColor",
    "noteGradient",
    "noteOpacity",
    "noteOpacityTop",
    "noteOpacityBottom",
    "noteWidth",
    "noteAlignment",
    "noteBorderRadius",
    "noteBorderWidth",
    "noteBorderColor",
    "noteBorderOpacity",
    "noteBorderSide",
    "noteGlowEnabled",
    "noteGlowSize",
    "noteGlowOpacity",
    "noteGlowOpacityTop",
    "noteGlowOpacityBottom",
    "noteGlowColor",
    "noteGlowGradient",
    "noteAutoYCorrection",
    "noteOffsetX",
    "noteOffsetY",
    "counter",
    // Sound settings that only say "no sound".
    "soundVolume",
  };

  private static readonly HashSet<string> CounterSettings = new()
  {
    "enabled",
    "placement",
    "align",
    "alignMode",
    "fill",
    "stroke",
    "gap",
    "fontSize",
    "fontWeight",
    "fontBold",
    "fontFamily",
    "fontItalic",
    "fontUnderline",
    "fontStrikethrough",
    "animation",
  };

  // Parts of an ElementNote file that are key viewer content Element doesn't draw.
  private static readonly string[] DroppedParts =
  {
    "graphPositions",
    "knobPositions",
    "spritePositions",
    "layerGroups",
    "tabCssOverrides",
    "customCSS",
    "customCss",
    "customJS",
    "customJs",
    "keyCounters",
    "embeddedLocalSounds",
  };

  /// <summary>Reads ElementNote JSON text; a text that isn't JSON is <see cref="ElementNoteImportProblem.Unreadable"/>.</summary>
  public static ElementNoteImport FromJson(string json)
  {
    JObject root;
    try
    {
      root = JToken.Parse(json ?? string.Empty) as JObject;
    }
    catch (JsonException)
    {
      return ElementNoteImport.Failed(ElementNoteImportProblem.Unreadable);
    }
    return root == null ? ElementNoteImport.Failed(ElementNoteImportProblem.Unreadable) : From(root);
  }

  public static ElementNoteImport From(JObject root)
  {
    ElementNoteImport import = new();
    JObject keys = root["keys"] as JObject;
    if (keys == null || keys.Count == 0)
      return ElementNoteImport.Failed(ElementNoteImportProblem.NoKeyViewers);

    JObject positions = root["keyPositions"] as JObject;
    JObject stats = root["statPositions"] as JObject;
    JObject overrides = root["tabNoteOverrides"] as JObject;
    Fonts fonts = new(root, import);
    Images images = new(root, import);

    KeyViewerNoteSettings shared = root["noteSettings"] is JObject notes ? Notes(notes, new(), import) : null;
    import.Notes = shared;
    if (root["selectedViewerTabs"] is JObject selected)
    {
      import.SelectedHand = Text(selected, "hand");
      import.SelectedFoot = Text(selected, "foot");
    }

    foreach ((string id, string name, KeyViewerLimb limb) in TabsOf(root, keys))
    {
      KeyViewerTab tab = new()
      {
        Id = id,
        Name = name.Length > KeyViewerTab.MaxNameLength ? name.Substring(0, KeyViewerTab.MaxNameLength) : name,
        Limb = limb,
      };
      ReadKeys(tab, keys[id] as JArray, positions?[id] as JArray, fonts, images, import);
      ReadStats(tab, stats?[id] as JArray, fonts, images, import);
      if (overrides?[id] is JObject own && own.Count > 0)
      {
        tab.OwnNotes = true;
        tab.Notes = Notes(own, (shared ?? new()).Clone(), import);
      }
      import.Tabs.Add(tab);
    }

    foreach (string part in DroppedParts)
      if (Meaningful(root[part]))
        import.Dropped.Add(part);
    if (Meaningful(root["useCustomCSS"]) || Meaningful(root["useCustomJS"]))
      import.Dropped.Add("custom CSS/JS");
    return import;
  }

  // The file's tabs in its order: the listed tabs first, then any other tab
  // that has keys (a built-in tab, or one a single-viewer preset carries alone).
  private static IEnumerable<(string id, string name, KeyViewerLimb limb)> TabsOf(JObject root, JObject keys)
  {
    HashSet<string> seen = new();
    JArray listed = (root["customTabs"] ?? root["tabs"]) as JArray;
    if (listed != null)
      foreach (JObject tab in listed.OfType<JObject>())
      {
        string id = Text(tab, "id");
        if (id.Length == 0 || keys[id] == null || !seen.Add(id))
          continue;
        string name = Text(tab, "name");
        yield return (
          id,
          name.Length > 0 ? name : id,
          Text(tab, "viewerKind") == "foot" ? KeyViewerLimb.Foot : KeyViewerLimb.Hand
        );
      }
    foreach (JProperty property in keys.Properties())
      if (seen.Add(property.Name))
        yield return (
          property.Name,
          BuiltInTabNames.TryGetValue(property.Name, out string name) ? name : property.Name,
          KeyViewerLimb.Hand
        );
  }

  private static void ReadKeys(
    KeyViewerTab tab,
    JArray bindings,
    JArray positions,
    Fonts fonts,
    Images images,
    ElementNoteImport import
  )
  {
    if (bindings == null)
      return;
    List<(double z, int index, KeyViewerKey key)> keys = new();
    for (int i = 0; i < bindings.Count; i++)
    {
      JObject position = positions != null && i < positions.Count ? positions[i] as JObject : null;
      position ??= new JObject();
      KeyViewerKey key = new() { Id = IdOf(position, tab.Id + "-k" + i), Binding = Binding(bindings[i]) };
      ReadPlace(position, out key.X, out key.Y, out key.Width, out key.Height, out key.Rotation);
      key.Hidden = Bool(position, "hidden", false);
      key.LimiterExcluded = Bool(position, "keyLimiterExcluded", false);
      key.DisplayText = Text(position, "displayText");
      key.LayerName = Text(position, "layerName");
      key.Style = Style(position, fonts, images, import);
      key.Note = Note(position, import);
      key.Counter = Counter(position["counter"] as JObject, fonts, import);
      if (position["ghost"] is JObject ghost)
        key.Ghost = Ghost(ghost, fonts, images, import);
      NoteDropped(position, import);
      keys.Add((Number(position, "zIndex", i), i, key));
    }
    // ElementNote draws by zIndex; Element draws in list order.
    foreach (var (_, _, key) in keys.OrderBy(k => k.z).ThenBy(k => k.index))
      tab.Keys.Add(key);
  }

  private static void ReadStats(KeyViewerTab tab, JArray stats, Fonts fonts, Images images, ElementNoteImport import)
  {
    if (stats == null)
      return;
    List<(double z, int index, KeyViewerStat stat)> list = new();
    for (int i = 0; i < stats.Count; i++)
    {
      if (stats[i] is not JObject position)
        continue;
      KeyViewerStat stat = new()
      {
        Id = IdOf(position, tab.Id + "-s" + i),
        Kind = Text(position, "statType") switch
        {
          "kpsAvg" => KeyViewerStatKind.KpsAverage,
          "kpsMax" => KeyViewerStatKind.KpsMax,
          "total" => KeyViewerStatKind.Total,
          _ => KeyViewerStatKind.Kps,
        },
        Label = Text(position, "displayText"),
        LayerName = Text(position, "layerName"),
        Hidden = Bool(position, "hidden", false),
      };
      ReadPlace(position, out stat.X, out stat.Y, out stat.Width, out stat.Height, out stat.Rotation);
      stat.Style = Style(position, fonts, images, import);
      stat.Counter = Counter(position["counter"] as JObject, fonts, import);
      NoteDropped(position, import);
      list.Add((Number(position, "zIndex", i), i, stat));
    }
    foreach (var (_, _, stat) in list.OrderBy(s => s.z).ThenBy(s => s.index))
      tab.Stats.Add(stat);
  }

  private static void ReadPlace(
    JObject position,
    out float x,
    out float y,
    out float width,
    out float height,
    out float rotation
  )
  {
    x = (float)Number(position, "dx", 0);
    y = (float)Number(position, "dy", 0);
    width = (float)Number(position, "width", 60);
    height = (float)Number(position, "height", 60);
    rotation = (float)Number(position, "rotation", 0);
  }

  // A key slot: a key name, or {keys, match} for keys pressed together
  // ("all", joined with +) or keys that each count ("any", joined with |).
  private static string Binding(JToken slot)
  {
    if (slot is JObject multi && multi["keys"] is JArray members)
    {
      string join = Text(multi, "match") == "any" ? "|" : "+";
      return string.Join(
        join,
        members
          .Select(member => member.Type == JTokenType.String ? (string)member : string.Empty)
          .Where(member => member.Length > 0)
      );
    }
    return slot?.Type == JTokenType.String ? (string)slot : string.Empty;
  }

  private static KeyViewerKeyStyle Style(JObject position, Fonts fonts, Images images, ElementNoteImport import)
  {
    KeyViewerKeyStyle style = new()
    {
      IdleBackground = Color(position, "backgroundColor", KeyViewerKeyStyle.DefaultIdleBackground, import),
      ActiveBackground = Color(position, "activeBackgroundColor", KeyViewerKeyStyle.DefaultActiveBackground, import),
      IdleBorder = Color(position, "borderColor", KeyViewerKeyStyle.DefaultIdleBorder, import),
      ActiveBorder = Color(position, "activeBorderColor", KeyViewerKeyStyle.DefaultActiveBorder, import),
      IdleText = Color(position, "fontColor", KeyViewerKeyStyle.DefaultIdleText, import),
      ActiveText = Color(position, "activeFontColor", KeyViewerKeyStyle.DefaultActiveText, import),
      BorderWidth = (float)Number(position, "borderWidth", 3),
      Radius = (float)Number(position, "borderRadius", 10),
      FontSize = (float)Number(position, "fontSize", 14),
      Bold = Weight(position) >= 600,
      Italic = Bool(position, "fontItalic", false),
      Underline = Bool(position, "fontUnderline", false),
      Strikethrough = Bool(position, "fontStrikethrough", false),
      IdleTransparent = Bool(position, "idleTransparent", false),
      ActiveTransparent = Bool(position, "activeTransparent", false),
    };
    style.Font = fonts.Key(Text(position, "fontFamily"), style.Bold);
    style.IdleImage = images.Name(Text(position, "inactiveImage"));
    style.ActiveImage = images.Name(Text(position, "activeImage"));
    string fit = Text(position, "imageFit");
    style.IdleImageFit = Fit(Text(position, "idleImageFit"), fit, import);
    style.ActiveImageFit = Fit(Text(position, "activeImageFit"), fit, import);
    return style;
  }

  // ElementNote's weight: fontWeight (700 when missing), or with fontBold set,
  // fontWeight (400 when missing) made 300 heavier when bold.
  private static double Weight(JObject position)
  {
    if (position["fontBold"]?.Type == JTokenType.Boolean)
      return Number(position, "fontWeight", 400) + (Bool(position, "fontBold", false) ? 300 : 0);
    return Number(position, "fontWeight", 700);
  }

  private static OverlayImageFit Fit(string own, string shared, ElementNoteImport import)
  {
    string fit = own.Length > 0 ? own : shared;
    switch (fit)
    {
      case "contain":
        return OverlayImageFit.Fit;
      case "fill":
        return OverlayImageFit.Stretch;
      case "none":
        import.Dropped.Add("imageFit none");
        return OverlayImageFit.Fit;
      default:
        return OverlayImageFit.Fill;
    }
  }

  private static KeyViewerNoteStyle Note(JObject position, ElementNoteImport import)
  {
    KeyViewerNoteStyle note = new()
    {
      Enabled = Bool(position, "noteEffectEnabled", true),
      Opacity = Int(position, "noteOpacity", 90),
      OpacityTop = Int(position, "noteOpacityTop", KeyViewerNoteStyle.SameOpacity),
      OpacityBottom = Int(position, "noteOpacityBottom", KeyViewerNoteStyle.SameOpacity),
      Width = (float)Number(position, "noteWidth", 0),
      Alignment = Text(position, "noteAlignment") switch
      {
        "left" => KeyViewerNoteAlignment.Left,
        "right" => KeyViewerNoteAlignment.Right,
        _ => KeyViewerNoteAlignment.Center,
      },
      Radius = (float)Number(position, "noteBorderRadius", 2),
      BorderWidth = (float)Number(position, "noteBorderWidth", 0),
      BorderColor = Color(position, "noteBorderColor", UnityEngine.Color.white, import),
      BorderOpacity = Int(position, "noteBorderOpacity", 100),
      BorderSide = Text(position, "noteBorderSide") switch
      {
        "vertical" => KeyViewerNoteBorderSide.Vertical,
        "horizontal" => KeyViewerNoteBorderSide.Horizontal,
        _ => KeyViewerNoteBorderSide.All,
      },
      Glow = Bool(position, "noteGlowEnabled", false),
      GlowSize = (float)Number(position, "noteGlowSize", 20),
      GlowOpacity = Int(position, "noteGlowOpacity", 70),
      GlowOpacityTop = Int(position, "noteGlowOpacityTop", KeyViewerNoteStyle.SameOpacity),
      GlowOpacityBottom = Int(position, "noteGlowOpacityBottom", KeyViewerNoteStyle.SameOpacity),
      AutoYCorrection = Bool(position, "noteAutoYCorrection", true),
      OffsetX = (float)Number(position, "noteOffsetX", 0),
      OffsetY = (float)Number(position, "noteOffsetY", 0),
    };
    NoteColor(
      position["noteColor"],
      import,
      out note.Color,
      out note.Gradient,
      out note.GradientTop,
      out note.GradientBottom
    );
    if (
      position["noteGradient"] is JObject gradient
      && Ends(gradient, "noteGradient", import, out Color top, out Color bottom)
    )
    {
      note.Gradient = true;
      note.GradientTop = top;
      note.GradientBottom = bottom;
    }
    if (Meaningful(position["noteGlowColor"]))
    {
      note.GlowOwnColor = true;
      NoteColor(
        position["noteGlowColor"],
        import,
        out note.GlowColor,
        out note.GlowGradient,
        out note.GlowGradientTop,
        out note.GlowGradientBottom
      );
    }
    if (
      position["noteGlowGradient"] is JObject glow
      && Ends(glow, "noteGlowGradient", import, out Color glowTop, out Color glowBottom)
    )
    {
      note.GlowOwnColor = true;
      note.GlowGradient = true;
      note.GlowGradientTop = glowTop;
      note.GlowGradientBottom = glowBottom;
    }
    return note;
  }

  // A note color: "#RRGGBB", or {type: "gradient", top, bottom}.
  private static void NoteColor(
    JToken value,
    ElementNoteImport import,
    out Color color,
    out bool gradient,
    out Color top,
    out Color bottom
  )
  {
    color = top = bottom = UnityEngine.Color.white;
    gradient = false;
    if (value is JObject pair)
    {
      gradient = true;
      top = Color(pair, "top", UnityEngine.Color.white, import);
      bottom = Color(pair, "bottom", UnityEngine.Color.white, import);
      color = top;
    }
    else if (value?.Type == JTokenType.String)
      color = Parse((string)value, UnityEngine.Color.white, import);
  }

  // A v2 gradient ({angle, stops}) becomes a top-to-bottom one from its first
  // and last stops; other angles and middle stops are named as dropped.
  private static bool Ends(JObject gradient, string name, ElementNoteImport import, out Color top, out Color bottom)
  {
    top = bottom = UnityEngine.Color.white;
    if (gradient["stops"] is not JArray stops || stops.Count < 2)
      return false;
    List<JObject> sorted = stops.OfType<JObject>().OrderBy(stop => Number(stop, "pos", 0)).ToList();
    if (sorted.Count < 2)
      return false;
    top = Color(sorted[0], "color", UnityEngine.Color.white, import);
    bottom = Color(sorted[sorted.Count - 1], "color", UnityEngine.Color.white, import);
    double angle = Number(gradient, "angle", 180);
    if (sorted.Count > 2 || Math.Abs(angle - 180) > 0.5)
      import.Dropped.Add(name + " (only its first and last colors, top to bottom)");
    return true;
  }

  private static KeyViewerCounterStyle Counter(JObject counter, Fonts fonts, ElementNoteImport import)
  {
    KeyViewerCounterStyle style = new();
    if (counter == null)
      return style;
    style.Enabled = Bool(counter, "enabled", true);
    style.Placement =
      Text(counter, "placement") == "outside" ? KeyViewerCounterPlacement.Outside : KeyViewerCounterPlacement.Inside;
    style.Side = Text(counter, "align") switch
    {
      "bottom" => KeyViewerCounterSide.Bottom,
      "left" => KeyViewerCounterSide.Left,
      "right" => KeyViewerCounterSide.Right,
      _ => KeyViewerCounterSide.Top,
    };
    style.Arrangement =
      Text(counter, "alignMode") == "between"
        ? KeyViewerCounterArrangement.Between
        : KeyViewerCounterArrangement.Center;
    style.Gap = (float)Number(counter, "gap", 6);
    JObject fill = counter["fill"] as JObject;
    JObject stroke = counter["stroke"] as JObject;
    style.IdleFill = fill == null ? style.IdleFill : Color(fill, "idle", style.IdleFill, import);
    style.ActiveFill = fill == null ? style.ActiveFill : Color(fill, "active", style.ActiveFill, import);
    style.IdleStroke = stroke == null ? style.IdleStroke : Color(stroke, "idle", style.IdleStroke, import);
    style.ActiveStroke = stroke == null ? style.ActiveStroke : Color(stroke, "active", style.ActiveStroke, import);
    style.FontSize = (float)Number(counter, "fontSize", 16);
    style.Bold = Weight(counter) >= 600;
    style.Font = fonts.Key(Text(counter, "fontFamily"), style.Bold);
    style.Italic = Bool(counter, "fontItalic", false);
    style.Underline = Bool(counter, "fontUnderline", false);
    style.Strikethrough = Bool(counter, "fontStrikethrough", false);
    if (counter["animation"] is JObject animation)
    {
      style.Animated = Bool(animation, "enabled", false);
      style.AnimationScale = (float)Number(animation, "scale", 1.1);
      style.AnimationDurationMs = Math.Max(1, Math.Min(5000, Int(animation, "durationMs", 300)));
      if (animation["bezier"] is JArray bezier && bezier.Count == 4)
      {
        style.CurveX1 = Mathf.Clamp01(Float(bezier[0], .25f));
        style.CurveY1 = Mathf.Clamp(Float(bezier[1], .46f), -2, 2);
        style.CurveX2 = Mathf.Clamp01(Float(bezier[2], .45f));
        style.CurveY2 = Mathf.Clamp(Float(bezier[3], .94f), -2, 2);
      }
    }
    foreach (JProperty property in counter.Properties())
      if (!CounterSettings.Contains(property.Name) && Meaningful(property.Value))
        import.Dropped.Add("counter." + property.Name);
    return style;
  }

  private static KeyViewerGhost Ghost(JObject ghost, Fonts fonts, Images images, ElementNoteImport import)
  {
    JObject settings = ghost["settings"] as JObject ?? new JObject();
    NoteDropped(settings, import);
    return new KeyViewerGhost
    {
      Enabled = Bool(ghost, "enabled", false),
      Binding = Text(ghost, "key"),
      DisplayText = Text(settings, "displayText"),
      Style = Style(settings, fonts, images, import),
      Note = Note(settings, import),
      Counter = Counter(settings["counter"] as JObject, fonts, import),
    };
  }

  private static KeyViewerNoteSettings Notes(JObject source, KeyViewerNoteSettings notes, ElementNoteImport import)
  {
    notes.Speed = Clamp(
      Int(source, "speed", notes.Speed),
      KeyViewerNoteSettings.MinSpeed,
      KeyViewerNoteSettings.MaxSpeed
    );
    notes.TrackHeight = Clamp(
      Int(source, "trackHeight", notes.TrackHeight),
      KeyViewerNoteSettings.MinTrackHeight,
      KeyViewerNoteSettings.MaxTrackHeight
    );
    notes.Reverse = Bool(source, "reverse", notes.Reverse);
    notes.FadeTop = Clamp(Int(source, "fadeTopPx", notes.FadeTop), 0, KeyViewerNoteSettings.MaxFade);
    notes.FadeBottom = Clamp(Int(source, "fadeBottomPx", notes.FadeBottom), 0, KeyViewerNoteSettings.MaxFade);
    notes.ReverseFadeTop = Clamp(
      Int(source, "reverseFadeTopPx", notes.ReverseFadeTop),
      0,
      KeyViewerNoteSettings.MaxFade
    );
    notes.ReverseFadeBottom = Clamp(
      Int(source, "reverseFadeBottomPx", notes.ReverseFadeBottom),
      0,
      KeyViewerNoteSettings.MaxFade
    );
    notes.DelayedNotes = Bool(source, "delayedNoteEnabled", notes.DelayedNotes);
    notes.ShortNoteThresholdMs = Clamp(Int(source, "shortNoteThresholdMs", notes.ShortNoteThresholdMs), 0, 2000);
    notes.ShortNoteMinLength = Clamp(Int(source, "shortNoteMinLengthPx", notes.ShortNoteMinLength), 1, 9999);
    notes.KeyDisplayDelayMs = Clamp(Int(source, "keyDisplayDelayMs", notes.KeyDisplayDelayMs), 0, 30000);
    if (Int(source, "frameLimit", 0) > 0)
      import.Dropped.Add("noteSettings.frameLimit");
    string fade = Text(source, "fadePosition");
    if (fade.Length > 0 && fade != "auto")
      import.Dropped.Add("noteSettings.fadePosition");
    return notes;
  }

  private static void NoteDropped(JObject position, ElementNoteImport import)
  {
    foreach (JProperty property in position.Properties())
      if (!KeySettings.Contains(property.Name) && Meaningful(property.Value))
        import.Dropped.Add(property.Name);
  }

  private static string IdOf(JObject position, string fallback)
  {
    string id = Text(position, "id");
    return id.Length > 0 ? id : fallback;
  }

  // ---- Fonts and pictures ----

  // A key's font is ElementNote's custom font by its CSS family name. Element
  // finds a font by its family, so the font's file goes into the Fonts folder.
  private sealed class Fonts
  {
    private readonly Dictionary<string, JObject> _byName = new();
    private readonly Dictionary<string, JObject> _embedded = new();
    private readonly HashSet<string> _taken = new();
    private readonly ElementNoteImport _import;

    public Fonts(JObject root, ElementNoteImport import)
    {
      _import = import;
      if (root["fontSettings"]?["customFonts"] is JArray fonts)
        foreach (JObject font in fonts.OfType<JObject>())
        {
          string name = Text(font, "name");
          if (name.Length > 0)
            _byName[name] = font;
        }
      if (root["embeddedLocalFonts"] is JArray embedded)
        foreach (JObject font in embedded.OfType<JObject>())
          _embedded[Text(font, "fontId")] = font;
    }

    public string Key(string family, bool bold)
    {
      if (family.Length == 0 || family == BundledFont)
        return string.Empty;
      if (_byName.TryGetValue(family, out JObject font) && _taken.Add(family))
        Bring(family, font);
      return OverlayFontKey.Create(family, bold ? "Bold" : OverlayFontKey.RegularStyle);
    }

    private void Bring(string family, JObject font)
    {
      string type = Text(font, "type");
      if (type == "web")
      {
        _import.Dropped.Add("web font " + family);
        return;
      }
      if (type != "local")
        return;
      string id = Text(font, "id");
      if (_embedded.TryGetValue(id, out JObject embedded))
      {
        byte[] bytes = Base64(Text(embedded, "dataBase64"));
        if (bytes != null)
          _import.Files.Add(
            new ElementNoteImportFile(
              ElementNoteImportFileKind.Font,
              FileName(family, Text(embedded, "extension"), "ttf"),
              bytes,
              null
            )
          );
        return;
      }
      string path = Text(font, "localPath");
      if (path.Length > 0)
        _import.Files.Add(
          new ElementNoteImportFile(
            ElementNoteImportFileKind.Font,
            FileName(family, Path.GetExtension(path), "ttf"),
            null,
            path
          )
        );
    }
  }

  // A key's picture is a file on this PC (a path or file:// URL), a data URL,
  // or in a preset, an embedded picture by its id. Each becomes a file of the
  // Images folder that the key names.
  private sealed class Images
  {
    private readonly Dictionary<string, JObject> _embedded = new();
    private readonly Dictionary<string, string> _names = new();
    private readonly ElementNoteImport _import;

    public Images(JObject root, ElementNoteImport import)
    {
      _import = import;
      if (root["embeddedLocalImages"] is JArray embedded)
        foreach (JObject image in embedded.OfType<JObject>())
          _embedded[Text(image, "imageId")] = image;
    }

    public string Name(string reference)
    {
      reference = reference.Trim();
      if (reference.Length == 0)
        return string.Empty;
      if (_names.TryGetValue(reference, out string known))
        return known;
      string name = Bring(reference);
      _names[reference] = name;
      return name;
    }

    private string Bring(string reference)
    {
      if (reference.StartsWith(EmbeddedImagePrefix, StringComparison.OrdinalIgnoreCase))
      {
        string id = reference.Substring(EmbeddedImagePrefix.Length);
        if (!_embedded.TryGetValue(id, out JObject image) || Base64(Text(image, "dataBase64")) is not byte[] bytes)
        {
          _import.Dropped.Add("missing embedded picture");
          return string.Empty;
        }
        return Add(FileName("elementnote-" + id, Text(image, "extension"), "png"), bytes, null);
      }
      if (reference.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
      {
        int comma = reference.IndexOf(',');
        int slash = reference.IndexOf('/');
        int end = reference.IndexOfAny(new[] { ';', ',' });
        byte[] bytes =
          comma > 0 && reference.Substring(0, comma).EndsWith(";base64", StringComparison.OrdinalIgnoreCase)
            ? Base64(reference.Substring(comma + 1))
            : null;
        if (bytes == null)
        {
          _import.Dropped.Add("picture data that isn't base64");
          return string.Empty;
        }
        string extension = slash > 0 && end > slash ? reference.Substring(slash + 1, end - slash - 1) : "png";
        return Add(
          FileName("elementnote-image-" + (_names.Count + 1), extension == "jpeg" ? "jpg" : extension, "png"),
          bytes,
          null
        );
      }
      string path = LocalPath(reference);
      if (path == null)
      {
        _import.Dropped.Add("pictures from the web");
        return string.Empty;
      }
      return Add(FileName(Path.GetFileNameWithoutExtension(path), Path.GetExtension(path), "png"), null, path);
    }

    private string Add(string name, byte[] bytes, string path)
    {
      _import.Files.Add(new ElementNoteImportFile(ElementNoteImportFileKind.Image, name, bytes, path));
      return name;
    }

    private static string LocalPath(string reference)
    {
      if (reference.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
      {
        if (Uri.TryCreate(reference, UriKind.Absolute, out Uri uri) && uri.IsFile)
          return uri.LocalPath;
        return null;
      }
      bool windows = reference.Length > 2 && reference[1] == ':' && (reference[2] == '\\' || reference[2] == '/');
      return
        windows
        || reference.StartsWith("/", StringComparison.Ordinal)
        || reference.StartsWith("\\\\", StringComparison.Ordinal)
        ? reference
        : null;
    }
  }

  private static string FileName(string stem, string extension, string fallback)
  {
    extension = (extension ?? string.Empty).Trim().TrimStart('.').ToLowerInvariant();
    if (extension.Length == 0)
      extension = fallback;
    char[] invalid = { '/', '\\', ':', '*', '?', '"', '<', '>', '|' };
    string clean = new(stem.Select(c => Array.IndexOf(invalid, c) >= 0 || char.IsControl(c) ? '_' : c).ToArray());
    clean = clean.Trim().Trim('.');
    return (clean.Length == 0 ? "elementnote" : clean) + "." + extension;
  }

  private static byte[] Base64(string text)
  {
    try
    {
      return text.Length == 0 ? null : Convert.FromBase64String(text);
    }
    catch (FormatException)
    {
      return null;
    }
  }

  // ---- Reading values ----

  private static Color Color(JObject source, string name, Color fallback, ElementNoteImport import)
  {
    JToken value = source[name];
    return value?.Type == JTokenType.String ? Parse((string)value, fallback, import) : fallback;
  }

  private static Color Parse(string text, Color fallback, ElementNoteImport import)
  {
    if (string.IsNullOrWhiteSpace(text))
      return fallback;
    if (ElementNoteColor.TryParse(text, out Color color))
      return color;
    import.Dropped.Add("color " + text.Trim());
    return fallback;
  }

  private static string Text(JObject source, string name)
  {
    JToken value = source?[name];
    return value?.Type == JTokenType.String ? (string)value : string.Empty;
  }

  private static bool Bool(JObject source, string name, bool fallback)
  {
    JToken value = source?[name];
    return value?.Type == JTokenType.Boolean ? (bool)value : fallback;
  }

  private static double Number(JObject source, string name, double fallback)
  {
    JToken value = source?[name];
    if (value == null || (value.Type != JTokenType.Integer && value.Type != JTokenType.Float))
      return fallback;
    double number = (double)value;
    return double.IsNaN(number) || double.IsInfinity(number) ? fallback : number;
  }

  private static int Int(JObject source, string name, int fallback) => (int)Math.Round(Number(source, name, fallback));

  private static float Float(JToken value, float fallback) =>
    value != null && (value.Type == JTokenType.Integer || value.Type == JTokenType.Float) ? (float)value : fallback;

  private static int Clamp(int value, int min, int max) =>
    value < min ? min
    : value > max ? max
    : value;

  // Set to something: not missing, null, false, empty text, or an empty list or object.
  private static bool Meaningful(JToken value) =>
    value != null
    && value.Type switch
    {
      JTokenType.Null or JTokenType.Undefined => false,
      JTokenType.Boolean => (bool)value,
      JTokenType.String => ((string)value).Trim().Length > 0,
      JTokenType.Array => ((JArray)value).Any(Meaningful),
      JTokenType.Object => ((JObject)value).Properties().Any(property => Meaningful(property.Value)),
      _ => true,
    };
}
