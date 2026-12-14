using Element.Configuration.KeyViewer;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// One thing the column's rows style: a key, the ghost key it carries, or a
/// stat box. Each has a look and words; keys and ghosts also notes and a count.
/// </summary>
internal readonly struct KeyViewerFace
{
  public readonly KeyViewerKey Key;
  public readonly KeyViewerStat Stat;
  public readonly bool Ghost;

  public KeyViewerFace(KeyViewerKey key, bool ghost)
  {
    Key = key;
    Stat = null;
    Ghost = ghost;
  }

  public KeyViewerFace(KeyViewerStat stat)
  {
    Key = null;
    Stat = stat;
    Ghost = false;
  }

  public KeyViewerKeyStyle Style =>
    Ghost ? GhostOf(Key).Style ??= new()
    : Key != null ? Key.Style ??= new()
    : Stat.Style ??= new();

  /// <summary>The notes falling from it; null for a stat, which has none.</summary>
  public KeyViewerNoteStyle Note =>
    Ghost ? GhostOf(Key).Note ??= new()
    : Key != null ? Key.Note ??= new()
    : null;

  public KeyViewerCounterStyle Counter =>
    Ghost ? GhostOf(Key).Counter ??= new()
    : Key != null ? Key.Counter ??= new()
    : Stat.Counter ??= new();

  private static KeyViewerGhost GhostOf(KeyViewerKey key) => key.Ghost ??= new();
}
