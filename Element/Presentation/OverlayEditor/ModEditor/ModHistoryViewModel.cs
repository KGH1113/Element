using System;
using ElementUI;

namespace Element.Presentation.OverlayEditor.ModEditor;

/// <summary>Undo and Redo on a mod's editing screen, for its Undo and Redo parts.</summary>
internal sealed class ModHistoryViewModel : ViewModel
{
  public ModHistoryViewModel(Action undo, Action redo)
  {
    Undo = Command(undo, canExecute: Computed(() => CanUndo.Value));
    Redo = Command(redo, canExecute: Computed(() => CanRedo.Value));
  }

  public readonly State<bool> CanUndo = new(false);

  public readonly State<bool> CanRedo = new(false);

  public Command Undo { get; }

  public Command Redo { get; }
}
