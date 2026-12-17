namespace Element.Domain.KeyViewer;

/// <summary>
/// What one key viewer shows now: which keys are down, how often each was
/// pressed, its stats and the notes rising from its keys. The play side fills
/// it from presses and releases; the drawing side reads it once a frame.
/// Indexes are those of the viewer's <c>KeyViewerTab.Keys</c> and <c>Stats</c>.
/// </summary>
internal interface IKeyViewerLive
{
  /// <summary>The overlay clock's time this state was last advanced to, in seconds.</summary>
  double Now { get; }

  /// <summary>
  /// Changes when a key, counter or numeric readout needs redrawing. Notes
  /// and graphs advance independently each frame.
  /// </summary>
  int Revision { get; }

  /// <summary>Whether the key is held now, its delay for display included.</summary>
  bool IsDown(int key);

  /// <summary>Whether the key's ghost is held now.</summary>
  bool GhostDown(int key);

  /// <summary>Whether the spot shows the ghost: of the key and its ghost, the ghost was pressed last.</summary>
  bool ShowsGhost(int key);

  int Count(int key);

  int GhostCount(int key);

  /// <summary>When the key's count last went up, for the counter's little bounce; negative when never.</summary>
  double CountedAt(int key);

  double GhostCountedAt(int key);

  /// <summary>The value a stat shows: presses in the last second, their average or peak, or the viewer's total.</summary>
  double Stat(int stat);

  /// <summary>Notes on screen now, back to front by key layer and oldest first within a layer.</summary>
  int NoteCount { get; }

  KeyViewerNote Note(int index);
}
