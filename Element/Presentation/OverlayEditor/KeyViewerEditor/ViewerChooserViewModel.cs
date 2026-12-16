using System;
using ElementUI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal sealed class ViewerChooserViewModel : ViewModel
{
  public readonly State<int> Placements = new(0);
  public readonly State<string> Name = new("");
  public readonly State<bool> CanUndo = new(false),
    CanRedo = new(false),
    Testing = new(false);
  public readonly Command Choose,
    New,
    Duplicate,
    Undo,
    Redo,
    Test;

  public ViewerChooserViewModel(Action choose, Action create, Action duplicate, Action<bool> move, Action test)
  {
    Choose = Command(choose);
    New = Command(create);
    Duplicate = Command(duplicate);
    Undo = Command(() => move(false), canExecute: Computed(() => CanUndo.Value && !Testing.Value));
    Redo = Command(() => move(true), canExecute: Computed(() => CanRedo.Value && !Testing.Value));
    Test = Command(test);
  }
}
