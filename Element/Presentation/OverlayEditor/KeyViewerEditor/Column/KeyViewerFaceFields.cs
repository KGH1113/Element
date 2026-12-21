using System;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// Every setting the column edits on picked keys, ghosts and stats, in the
/// order the pages show them: where it is, its look, its words, its notes
/// and its count.
/// </summary>
internal static class KeyViewerFaceFields
{
  // ---- Where it is (a key or a stat itself; a ghost sits on its key) ----

  public static readonly KeyViewerFaceField<float> X = Place(
    "X",
    k => k.X,
    (k, v) => k.X = v,
    s => s.X,
    (s, v) => s.X = v
  );
  public static readonly KeyViewerFaceField<float> Y = Place(
    "Y",
    k => k.Y,
    (k, v) => k.Y = v,
    s => s.Y,
    (s, v) => s.Y = v
  );
  public static readonly KeyViewerFaceField<float> Width = Place(
    "Width",
    k => k.Width,
    (k, v) => k.Width = Mathf.Max(1, v),
    s => s.Width,
    (s, v) => s.Width = Mathf.Max(1, v)
  );
  public static readonly KeyViewerFaceField<float> Height = Place(
    "Height",
    k => k.Height,
    (k, v) => k.Height = Mathf.Max(1, v),
    s => s.Height,
    (s, v) => s.Height = Mathf.Max(1, v)
  );

  /// <summary>The words on a key (its own or its ghost's); a stat's name.</summary>
  public static readonly KeyViewerFaceField<string> DisplayText = new(
    "DisplayText",
    _ => true,
    face =>
      face.Ghost ? face.Key.Ghost.DisplayText
      : face.Key != null ? face.Key.DisplayText
      : face.Stat.Label,
    (face, v) =>
    {
      if (face.Ghost)
        face.Key.Ghost.DisplayText = v ?? "";
      else if (face.Key != null)
        face.Key.DisplayText = v ?? "";
      else
        face.Stat.Label = v ?? "";
    }
  );

  public static readonly KeyViewerFaceField<KeyViewerStatKind> StatKind = new(
    "StatKind",
    face => face.Stat != null,
    face => face.Stat.Kind,
    (face, v) => face.Stat.Kind = v
  );

  public static readonly KeyViewerFaceField<float> Rotation = Place(
    "Rotation",
    k => k.Rotation,
    (k, v) => k.Rotation = v,
    s => s.Rotation,
    (s, v) => s.Rotation = v
  );
  public static readonly KeyViewerFaceField<string> Layer = Place(
    "Layer",
    k => k.LayerName,
    (k, v) => k.LayerName = v ?? "",
    s => s.LayerName,
    (s, v) => s.LayerName = v ?? ""
  );
  public static readonly KeyViewerFaceField<bool> GraphAnimated = Panel<bool>(
    "GraphAnimated",
    s => s.Graph.Animated,
    (s, v) => s.Graph.Animated = v
  );
  public static readonly KeyViewerFaceField<bool> Bars = Panel<bool>(
    "Bars",
    s => s.Graph.Bars,
    (s, v) => s.Graph.Bars = v
  );
  public static readonly KeyViewerFaceField<float> GraphSpeed = Panel<float>(
    "GraphSpeed",
    s => s.Graph.Speed,
    (s, v) => s.Graph.Speed = KeyViewerGraph.NormalizeSpeed(v)
  );
  public static readonly KeyViewerFaceField<KeyViewerColor> GraphColor = Panel<KeyViewerColor>(
    "GraphColor",
    s => s.Graph.Color,
    (s, v) => s.Graph.Color = v
  );
  public static readonly KeyViewerFaceField<bool> GraphAverage = Panel<bool>(
    "GraphAverage",
    s => s.Graph.ShowAverage,
    (s, v) => s.Graph.ShowAverage = v
  );
  public static readonly KeyViewerFaceField<string> Axis = Panel<string>(
    "Axis",
    s => s.Visual.AxisId,
    (s, v) => s.Visual.AxisId = v
  );
  public static readonly KeyViewerFaceField<float> Sensitivity = Panel<float>(
    "Sensitivity",
    s => s.Visual.Sensitivity,
    (s, v) => s.Visual.Sensitivity = Mathf.Clamp(v, .01f, 100)
  );
  public static readonly KeyViewerFaceField<bool> Reverse = Panel<bool>(
    "Reverse",
    s => s.Visual.Reverse,
    (s, v) => s.Visual.Reverse = v
  );

