namespace Element.Application.Input;

/// <summary>
/// Keys pressed and let go, in the order they happened, for the overlay's
/// "눌린 키". Taken on the main thread, once a frame.
/// </summary>
internal interface IOverlayKeyEvents
{
  /// <summary>The next key event: the key by its Unity name, and whether it went down. False when there are none.</summary>
  bool TryTake(out string key, out bool down);
}
