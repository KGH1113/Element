namespace Element.Domain.Overlay.Variables
{

// What one piece of a variable is.
internal enum OverlayPieceKind
{
  /// <summary>A number as typed on the keypad: "12", "1.", "-3".</summary>
  Number,

  /// <summary>Words typed on the keyboard.</summary>
  Text,

  /// <summary>A color picked in the color picker, as #RRGGBB.</summary>
  Color,

  /// <summary>True or false.</summary>
  Bool,

  /// <summary>One of &lt; ≤ = ≠ ≥ &gt;, or ~ for "contains": a comparison's sign.</summary>
  Compare,

  /// <summary>One of the nine points of an element's box, or Auto.</summary>
  Point,

  /// <summary>A picture of the Images folder, by its file name; empty until one is picked.</summary>
  Image,

  /// <summary>A font, by its key (<see cref="Configuration.Overlay.OverlayFontKey"/>); empty for the overlay's own.</summary>
  Font,

  /// <summary>+ − × ÷ ^ between two numbers.</summary>
  Operator,

  /// <summary>A live value: the game's, another mod's, or the highlight color.</summary>
  Value,

  /// <summary>
  /// A function (<see cref="Functions.OverlayFunction"/>, named by
  /// <see cref="OverlayPiece.Text"/>): values go into its slots and one new
  /// value comes out. A condition is one.
  /// </summary>
  Function,

  /// <summary>A variable inside a variable: a calculation in a text, for one.</summary>
  Group,
}

}
