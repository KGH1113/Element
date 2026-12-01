using System.Collections.Generic;
using Element.Application.Layout;
using Element.Presentation.OverlayEditor.Canvas.Toolbar;
using Element.Presentation.OverlayEditor.Kinds;
using Element.Presentation.OverlayEditor.Parts;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Canvas
{

/// <summary>
/// The canvas's keys: Tab through elements, undo and redo, delete, select
/// all, group and ungroup, front and back, Enter to edit, arrows to move and
/// + or − to scale. While a level is played they need Cmd/Ctrl, so rhythm
/// keys keep reaching the game.
/// </summary>
internal sealed class CanvasKeyboardInput
{
  private readonly CanvasSession _session;
  private readonly CanvasSelection _selection;
  private readonly CanvasDragInput _drag;
  private readonly ToolbarPanel _toolbar;
  private readonly ElementKinds _kinds;
  private readonly ICanvasActions _canvas;

  public CanvasKeyboardInput(
    CanvasSession session,
    CanvasSelection selection,
    CanvasDragInput drag,
    ToolbarPanel toolbar,
    ElementKinds kinds,
    ICanvasActions canvas
  )
  {
    _session = session;
    _selection = selection;
    _drag = drag;
    _toolbar = toolbar;
    _kinds = kinds;
    _canvas = canvas;
  }

  public void Handle()
  {
    List<CanvasFrame> frames = _session.Frames;
    if (_drag.Active || _toolbar.Dragging || frames.Count == 0)
      return;
    bool gameplay = CanvasSession.GameplayActive;
    if (gameplay && !EditorKeys.CommandHeld)
      return;
    if (EditorKeys.Pressed(KeyCode.Tab) && !EditorKeys.AltHeld)
    {
      int direction = EditorKeys.ShiftHeld ? -1 : 1;
      for (int count = 0; count < frames.Count; count++)
      {
        _selection.Selected = (_selection.Selected + direction + frames.Count) % frames.Count;
        IOverlayLayoutTarget next = frames[_selection.Selected].Target;
        if (next.Available && next.Enabled)
          break;
      }
    }
    if (EditorKeys.CommandHeld && EditorKeys.Pressed(KeyCode.Z))
    {
      if (EditorKeys.ShiftHeld)
        _canvas.Redo();
      else
        _canvas.Undo();
      return;
    }
    if (EditorKeys.CommandHeld && EditorKeys.Pressed(KeyCode.Y))
    {
      _canvas.Redo();
      return;
    }
    if (EditorKeys.CommandHeld && (EditorKeys.Pressed(KeyCode.Delete) || EditorKeys.Pressed(KeyCode.Backspace)))
    {
      _canvas.Delete();
      return;
    }
    if (EditorKeys.CommandHeld && EditorKeys.Pressed(KeyCode.A))
    {
      _selection.SelectAll();
      return;
    }
    if (!_selection.HasSelection)
      return;
    // Cmd/Ctrl + G groups, with Shift ungroups; Cmd/Ctrl + ] and [ bring
    // forward and send back, with Shift to the very front or back.
    if (EditorKeys.CommandHeld && EditorKeys.Pressed(KeyCode.G))
    {
      if (EditorKeys.ShiftHeld)
        _canvas.Ungroup();
      else
        _canvas.Group();
      return;
    }
    if (EditorKeys.CommandHeld && (EditorKeys.Pressed(KeyCode.RightBracket) || EditorKeys.Pressed(KeyCode.LeftBracket)))
    {
      _canvas.Arrange(EditorKeys.Pressed(KeyCode.RightBracket), EditorKeys.ShiftHeld);
      return;
    }
    // Enter edits one element; it has no meaning for several.
    if (!gameplay && !_selection.Multi && EditorKeys.EnterPressed && _kinds.Edit(frames[_selection.Selected].Target))
      return;
    float step = EditorKeys.ShiftHeld ? 10f : 1f;
    float dx =
      EditorKeys.Pressed(KeyCode.LeftArrow) ? -step
      : EditorKeys.Pressed(KeyCode.RightArrow) ? step
      : 0f;
    float dy =
      EditorKeys.Pressed(KeyCode.UpArrow) ? -step
      : EditorKeys.Pressed(KeyCode.DownArrow) ? step
      : 0f;
    if (dx != 0f || dy != 0f)
      _drag.Nudge(dx, dy);
    // Elements sized in their editor don't scale; + and − scale the rest, one at a time.
    bool scalable = !_selection.Multi && !_kinds.SizedInEditor(frames[_selection.Selected].Target);
    bool grow =
      scalable
      && (
        EditorKeys.Pressed(KeyCode.Equals) || EditorKeys.Pressed(KeyCode.Plus) || EditorKeys.Pressed(KeyCode.KeypadPlus)
      );
    bool shrink = scalable && (EditorKeys.Pressed(KeyCode.Minus) || EditorKeys.Pressed(KeyCode.KeypadMinus));
    if (grow || shrink)
    {
      float ratio = grow ? 1.02f : 1f / 1.02f;
      if (step > 1f)
        ratio = grow ? 1.1f : 1f / 1.1f;
      _toolbar.ViewModel.ScaleBy(ratio);
    }
    if (dx != 0 || dy != 0 || grow || shrink)
      _session.Commit();
  }
}

}
