using Element.Configuration.KeyViewer;
using Newtonsoft.Json.Linq;

namespace Element.Infrastructure.Storage.KeyViewer;

/// <summary>Resolve global settings first. Importing a viewer never changes other layouts' shared rain.</summary>
internal static class NotePresetNotes
{
  public static KeyViewerNoteSettings Track(JObject shared, JObject local)
  {
    var notes = new KeyViewerNoteSettings();
    Apply(notes, shared);
    Apply(notes, local);
    return notes;
  }

  private static void Apply(KeyViewerNoteSettings n, JObject source)
  {
    if (source == null)
      return;
    n.Speed = source["speed"].Whole(n.Speed, KeyViewerNoteSettings.MinSpeed, KeyViewerNoteSettings.MaxSpeed);
    n.TrackHeight = source["trackHeight"]
      .Whole(n.TrackHeight, KeyViewerNoteSettings.MinTrackHeight, KeyViewerNoteSettings.MaxTrackHeight);
    n.Reverse = source["reverse"].Flag(n.Reverse);
    n.DelayedNotes = source["delayedNoteEnabled"].Flag(n.DelayedNotes);
    n.ShortNoteThresholdMs = source["shortNoteThresholdMs"].Whole(n.ShortNoteThresholdMs, 0, 1000);
    n.ShortNoteMinLength = source["shortNoteMinLengthPx"].Whole(n.ShortNoteMinLength, 0, 500);
    n.KeyDisplayDelayMs = source["keyDisplayDelayMs"].Whole(n.KeyDisplayDelayMs, 0, 1000);
    // Older files saved one named fade for both directions. Explicit pixel distances take precedence.
    string fade = source["fadePosition"].Text();
    if (
      fade.Length > 0
      && !source["fadeTopPx"].Present()
      && !source["fadeBottomPx"].Present()
      && !source["reverseFadeTopPx"].Present()
      && !source["reverseFadeBottomPx"].Present()
    )
    {
      n.FadeTop = fade is "top" or "both" or "auto" ? 50 : 0;
      n.FadeBottom = fade is "bottom" or "both" ? 50 : 0;
      n.ReverseFadeTop = fade is "top" or "both" ? 50 : 0;
      n.ReverseFadeBottom = fade is "bottom" or "both" or "auto" ? 50 : 0;
    }
    n.FadeTop = source["fadeTopPx"].Whole(n.FadeTop, 0, KeyViewerNoteSettings.MaxFade);
    n.FadeBottom = source["fadeBottomPx"].Whole(n.FadeBottom, 0, KeyViewerNoteSettings.MaxFade);
    n.ReverseFadeTop = source["reverseFadeTopPx"].Whole(n.ReverseFadeTop, 0, KeyViewerNoteSettings.MaxFade);
    n.ReverseFadeBottom = source["reverseFadeBottomPx"].Whole(n.ReverseFadeBottom, 0, KeyViewerNoteSettings.MaxFade);
  }

  public static KeyViewerNoteStyle Read(JObject p, NotePresetStyle style, bool rain)
  {
    var note = new KeyViewerNoteStyle
    {
      Enabled = rain && p["noteEffectEnabled"].Flag(true),
      Opacity = p["noteOpacity"].Whole(90, 0, 100),
      OpacityTop = p["noteOpacityTop"].Whole(KeyViewerNoteStyle.SameOpacity, 0, 100),
      OpacityBottom = p["noteOpacityBottom"].Whole(KeyViewerNoteStyle.SameOpacity, 0, 100),
      Width = p["noteWidth"].Number(0, 0, 2000),
      Alignment = p["noteAlignment"].Text() switch
      {
        "left" => KeyViewerNoteAlignment.Left,
        "right" => KeyViewerNoteAlignment.Right,
        _ => KeyViewerNoteAlignment.Center,
      },
      Radius = p["noteBorderRadius"].Number(2, 0, 1000),
      BorderWidth = p["noteBorderWidth"].Number(0, 0, 10),
      BorderOpacity = p["noteBorderOpacity"].Whole(100, 0, 100),
      BorderSide = p["noteBorderSide"].Text() switch
      {
        "vertical" => KeyViewerNoteBorderSide.Vertical,
        "horizontal" => KeyViewerNoteBorderSide.Horizontal,
        _ => KeyViewerNoteBorderSide.All,
      },
      Glow = p["noteGlowEnabled"].Flag(),
      GlowSize = p["noteGlowSize"].Number(20, 0, 60),
      GlowOpacity = p["noteGlowOpacity"].Whole(70, 0, 100),
      GlowOpacityTop = p["noteGlowOpacityTop"].Whole(KeyViewerNoteStyle.SameOpacity, 0, 100),
      GlowOpacityBottom = p["noteGlowOpacityBottom"].Whole(KeyViewerNoteStyle.SameOpacity, 0, 100),
      GlowOwnColor =
        !p["noteGlowSyncPaint"].Flag() && (p["noteGlowColor"].Present() || p["noteGlowGradient"].Present()),
      AutoYCorrection = p["noteAutoYCorrection"].Flag(true),
      OffsetX = p["noteOffsetX"].Number(0, -1000, 1000),
      OffsetY = p["noteOffsetY"].Number(0, -1000, 1000),
    };
    note.BorderColor = style.Paint(p, "noteBorderColor", note.BorderColor.Custom);
    note.Gradient = style.Gradient(p, "note", ref note.Color, out note.GradientTop, out note.GradientBottom);
    note.GlowGradient = style.Gradient(
      p,
      "noteGlow",
      ref note.GlowColor,
      out note.GlowGradientTop,
      out note.GlowGradientBottom
    );
    return note;
  }
}
