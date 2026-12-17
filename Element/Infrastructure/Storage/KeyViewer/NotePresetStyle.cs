using System;
using Element.Application.KeyViewer;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Element.Infrastructure.Storage.KeyViewer;

internal sealed class NotePresetStyle
{
  private readonly KeyViewerPreset _preset;
  private readonly NotePresetImages _images;
  private readonly bool _rain;

  public NotePresetStyle(JObject root, KeyViewerPreset preset)
  {
    _preset = preset;
    _images = new NotePresetImages(root, preset);
    _rain = root["noteEffect"].Flag(true);
    if (root["embeddedLocalFonts"] is JArray fonts && fonts.Count > 0)
      _preset.Warnings |= KeyViewerPresetWarning.Fonts;
  }

  public string Picture(JToken token) => _images.Resolve(token);

  public KeyViewerNoteStyle Note(JObject p) => NotePresetNotes.Read(p, this, _rain);

  public KeyViewerKeyStyle Look(JObject p)
  {
    if (
      p["soundEnabled"].Flag()
      || (p["shadow"].ObjectOrNull()?["enabled"]).Flag()
      || (p["activeShadow"].ObjectOrNull()?["enabled"]).Flag()
      || p["imageMode"].Text() == "overlay"
      || p["idleImageTransform"].Present()
      || p["activeImageTransform"].Present()
    )
      _preset.Warnings |= KeyViewerPresetWarning.Effects;
    var fit = Fit(p["imageFit"], OverlayImageFit.Fill);
    return new KeyViewerKeyStyle
    {
      IdleBackground = Paint(p, "backgroundColor", KeyViewerKeyStyle.DefaultIdleBackground),
      ActiveBackground = Paint(p, "activeBackgroundColor", KeyViewerKeyStyle.DefaultActiveBackground),
      IdleBorder = Paint(p, "borderColor", KeyViewerKeyStyle.DefaultIdleBorder),
      ActiveBorder = Paint(p, "activeBorderColor", KeyViewerKeyStyle.DefaultActiveBorder),
      IdleText = Paint(p, "fontColor", KeyViewerKeyStyle.DefaultIdleText),
      ActiveText = Paint(p, "activeFontColor", KeyViewerKeyStyle.DefaultActiveText),
      BorderWidth = p["borderWidth"].Number(3, 0, 1000),
      Radius = p["borderRadius"].Number(10, 0, 1000),
      Font = Font(p),
      FontSize = p["fontSize"].Number(14, 1, 512),
      Bold = Bold(p),
      Italic = p["fontItalic"].Flag(),
      Underline = p["fontUnderline"].Flag(),
      Strikethrough = p["fontStrikethrough"].Flag(),
      IdleImage = Picture(p["inactiveImage"]),
      ActiveImage = Picture(p["activeImage"]),
      IdleImageFit = Fit(p["idleImageFit"], fit),
      ActiveImageFit = Fit(p["activeImageFit"], fit),
      IdleTransparent = p["idleTransparent"].Flag(),
      ActiveTransparent = p["activeTransparent"].Flag(),
    };
  }

  // Older keys default to 700. The separate bold flag instead adds 300 to a base of 400.
  private static bool Bold(JObject p)
  {
    int weight = p["fontWeight"].Whole(p["fontBold"].Present() ? 400 : 700, 1, 1000);
    return weight + (p["fontBold"].Flag() ? 300 : 0) >= 600;
  }

