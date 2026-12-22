using Element.Configuration.Overlay;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Variables;

namespace Element.Domain.Overlay.Values;

/// <summary>
/// A storage that keeps the time something last changed: a time with one
/// condition, "changed(X) → the clock".
/// </summary>
internal static class OverlayChangeTime
{
  /// <summary>The X whose changes <paramref name="storage"/> keeps the time of; null for any other storage.</summary>
  public static OverlayVariable Watched(OverlayStorageSettings storage)
  {
    if (storage.Rules is not { Count: 1 } || OverlayStorageTypes.Of(storage) != OverlayValueType.Time)
      return null;
    OverlayVariable put = OverlayVariable.Parse(storage.Rules[0]?.Value ?? "");
    if (put.Count != 1 || put[0].Kind != OverlayPieceKind.Value || put[0].Value != OverlayValueId.Clock)
      return null;
    OverlayVariable when = OverlayVariable.Parse(storage.Rules[0].When ?? "");
    return when.Count == 1 && OverlayFunctions.Is(when[0], OverlayFunctions.Changed) && when[0].Slots.Length == 1
      ? when[0].Slots[0]
      : null;
  }
}
