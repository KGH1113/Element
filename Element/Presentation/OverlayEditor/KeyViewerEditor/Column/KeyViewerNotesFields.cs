using Element.Configuration.KeyViewer;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>A viewer's notes as its page edits them, each kept within what the notes can draw.</summary>
internal static class KeyViewerNotesFields
{
  public static readonly KeyViewerNotesField<int> Speed = new(
    "Speed",
    n => n.Speed,
    (n, v) => n.Speed = Mathf.Clamp(v, KeyViewerNoteSettings.MinSpeed, KeyViewerNoteSettings.MaxSpeed)
  );

  public static readonly KeyViewerNotesField<int> TrackHeight = new(
    "TrackHeight",
    n => n.TrackHeight,
    (n, v) => n.TrackHeight = Mathf.Clamp(v, KeyViewerNoteSettings.MinTrackHeight, KeyViewerNoteSettings.MaxTrackHeight)
  );

  public static readonly KeyViewerNotesField<bool> Reverse = new("Reverse", n => n.Reverse, (n, v) => n.Reverse = v);

  /// <summary>The fade at the far end, where notes go away: the top, or the bottom while they fall down.</summary>
  public static readonly KeyViewerNotesField<int> FadeFar = new(
    "FadeFar",
    n => n.Reverse ? n.ReverseFadeBottom : n.FadeTop,
    (n, v) =>
    {
      v = Mathf.Clamp(v, 0, KeyViewerNoteSettings.MaxFade);
      if (n.Reverse)
        n.ReverseFadeBottom = v;
      else
        n.FadeTop = v;
    }
  );

  /// <summary>The fade at the keys' end, where notes start.</summary>
  public static readonly KeyViewerNotesField<int> FadeNear = new(
    "FadeNear",
    n => n.Reverse ? n.ReverseFadeTop : n.FadeBottom,
    (n, v) =>
    {
      v = Mathf.Clamp(v, 0, KeyViewerNoteSettings.MaxFade);
      if (n.Reverse)
        n.ReverseFadeTop = v;
      else
        n.FadeBottom = v;
    }
  );

  public static readonly KeyViewerNotesField<int> ShortNoteMs = new(
    "ShortNoteMs",
    n => n.ShortNoteThresholdMs,
    (n, v) => n.ShortNoteThresholdMs = Mathf.Max(0, v)
  );

  public static readonly KeyViewerNotesField<int> ShortNoteLength = new(
    "ShortNoteLength",
    n => n.ShortNoteMinLength,
    (n, v) => n.ShortNoteMinLength = Mathf.Max(0, v)
  );

  public static readonly KeyViewerNotesField<bool> DelayedNotes = new(
    "DelayedNotes",
    n => n.DelayedNotes,
    (n, v) => n.DelayedNotes = v
  );

  public static readonly KeyViewerNotesField<int> KeyDelayMs = new(
    "KeyDelayMs",
    n => n.KeyDisplayDelayMs,
    (n, v) => n.KeyDisplayDelayMs = Mathf.Max(0, v)
  );
}