  private static KeyViewerFaceField<T> Panel<T>(
    string name,
    Func<KeyViewerStat, T> get,
    Action<KeyViewerStat, T> set
  ) => new(name, f => f.Stat != null, f => get(f.Stat), (f, v) => set(f.Stat, v));

  // ---- Look ----

  public static readonly KeyViewerFaceField<KeyViewerColor> IdleBackground = Style(
    "IdleBackground",
    s => s.IdleBackground,
    (s, v) => s.IdleBackground = v
  );
  public static readonly KeyViewerFaceField<KeyViewerColor> ActiveBackground = Style(
    "ActiveBackground",
    s => s.ActiveBackground,
    (s, v) => s.ActiveBackground = v
  );
  public static readonly KeyViewerFaceField<KeyViewerColor> IdleBorder = Style(
    "IdleBorder",
    s => s.IdleBorder,
    (s, v) => s.IdleBorder = v
  );
  public static readonly KeyViewerFaceField<KeyViewerColor> ActiveBorder = Style(
    "ActiveBorder",
    s => s.ActiveBorder,
    (s, v) => s.ActiveBorder = v
  );
  public static readonly KeyViewerFaceField<float> BorderWidth = Style(
    "BorderWidth",
    s => s.BorderWidth,
    (s, v) => s.BorderWidth = v
  );
  public static readonly KeyViewerFaceField<float> Radius = Style("Radius", s => s.Radius, (s, v) => s.Radius = v);
  public static readonly KeyViewerFaceField<string> IdleImage = Style(
    "IdleImage",
    s => s.IdleImage,
    (s, v) => s.IdleImage = v ?? ""
  );
  public static readonly KeyViewerFaceField<string> ActiveImage = Style(
    "ActiveImage",
    s => s.ActiveImage,
    (s, v) => s.ActiveImage = v ?? ""
  );
  public static readonly KeyViewerFaceField<OverlayImageFit> IdleImageFit = Style(
    "IdleImageFit",
    s => s.IdleImageFit,
    (s, v) => s.IdleImageFit = v
  );
  public static readonly KeyViewerFaceField<OverlayImageFit> ActiveImageFit = Style(
    "ActiveImageFit",
    s => s.ActiveImageFit,
    (s, v) => s.ActiveImageFit = v
  );
  public static readonly KeyViewerFaceField<bool> IdleTransparent = Style(
    "IdleTransparent",
    s => s.IdleTransparent,
    (s, v) => s.IdleTransparent = v
  );
  public static readonly KeyViewerFaceField<bool> ActiveTransparent = Style(
    "ActiveTransparent",
    s => s.ActiveTransparent,
    (s, v) => s.ActiveTransparent = v
  );

  // ---- Words ----

  public static readonly KeyViewerFaceField<string> Font = Style("Font", s => s.Font, (s, v) => s.Font = v ?? "");
  public static readonly KeyViewerFaceField<float> FontSize = Style(
    "FontSize",
    s => s.FontSize,
    (s, v) => s.FontSize = v
  );
  public static readonly KeyViewerFaceField<KeyViewerColor> IdleText = Style(
    "IdleText",
    s => s.IdleText,
    (s, v) => s.IdleText = v
  );
  public static readonly KeyViewerFaceField<KeyViewerColor> ActiveText = Style(
    "ActiveText",
    s => s.ActiveText,
    (s, v) => s.ActiveText = v
  );
  public static readonly KeyViewerFaceField<bool> Bold = Style("Bold", s => s.Bold, (s, v) => s.Bold = v);
  public static readonly KeyViewerFaceField<bool> Italic = Style("Italic", s => s.Italic, (s, v) => s.Italic = v);
  public static readonly KeyViewerFaceField<bool> Underline = Style(
    "Underline",
    s => s.Underline,
    (s, v) => s.Underline = v
  );
  public static readonly KeyViewerFaceField<bool> Strikethrough = Style(
    "Strikethrough",
    s => s.Strikethrough,
    (s, v) => s.Strikethrough = v
  );

  // ---- Notes ----

