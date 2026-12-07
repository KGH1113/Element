namespace Element.Domain.Overlay.Values;

internal enum OverlayValueCategory
{
  // Fixed values the input method of their type writes in place: a number,
  // words, true or false, a point. Never listed; never saved as values: put
  // in a variable, each becomes a piece of its own.
  Make,

  // Functions: put values in, one new value comes out. Never saved as
  // values either: each becomes a function piece with slots of its own.
  Function,

  // True and false: values like any other, picked from the list wherever
  // true or false goes. Put in, each becomes a true-or-false piece.
  Logic,

  Progress,
  Judgement,
  Time,
  Speed,
  // The keyboard: the keys held down, and a key registered by pressing it.
  Keys,
  Song,
  System,

  // The highlight color, a color picked by hand, a gradient and a picture.
  // They only go where a color (or, for a picture, a fill) does.
  Color,

  // The overlay's default font. It only goes where a font does; a font of
  // its own is picked in the font list.
  Font,

  // Game-language labels from texts converted before 1.1. They still render,
  // but aren't offered; editing such a text turns them into plain words.
  Legacy,

  // Values another mod adds through ElementKit. The dock shows them under
  // their group's own name.
  Extension,
  // An element's storages: values kept by the element and changed by its
  // conditions. Added while the overlay runs, like a mod's values.
  Storage,
}
