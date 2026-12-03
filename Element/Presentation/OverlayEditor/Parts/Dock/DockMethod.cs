namespace Element.Presentation.OverlayEditor.Parts.Dock;

// The input method the dock shows: what the picked piece is edited with.
internal enum DockMethod
{
  /// <summary>Nothing is picked.</summary>
  Rest,

  /// <summary>Numbers: the keypad.</summary>
  Keypad,

  /// <summary>Words: typed on the keyboard.</summary>
  Words,

  /// <summary>True or false, picked or still to put in: its two keys.</summary>
  Switch,

  /// <summary>A comparison: the six of them.</summary>
  Compare,

  /// <summary>A function: its slots, drawn the way that function reads best, each a click away.</summary>
  Function,

  /// <summary>A solid color: the color picker, standing in the keypad's place.</summary>
  Color,

  /// <summary>A gradient: its bigger tool opens in the column above; the place stays clear.</summary>
  Gradient,

  /// <summary>A font field: the font list, standing in the keypad's place.</summary>
  Fonts,

  /// <summary>A point of the element (where it grows from): the nine points and Auto.</summary>
  Points,

  /// <summary>An image: the pictures of the Images folder, adding more, and how the image looks (fit, tint).</summary>
  Images,

  /// <summary>A time: the keypad with a colon, typing hours, minutes and seconds.</summary>
  Time,

  /// <summary>A key: one key cap that takes the next key pressed on the keyboard.</summary>
  Key,

  /// <summary>A storage's first value, empty: a key for each type it can hold.</summary>
  Kinds,

  /// <summary>Another element's storage, to pick: the elements, each with its storages.</summary>
  Storages,
}
