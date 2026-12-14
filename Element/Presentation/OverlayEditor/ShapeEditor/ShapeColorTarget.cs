namespace Element.Presentation.OverlayEditor.ShapeEditor;

// The color the shape editor's picker is open on.
internal enum ShapeColorTarget
{
  Fill,
  Stroke,

  /// <summary>An image fill's tint.</summary>
  Tint,

  /// <summary>The shadow under the shape.</summary>
  Shadow,
}
