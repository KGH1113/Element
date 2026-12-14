using System;

namespace Element.Configuration.KeyViewer;

/// <summary>
/// A second key that lights up the same box: while it is held the box takes
/// this look, notes and count instead of its owner's. It sits where its owner
/// does, at the owner's size, and the key limiter never counts it.
/// </summary>
[Serializable]
[CopiedInPlace]
public sealed class KeyViewerGhost
{
  public bool Enabled;

  /// <summary>The key, by its ElementNote name (such as "LEFT CTRL"); empty for none.</summary>
  public string Binding = string.Empty;

  /// <summary>The label while it is held; empty shows the ghost key's own name.</summary>
  public string DisplayText = string.Empty;

  public KeyViewerKeyStyle Style = new();
  public KeyViewerNoteStyle Note = new();
  public KeyViewerCounterStyle Counter = new();

  /// <summary>Whether it lights the box for <paramref name="ownerBinding"/>: on, set, and not the owner's own key.</summary>
  public bool IsActiveFor(string ownerBinding) => Enabled && !string.IsNullOrEmpty(Binding) && Binding != ownerBinding;

  public KeyViewerGhost Clone() =>
    new()
    {
      Enabled = Enabled,
      Binding = KeyViewerCopy.Text(Binding),
      DisplayText = KeyViewerCopy.Text(DisplayText),
      Style = (Style ?? new()).Clone(),
      Note = (Note ?? new()).Clone(),
      Counter = (Counter ?? new()).Clone(),
    };

  public bool SameAs(KeyViewerGhost other) =>
    other != null
    && Enabled == other.Enabled
    && KeyViewerCopy.Text(Binding) == KeyViewerCopy.Text(other.Binding)
    && KeyViewerCopy.Text(DisplayText) == KeyViewerCopy.Text(other.DisplayText)
    && (Style?.SameAs(other.Style) ?? other.Style == null)
    && (Note?.SameAs(other.Note) ?? other.Note == null)
    && (Counter?.SameAs(other.Counter) ?? other.Counter == null);
}
