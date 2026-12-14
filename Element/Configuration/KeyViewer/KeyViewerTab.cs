using System;
using System.Collections.Generic;

namespace Element.Configuration.KeyViewer;

/// <summary>
/// One key viewer, like an ElementNote tab: its keys and stat boxes, drawn in
/// list order (back to front), and the notes' settings when it keeps its own.
/// </summary>
[Serializable]
[CopiedInPlace]
public sealed class KeyViewerTab
{
  public const int MaxNameLength = 10;

  public string Id = string.Empty;
  public string Name = string.Empty;
  public KeyViewerLimb Limb = KeyViewerLimb.Hand;

  public List<KeyViewerKey> Keys = new();
  public List<KeyViewerStat> Stats = new();

  /// <summary>The viewer's notes follow <see cref="Notes"/> instead of the shared settings.</summary>
  public bool OwnNotes;
  public KeyViewerNoteSettings Notes = new();

  /// <summary>The notes' settings this viewer uses: its own or <paramref name="shared"/>.</summary>
  public KeyViewerNoteSettings NotesOr(KeyViewerNoteSettings shared) => OwnNotes && Notes != null ? Notes : shared;

  public KeyViewerTab Clone() =>
    new()
    {
      Id = KeyViewerCopy.Text(Id),
      Name = KeyViewerCopy.Text(Name),
      Limb = Limb,
      Keys = KeyViewerCopy.Clone(Keys, key => key.Clone()),
      Stats = KeyViewerCopy.Clone(Stats, stat => stat.Clone()),
      OwnNotes = OwnNotes,
      Notes = (Notes ?? new()).Clone(),
    };

  public bool SameAs(KeyViewerTab other) =>
    other != null
    && KeyViewerCopy.Text(Id) == KeyViewerCopy.Text(other.Id)
    && KeyViewerCopy.Text(Name) == KeyViewerCopy.Text(other.Name)
    && Limb == other.Limb
    && KeyViewerCopy.Same(Keys, other.Keys, (a, b) => a.SameAs(b))
    && KeyViewerCopy.Same(Stats, other.Stats, (a, b) => a.SameAs(b))
    && OwnNotes == other.OwnNotes
    && (Notes?.SameAs(other.Notes) ?? other.Notes == null);
}