  private string Font(JObject p)
  {
    string family = p["fontFamily"].Text().Trim();
    if (family.Length == 0 || family.Equals("MAPLESTORY_OTF_BOLD", StringComparison.OrdinalIgnoreCase))
      return "";
    // Preserve the family for Element's font library without loading a file named in the JSON.
    _preset.Warnings |= KeyViewerPresetWarning.Fonts;
    string face = OverlayFontKey.RegularStyle;
    foreach (string suffix in new[] { "-Regular", "-Bold", "-Medium", "-Light", "-Black", "-SemiBold" })
      if (family.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
      {
        face = suffix.Substring(1);
        family = family.Substring(0, family.Length - suffix.Length);
        break;
      }
    return OverlayFontKey.Create(family, face);
  }

  private OverlayImageFit Fit(JToken value, OverlayImageFit fallback)
  {
    string fit = value.Text();
    if (fit == "none")
      _preset.Warnings |= KeyViewerPresetWarning.Adjusted;
    return fit switch
    {
      "contain" or "none" => OverlayImageFit.Fit,
      "fill" => OverlayImageFit.Stretch,
      "cover" => OverlayImageFit.Fill,
      _ => fallback,
    };
  }

  public KeyViewerCounterStyle Counter(JObject p)
  {
    var c = p["counter"].ObjectOrNull();
    if (c == null)
      return new();
    var fill = c["fill"].ObjectOrNull();
    var stroke = c["stroke"].ObjectOrNull();
    var counter = new KeyViewerCounterStyle
    {
      Enabled = c["enabled"].Flag(true),
      Placement =
        c["placement"].Text() == "outside" ? KeyViewerCounterPlacement.Outside : KeyViewerCounterPlacement.Inside,
      Side = c["align"].Text() switch
      {
        "left" => KeyViewerCounterSide.Left,
        "right" => KeyViewerCounterSide.Right,
        "bottom" => KeyViewerCounterSide.Bottom,
        _ => KeyViewerCounterSide.Top,
      },
      Arrangement =
        c["alignMode"].Text() == "between" ? KeyViewerCounterArrangement.Between : KeyViewerCounterArrangement.Center,
      Gap = c["gap"].Number(6, 0, 1000),
      IdleFill = ColorOf(fill?["idle"], KeyViewerCounterStyle.DefaultIdleFill),
      ActiveFill = ColorOf(fill?["active"], KeyViewerCounterStyle.DefaultActiveFill),
      IdleStroke = ColorOf(stroke?["idle"], Color.clear),
      ActiveStroke = ColorOf(stroke?["active"], Color.clear),
      Font = Font(c),
      FontSize = c["fontSize"].Number(16, 1, 512),
      Bold = Bold(c),
      Italic = c["fontItalic"].Flag(),
      Underline = c["fontUnderline"].Flag(),
      Strikethrough = c["fontStrikethrough"].Flag(),
    };
    if (c["fillIdleGradient"].Present() || c["fillActiveGradient"].Present())
      _preset.Warnings |= KeyViewerPresetWarning.Adjusted;
    if (c["animation"].ObjectOrNull() is JObject animation)
    {
      counter.Animated = animation["enabled"].Flag();
      counter.AnimationScale = animation["scale"].Number(1.1f, .01f, 10);
      counter.AnimationDurationMs = animation["durationMs"].Whole(300, 0, 5000);
      if (animation["bezier"] is JArray curve && curve.Count == 4)
      {
        counter.CurveX1 = curve[0].Number(counter.CurveX1, 0, 1);
        counter.CurveY1 = curve[1].Number(counter.CurveY1, -2, 2);
        counter.CurveX2 = curve[2].Number(counter.CurveX2, 0, 1);
        counter.CurveY2 = curve[3].Number(counter.CurveY2, -2, 2);
      }
    }
    return counter;
  }

  public Color ColorOf(JToken value, Color fallback)
  {
    if (!value.Present())
      return fallback;
    if (value.Type == JTokenType.String && NotePresetColor.TryRead(value.Text(), out Color color))
      return color;
    _preset.Warnings |= KeyViewerPresetWarning.Adjusted;
    return fallback;
  }

  // Box fills and borders are solid in Element. Use the exporter's representative color.
  public Color Paint(JObject p, string property, Color fallback)
  {
    var paint = p[property];
    if (p[property.Replace("Color", "Gradient")] is JObject gradient)
    {
      _preset.Warnings |= KeyViewerPresetWarning.Adjusted;
      if (!paint.Present() && gradient["stops"] is JArray stops && stops.Count > 0)
        paint = stops[0].ObjectOrNull()?["color"];
    }
    return ColorOf(paint, fallback);
  }

  public bool Gradient(
    JObject p,
    string field,
    ref KeyViewerColor solid,
    out KeyViewerColor top,
    out KeyViewerColor bottom
  )
  {
    var color = p[field + "Color"];
    var gradient = p[field + "Gradient"].ObjectOrNull();
    if (color is not JObject)
      solid = ColorOf(color, solid.Custom);
    top = bottom = solid;
    if (gradient?["stops"] is JArray stops && stops.Count >= 2)
    {
      top = ColorOf(stops[0].ObjectOrNull()?["color"], solid.Custom);
      bottom = ColorOf(stops[stops.Count - 1].ObjectOrNull()?["color"], solid.Custom);
      if (stops.Count > 2 || gradient["angle"].Number(90, -360, 360) != 90)
        _preset.Warnings |= KeyViewerPresetWarning.Adjusted;
      return true;
    }
    if (color is not JObject pair)
      return false;
    top = ColorOf(pair["top"], solid.Custom);
    bottom = ColorOf(pair["bottom"], solid.Custom);
    solid = top;
    return true;
  }
}
