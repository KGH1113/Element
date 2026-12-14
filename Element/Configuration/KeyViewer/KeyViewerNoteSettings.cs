using System;

namespace Element.Configuration.KeyViewer;

/// <summary>
/// How the notes rain above the keys: ElementNote's 레이닝 settings, with its
/// names and defaults. Lengths are in 1080p pixels.
/// </summary>
[Serializable]
[CopiedInPlace]
public sealed class KeyViewerNoteSettings
{
  public const int MinSpeed = 70;
  public const int MaxSpeed = 9999;
  public const int MinTrackHeight = 20;
  public const int MaxTrackHeight = 2000;
  public const int MaxFade = 500;

  /// <summary>How fast notes travel, in pixels a second.</summary>
  public int Speed = 450;

  /// <summary>How far above the keys notes travel before they vanish.</summary>
  public int TrackHeight = 300;

  /// <summary>Notes fall toward the keys instead of rising away from them.</summary>
  public bool Reverse;

  /// <summary>How far notes fade out at the track's top and bottom while rising.</summary>
  public int FadeTop = 50;
  public int FadeBottom;

  /// <summary>The same fades while <see cref="Reverse"/> is on.</summary>
  public int ReverseFadeTop;
  public int ReverseFadeBottom = 50;

  /// <summary>A tap shorter than <see cref="ShortNoteThresholdMs"/> shows as a note of at least this length.</summary>
  public bool DelayedNotes;
  public int ShortNoteThresholdMs = 50;
  public int ShortNoteMinLength = 30;

  /// <summary>How long a key waits before it lights up, so the key and its note line up on stream.</summary>
  public int KeyDisplayDelayMs;

  /// <summary>The fade at the top and bottom for the direction notes travel now.</summary>
  public int ActiveFadeTop => Reverse ? ReverseFadeTop : FadeTop;
  public int ActiveFadeBottom => Reverse ? ReverseFadeBottom : FadeBottom;

  public KeyViewerNoteSettings Clone() => (KeyViewerNoteSettings)MemberwiseClone();

  public bool SameAs(KeyViewerNoteSettings other) =>
    other != null
    && Speed == other.Speed
    && TrackHeight == other.TrackHeight
    && Reverse == other.Reverse
    && FadeTop == other.FadeTop
    && FadeBottom == other.FadeBottom
    && ReverseFadeTop == other.ReverseFadeTop
    && ReverseFadeBottom == other.ReverseFadeBottom
    && DelayedNotes == other.DelayedNotes
    && ShortNoteThresholdMs == other.ShortNoteThresholdMs
    && ShortNoteMinLength == other.ShortNoteMinLength
    && KeyDisplayDelayMs == other.KeyDisplayDelayMs;
}
