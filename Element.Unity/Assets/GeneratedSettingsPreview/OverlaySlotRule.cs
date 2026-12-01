namespace Element.Domain.Overlay.Functions
{

// What a function's slot takes.
internal enum OverlaySlotRule
{
  /// <summary>Always the slot's own type: a number, a color, true or false…</summary>
  Fixed,

  /// <summary>
  /// What the place the function sits in takes: a condition's answers in a
  /// color are colors, in a size numbers. In a text's content it may stay
  /// empty, which shows nothing.
  /// </summary>
  Place,

  /// <summary>One value of any type that can be compared: a comparison's left side.</summary>
  Comparable,

  /// <summary>The type of another slot (<see cref="OverlayFunctionSlot.Like"/>): a comparison's right side follows its left.</summary>
  LikeSlot,
}

}