  public static readonly KeyViewerFaceField<bool> NoteOn = Note("NoteOn", n => n.Enabled, (n, v) => n.Enabled = v);
  public static readonly KeyViewerFaceField<bool> NoteGradient = Note(
    "NoteGradient",
    n => n.Gradient,
    (n, v) => n.Gradient = v
  );
  public static readonly KeyViewerFaceField<KeyViewerColor> NoteColor = Note(
    "NoteColor",
    n => n.Color,
    (n, v) => n.Color = v
  );
  public static readonly KeyViewerFaceField<KeyViewerColor> NoteTop = Note(
    "NoteTop",
    n => n.GradientTop,
    (n, v) => n.GradientTop = v
  );
  public static readonly KeyViewerFaceField<KeyViewerColor> NoteBottom = Note(
    "NoteBottom",
    n => n.GradientBottom,
    (n, v) => n.GradientBottom = v
  );
  public static readonly KeyViewerFaceField<int> NoteOpacity = Note(
    "NoteOpacity",
    n => n.Opacity,
    (n, v) => n.Opacity = Mathf.Clamp(v, 0, 100)
  );
  public static readonly KeyViewerFaceField<float> NoteWidth = Note(
    "NoteWidth",
    n => n.Width,
    (n, v) => n.Width = Mathf.Max(0, v)
  );
  public static readonly KeyViewerFaceField<float> NoteRadius = Note(
    "NoteRadius",
    n => n.Radius,
    (n, v) => n.Radius = Mathf.Max(0, v)
  );
  public static readonly KeyViewerFaceField<KeyViewerNoteAlignment> NoteAlignment = Note(
    "NoteAlignment",
    n => n.Alignment,
    (n, v) => n.Alignment = v
  );
  public static readonly KeyViewerFaceField<bool> NoteFitsKey = Note(
    "NoteFitsKey",
    n => n.AutoYCorrection,
    (n, v) => n.AutoYCorrection = v
  );
  public static readonly KeyViewerFaceField<float> NoteOffsetX = Note(
    "NoteOffsetX",
    n => n.OffsetX,
    (n, v) => n.OffsetX = v
  );
  public static readonly KeyViewerFaceField<float> NoteOffsetY = Note(
    "NoteOffsetY",
    n => n.OffsetY,
    (n, v) => n.OffsetY = v
  );
  public static readonly KeyViewerFaceField<KeyViewerColor> NoteBorderColor = Note(
    "NoteBorderColor",
    n => n.BorderColor,
    (n, v) => n.BorderColor = v
  );
  public static readonly KeyViewerFaceField<KeyViewerNoteBorderSide> NoteBorderSide = Note(
    "NoteBorderSide",
    n => n.BorderSide,
    (n, v) => n.BorderSide = v
  );
  public static readonly KeyViewerFaceField<float> NoteBorderWidth = Note(
    "NoteBorderWidth",
    n => n.BorderWidth,
    (n, v) => n.BorderWidth = Mathf.Max(0, v)
  );
  public static readonly KeyViewerFaceField<bool> GlowOn = Note("GlowOn", n => n.Glow, (n, v) => n.Glow = v);
  public static readonly KeyViewerFaceField<KeyViewerColor> GlowColor = Note(
    "GlowColor",
    n => n.GlowColor,
    (n, v) =>
    {
      n.GlowColor = v;
      n.GlowOwnColor = true;
    }
  );
  public static readonly KeyViewerFaceField<float> GlowSize = Note(
    "GlowSize",
    n => n.GlowSize,
    (n, v) => n.GlowSize = Mathf.Max(0, v)
  );

  // ---- Count ----

