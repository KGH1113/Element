namespace Element.Presentation.OverlayEditor.Parts.Dock;

// The input method the dock shows: what the picked piece is edited with.
internal enum DockMethod
{
  /// <summary>Nothing is picked.</summary>
  Rest,

  /// <summary>Numbers: the keypad.</summary>
  Keypad,

  /// <summary>A value with decimals: its own number at each count of them, and the operators.</summary>
  Digits,

  /// <summary>Words: typed on the keyboard.</summary>
  Words,

  /// <summary>True or false.</summary>
  Switch,

  /// <summary>A comparison: the six of them.</summary>
  Compare,

  /// <summary>A condition: its five slots, one under another, each a click away.</summary>
  Condition,

  /// <summary>A solid color: the color picker, standing in the keypad's place.</summary>
  Color,

  /// <summary>A gradient: its bigger tool opens in the column above; the place stays clear.</summary>
  Gradient,

  /// <summary>A font field: the font list, standing in the keypad's place.</summary>
  Fonts,

  /// <summary>A point of the element (where it grows from): the nine points and Auto.</summary>
  Points,

  /// <summary>An image: the pictures of the Images folder, and adding more.</summary>
  Images,

  /// <summary>How an image sits in its box: three keys, each drawing it so.</summary>
  Fit,
}
