namespace Element.Presentation.OverlayEditor.Parts.Dock.Line;

/// <summary>How a piece is laid out on the dock's line.</summary>
internal enum LinePieceKind
{
  /// <summary>A value as a chip: its mark (or swatch) and what it says.</summary>
  Chip,

  /// <summary>+ − × ÷ between numbers.</summary>
  Operator,

  /// <summary>A calculation inside a text, boxed.</summary>
  Group,

  /// <summary>A function laid out: its mark and name, then its slots, each a click away.</summary>
  Function,
}