  public static readonly KeyViewerFaceField<bool> CounterOn = Counter(
    "CounterOn",
    c => c.Enabled,
    (c, v) => c.Enabled = v
  );
  public static readonly KeyViewerFaceField<KeyViewerCounterPlacement> CounterPlacement = Counter(
    "CounterPlacement",
    c => c.Placement,
    (c, v) => c.Placement = v
  );
  public static readonly KeyViewerFaceField<KeyViewerCounterSide> CounterSide = Counter(
    "CounterSide",
    c => c.Side,
    (c, v) => c.Side = v
  );
  public static readonly KeyViewerFaceField<KeyViewerCounterArrangement> CounterArrangement = Counter(
    "CounterArrangement",
    c => c.Arrangement,
    (c, v) => c.Arrangement = v
  );
  public static readonly KeyViewerFaceField<float> CounterGap = Counter("CounterGap", c => c.Gap, (c, v) => c.Gap = v);
  public static readonly KeyViewerFaceField<KeyViewerColor> CounterIdleFill = Counter(
    "CounterIdleFill",
    c => c.IdleFill,
    (c, v) => c.IdleFill = v
  );
  public static readonly KeyViewerFaceField<KeyViewerColor> CounterActiveFill = Counter(
    "CounterActiveFill",
    c => c.ActiveFill,
    (c, v) => c.ActiveFill = v
  );
  public static readonly KeyViewerFaceField<KeyViewerColor> CounterIdleStroke = Counter(
    "CounterIdleStroke",
    c => c.IdleStroke,
    (c, v) => c.IdleStroke = v
  );
  public static readonly KeyViewerFaceField<KeyViewerColor> CounterActiveStroke = Counter(
    "CounterActiveStroke",
    c => c.ActiveStroke,
    (c, v) => c.ActiveStroke = v
  );
  public static readonly KeyViewerFaceField<string> CounterFont = Counter(
    "CounterFont",
    c => c.Font,
    (c, v) => c.Font = v ?? ""
  );
  public static readonly KeyViewerFaceField<float> CounterFontSize = Counter(
    "CounterFontSize",
    c => c.FontSize,
    (c, v) => c.FontSize = v
  );
  public static readonly KeyViewerFaceField<bool> CounterBold = Counter(
    "CounterBold",
    c => c.Bold,
    (c, v) => c.Bold = v
  );
  public static readonly KeyViewerFaceField<bool> CounterItalic = Counter(
    "CounterItalic",
    c => c.Italic,
    (c, v) => c.Italic = v
  );
  public static readonly KeyViewerFaceField<bool> CounterUnderline = Counter(
    "CounterUnderline",
    c => c.Underline,
    (c, v) => c.Underline = v
  );
  public static readonly KeyViewerFaceField<bool> CounterStrikethrough = Counter(
    "CounterStrikethrough",
    c => c.Strikethrough,
    (c, v) => c.Strikethrough = v
  );
  public static readonly KeyViewerFaceField<bool> CounterAnimated = Counter(
    "CounterAnimated",
    c => c.Animated,
    (c, v) => c.Animated = v
  );
  public static readonly KeyViewerFaceField<float> CounterScale = Counter(
    "CounterScale",
    c => c.AnimationScale,
    (c, v) => c.AnimationScale = v
  );
  public static readonly KeyViewerFaceField<int> CounterDuration = Counter(
    "CounterDuration",
    c => c.AnimationDurationMs,
    (c, v) => c.AnimationDurationMs = Mathf.Max(0, v)
  );

  // ---- Ghost key ----

  /// <summary>Whether a key carries a ghost key; on keys only, never on a ghost itself.</summary>
  public static readonly KeyViewerFaceField<bool> GhostOn = new(
    "GhostOn",
    face => face.Key != null && !face.Ghost,
    face => face.Key.Ghost?.Enabled ?? false,
    (face, v) => (face.Key.Ghost ??= new()).Enabled = v
  );

  private static KeyViewerFaceField<T> Place<T>(
    string name,
    Func<KeyViewerKey, T> key,
    Action<KeyViewerKey, T> setKey,
    Func<KeyViewerStat, T> stat,
    Action<KeyViewerStat, T> setStat
  ) =>
    new(
      name,
      face => !face.Ghost,
      face => face.Key != null ? key(face.Key) : stat(face.Stat),
      (face, v) =>
      {
        if (face.Key != null)
          setKey(face.Key, v);
        else
          setStat(face.Stat, v);
      }
    );

  private static KeyViewerFaceField<T> Style<T>(
    string name,
    Func<KeyViewerKeyStyle, T> get,
    Action<KeyViewerKeyStyle, T> set
  ) => new(name, _ => true, face => get(face.Style), (face, v) => set(face.Style, v));

  private static KeyViewerFaceField<T> Note<T>(
    string name,
    Func<KeyViewerNoteStyle, T> get,
    Action<KeyViewerNoteStyle, T> set
  ) => new(name, face => face.Key != null, face => get(face.Note), (face, v) => set(face.Note, v));

  private static KeyViewerFaceField<T> Counter<T>(
    string name,
    Func<KeyViewerCounterStyle, T> get,
    Action<KeyViewerCounterStyle, T> set
  ) => new(name, _ => true, face => get(face.Counter), (face, v) => set(face.Counter, v));
}
