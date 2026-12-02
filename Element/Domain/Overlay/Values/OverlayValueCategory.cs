namespace Element.Domain.Overlay.Values;

internal enum OverlayValueCategory
{
  // Fixed values, written or picked in place, each with its input method: a
  // number, words, true or false, a color, a picture, a point. Unlike a
  // game value it stays as it was written. Never saved as values: put in a
  // variable, each becomes a piece of its own.
  Make,

  // Functions: put values in, one new value comes out. Never saved as
  // values either: each becomes a function piece with slots of its own.
  Function,

  Progress,
  Judgement,
  Time,
  Speed,
  Song,
  System,

  // The highlight color, and a color picked by hand. They only go where a
  // color does.
  Color,

  // Game-language labels from texts converted before 1.1. They still render,
  // but aren't offered; editing such a text turns them into plain words.
  Legacy,

  // Values another mod adds through ElementKit. The dock shows them under
  // their group's own name.
  Extension,
}
