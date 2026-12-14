namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>A page of the column; the rows for what is picked are <see cref="Rows"/>.</summary>
internal enum KeyViewerColumnPage
{
  Rows,

  /// <summary>X, Y, width and height.</summary>
  Place,

  /// <summary>Background, border, corners and pictures.</summary>
  Look,

  /// <summary>The pictures for each state, under the look.</summary>
  Images,

  /// <summary>The words: what they say, font, size, colors, style.</summary>
  Words,

  /// <summary>The notes rising from a key.</summary>
  Notes,

  /// <summary>The count on a key.</summary>
  Counter,

  /// <summary>A key's ghost key; its pages are these same pages for the ghost.</summary>
  Ghost,

  /// <summary>Nothing picked: the viewer's own notes.</summary>
  ViewerNotes,

  /// <summary>Nothing picked: a key or a stat to add.</summary>
  Add,
}
