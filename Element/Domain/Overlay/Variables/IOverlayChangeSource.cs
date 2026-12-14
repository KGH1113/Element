namespace Element.Domain.Overlay.Variables;

/// <summary>
/// Whether what a "방금 바뀜" piece watches changed at this very moment. Only
/// a storage's conditions are worked out with one: they run after every game
/// event and every frame, and know what changed since they last ran.
/// </summary>
internal interface IOverlayChangeSource
{
  /// <summary>Whether the value <paramref name="changed"/> (a "방금 바뀜" function piece) watches changed just now.</summary>
  bool JustChanged(OverlayPiece changed);
}
