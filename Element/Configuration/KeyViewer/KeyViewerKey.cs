using System;

namespace Element.Configuration.KeyViewer;

/// <summary>
/// One key box of a key viewer: the key it shows, where it sits in the
/// viewer (1080p pixels from the viewer's top left, like ElementNote's dx/dy)
/// and how it, its notes and its press count look.
/// </summary>
[Serializable]
[CopiedInPlace]
public sealed class KeyViewerKey
{
  /// <summary>Stays the same while the key is moved or restyled; press counts are kept by it.</summary>
  public string Id = string.Empty;

  /// <summary>
  /// The key, by its ElementNote name (such as "LEFT CTRL"). Keys pressed
  /// together are joined with "+", keys that each count with "|".
  /// </summary>
  public string Binding = string.Empty;

  /// <summary>The label; empty shows the key's name.</summary>
  public string DisplayText = string.Empty;

  /// <summary>The name in the editor's layer list; empty uses the label.</summary>
  public string LayerName = string.Empty;

  public float X;
  public float Y;
  public float Width = 60;
  public float Height = 60;

  /// <summary>Degrees clockwise, -180 to 180.</summary>
  public float Rotation;

  /// <summary>Hidden from the viewer while kept in the editor.</summary>
  public bool Hidden;

  /// <summary>The key limiter lets this key through.</summary>
  public bool LimiterExcluded;

  public KeyViewerKeyStyle Style = new();
  public KeyViewerNoteStyle Note = new();
  public KeyViewerCounterStyle Counter = new();
  public KeyViewerGhost Ghost = new();

  public KeyViewerKey Clone() =>
    new()
    {
      Id = KeyViewerCopy.Text(Id),
      Binding = KeyViewerCopy.Text(Binding),
      DisplayText = KeyViewerCopy.Text(DisplayText),
      LayerName = KeyViewerCopy.Text(LayerName),
      X = X,
      Y = Y,
      Width = Width,
      Height = Height,
      Rotation = Rotation,
      Hidden = Hidden,
      LimiterExcluded = LimiterExcluded,
      Style = (Style ?? new()).Clone(),
      Note = (Note ?? new()).Clone(),
      Counter = (Counter ?? new()).Clone(),
      Ghost = (Ghost ?? new()).Clone(),
    };

  public bool SameAs(KeyViewerKey other) =>
    other != null
    && KeyViewerCopy.Text(Id) == KeyViewerCopy.Text(other.Id)
    && KeyViewerCopy.Text(Binding) == KeyViewerCopy.Text(other.Binding)
    && KeyViewerCopy.Text(DisplayText) == KeyViewerCopy.Text(other.DisplayText)
    && KeyViewerCopy.Text(LayerName) == KeyViewerCopy.Text(other.LayerName)
    && X == other.X
    && Y == other.Y
    && Width == other.Width
    && Height == other.Height
    && Rotation == other.Rotation
    && Hidden == other.Hidden
    && LimiterExcluded == other.LimiterExcluded
    && (Style?.SameAs(other.Style) ?? other.Style == null)
    && (Note?.SameAs(other.Note) ?? other.Note == null)
    && (Counter?.SameAs(other.Counter) ?? other.Counter == null)
    && (Ghost?.SameAs(other.Ghost) ?? other.Ghost == null);
}
