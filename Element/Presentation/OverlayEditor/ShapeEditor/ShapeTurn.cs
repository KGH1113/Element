using Element.Configuration.Overlay;
using Element.Presentation.OverlayEditor.Parts;

namespace Element.Presentation.OverlayEditor.ShapeEditor;

/// <summary>
/// How the shape is turned, on the shape like its size: its rotation (a
/// number over it, which takes values like any) and its two flips (buttons
/// beside that number). They turn what is drawn around the box's middle;
/// where the element sits stays as it is.
/// </summary>
internal sealed class ShapeTurn
{
  public const string RotationKey = "rotation";

  private readonly IShapeEditorActions _editor;
  private readonly IShapeEditorContext _context;
  private readonly EditorHistory<OverlayShapeSettings> _history;

  public ShapeTurn(IShapeEditorActions editor, IShapeEditorContext context, EditorHistory<OverlayShapeSettings> history)
  {
    _editor = editor;
    _context = context;
    _history = history;
  }

  /// <summary>Flips the shape left to right, or back; a step of its own to undo.</summary>
  public void FlipAcross() => Flip(true);

  /// <summary>Flips the shape upside down, or back; a step of its own to undo.</summary>
  public void FlipDown() => Flip(false);

  private void Flip(bool across)
  {
    _editor.CloseOpen();
    _history.Break();
    _history.Remember((string)null);
    OverlayShapeSettings shape = _context.Shape;
    if (across)
      shape.FlipX = !shape.FlipX;
    else
      shape.FlipY = !shape.FlipY;
    _history.Break();
    _editor.Render();
  }
}
