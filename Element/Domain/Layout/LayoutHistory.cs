using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;

namespace Element.Domain.Layout;

/// <summary>The layout editor's undo: whole layouts, one step per finished edit, at most 64 kept.</summary>
internal sealed class LayoutHistory
{
  private readonly UndoStack<LayoutSnapshot> _steps = new(63);
  private LayoutSnapshot _current;
  private List<OverlayStorageSettings> _storages;
  public bool CanUndo => _steps.CanUndo;

  /// <summary>Goes up each time the layout it holds changes: a new step, an undo, a redo or a reset.</summary>
  public int Version { get; private set; }
  public bool CanRedo => _steps.CanRedo;

  public void Reset(
    IEnumerable<OverlayLayoutSettings> values,
    KeyViewerSnapshot viewers = null,
    List<OverlayStorageSettings> storages = null
  )
  {
    _storages = storages;
    _steps.Clear();
    _current = new LayoutSnapshot(values, viewers, _storages);
    Version++;
  }

  public void BeforeStorageEdit() => _current?.RememberValues(_storages);

  /// <summary>A step for what changed since the last one; nothing when the layout is the same.</summary>
  public void Commit(IEnumerable<OverlayLayoutSettings> values, KeyViewerSnapshot viewers = null)
  {
    LayoutSnapshot next = new(values, viewers ?? _current?.Viewers, _storages);
    if (_current == null)
    {
      _current = next;
      return;
    }
    if (_current.Matches(next))
      return;
    _steps.Push(_current);
    _current = next;
    Version++;
  }

  public KeyViewerSnapshot Undo(IList<OverlayLayoutSettings> values)
  {
    if (CanUndo)
      BeforeStorageEdit();
    if (_steps.Undo(_current, out LayoutSnapshot state))
    {
      (_current = state).Restore(values, _storages);
      Version++;
      return state.Viewers;
    }
    return null;
  }

  public KeyViewerSnapshot Redo(IList<OverlayLayoutSettings> values)
  {
    if (CanRedo)
      BeforeStorageEdit();
    if (_steps.Redo(_current, out LayoutSnapshot state))
    {
      (_current = state).Restore(values, _storages);
      Version++;
      return state.Viewers;
    }
    return null;
  }
}
