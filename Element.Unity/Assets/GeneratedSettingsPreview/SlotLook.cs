namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions
{

// How one of a function's slots shows what it holds, in the function's input method.
internal enum SlotLook : byte
{
  /// <summary>Nothing in it yet: its type's mark and its name.</summary>
  Empty,

  /// <summary>Its values as pills.</summary>
  Chips,

  /// <summary>One number or word of its own, written large.</summary>
  Big,

  /// <summary>One color: the color itself, large, over its name.</summary>
  Color,
}

}
