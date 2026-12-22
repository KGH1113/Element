namespace Element.Application.Attempts;

/// <summary>Reads how far the play is now.</summary>
internal interface IPlayProgressSource
{
  /// <summary>
  /// The progress the game shows, 0 to 1. False when the player is not the one getting
  /// there: autoplay or no-fail is on now.
  /// </summary>
  bool TryRead(out float progress);
}
