using UnityEngine;

namespace Element.Application.Layout;

/// <summary>
/// The game's own HUD pieces (<see cref="Domain.Layout.GameParts"/> ids) on
/// the screen it shows now: where the game draws each, and how the layout
/// moves and hides it. Nothing here runs every frame; the pieces are found
/// again when a scene loads, and what was set on them is set again.
/// </summary>
internal interface IGameHud
{
  /// <summary>Counts up each time the pieces are found again, after a scene loads.</summary>
  int Version { get; }

  /// <summary>Whether <paramref name="piece"/> is on this screen: the game has it here and would draw it.</summary>
  bool Has(string piece);

  /// <summary>
  /// Where <paramref name="piece"/> draws, moved as the layout says, in screen
  /// pixels from the top left; false when it isn't on this screen. A piece the
  /// game isn't drawing at the moment has the place it would draw in.
  /// </summary>
  bool TryGetBounds(string piece, out Rect bounds);

  /// <summary>Whether the game draws <paramref name="piece"/> at the moment, not only where it would.</summary>
  bool Drawn(string piece);

  /// <summary>Screen pixels in one unit of <paramref name="piece"/>'s move: its canvas's scale.</summary>
  float PixelsPerUnit(string piece);

  /// <summary>
  /// Moves <paramref name="piece"/> <paramref name="offset"/> from where the
  /// game puts it, in its canvas's units with down positive, and draws it at
  /// <paramref name="opacity"/>: 1 shown, 0 hidden. Kept for the next scene too.
  /// </summary>
  void Place(string piece, Vector2 offset, float opacity);

  /// <summary>
  /// A still copy of what <paramref name="piece"/> draws, made under
  /// <paramref name="parent"/>, and where the original is in screen pixels from
  /// the bottom left; null when it isn't on this screen. A piece the game isn't
  /// drawing at the moment is copied as it would look.
  /// </summary>
  RectTransform Copy(string piece, Transform parent, out Rect screen);

  /// <summary>Gives every piece back to the game where and as it was.</summary>
  void Release();
}
