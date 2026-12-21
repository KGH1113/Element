namespace Element.Domain.Overlay.Variables;

// What a variable holds, and what a value gives. Values of different types
// can't be calculated together; a variable only takes what its type allows.
internal enum OverlayValueType
{
  /// <summary>Anything, side by side as it shows: a text's content.</summary>
  Any,

  /// <summary>A number, or a time in seconds shown as m:ss.</summary>
  Number,

  /// <summary>Words.</summary>
  Text,

  Color,

  /// <summary>True or false.</summary>
  Bool,

  /// <summary>One of &lt; ≤ = ≠ ≥ &gt; or "contains": the sign of a comparison, edited inside it.</summary>
  Compare,

  /// <summary>A point of an element's box, or Auto: where the element grows from.</summary>
  Point,

  /// <summary>A picture of the Images folder.</summary>
  Image,

  /// <summary>What fills a shape: a color, or an image.</summary>
  Paint,

  /// <summary>A font: one picked from the font list, or what a function gives.</summary>
  Font,

  /// <summary>
  /// What one side of a comparison takes: one value of any type that can be
  /// compared (a number or a calculation, words, a color, an image, true or
  /// false, a point, a font, a time, a key, a list), never pieces side by side.
  /// </summary>
  Comparable,

  /// <summary>
  /// A time in seconds: the clock, a song's time, one typed as 14:30:00.
  /// It is a number too, so it goes into calculations and number places.
  /// </summary>
  Time,

  /// <summary>A key of the keyboard, registered by pressing it.</summary>
  Key,

  /// <summary>Items of any types in a row, such as the keys held down.</summary>
  List,
}
