using System.Collections.Generic;
using Element.Domain.KeyViewer;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>
/// What the editor's canvas shows: the keys pressed while it is open, plus a
/// key held lit while its pressed color is being picked.
/// </summary>
internal sealed class KeyViewerPreviewLive : IKeyViewerLive
{
  private readonly HashSet<int> _shown = new();
  private int _shownRevision;

  public KeyViewerPlay Play { get; set; }

  public double Now => Play?.Now ?? 0;

  public int Revision => (Play?.Revision ?? 0) + _shownRevision;

  /// <summary>Lights <paramref name="key"/> as if held, or lets it go.</summary>
  public void Show(int key, bool pressed)
  {
    if (pressed ? _shown.Add(key) : _shown.Remove(key))
      _shownRevision++;
  }

  public void ClearShown()
  {
    if (_shown.Count == 0)
      return;
    _shown.Clear();
    _shownRevision++;
  }

  public bool IsDown(int key) => _shown.Contains(key) || (Play?.IsDown(key) ?? false);

  public bool GhostDown(int key) => Play?.GhostDown(key) ?? false;

  public bool ShowsGhost(int key) => !_shown.Contains(key) && (Play?.ShowsGhost(key) ?? false);

  public int Count(int key) => Play?.Count(key) ?? 0;

  public int GhostCount(int key) => Play?.GhostCount(key) ?? 0;

  public double CountedAt(int key) => Play?.CountedAt(key) ?? -1;

  public double GhostCountedAt(int key) => Play?.GhostCountedAt(key) ?? -1;

  public double Stat(int stat) => Play?.Stat(stat) ?? 0;

  public int NoteCount => Play?.NoteCount ?? 0;

  public KeyViewerNote Note(int index) => Play.Note(index);
}
