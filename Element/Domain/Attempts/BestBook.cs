using System.Collections.Generic;

namespace Element.Domain.Attempts;

/// <summary>
/// The farthest progress reached on every map, kept per start tile and speed as attempts
/// are: a practice run from near the end never stands as the record of the whole map.
/// </summary>
internal sealed class BestBook
{
  private readonly Dictionary<MapId, Dictionary<AttemptKey, float>> _maps = new();

  public IReadOnlyDictionary<MapId, Dictionary<AttemptKey, float>> Maps => _maps;

  /// <summary>The record, 0 to 1; null when no play from this start at this speed was kept yet.</summary>
  public float? Read(MapId map, AttemptKey key) =>
    _maps.TryGetValue(map, out Dictionary<AttemptKey, float> starts) && starts.TryGetValue(key, out float best)
      ? best
      : null;

  /// <summary>Keeps <paramref name="progress"/> when it is farther than the record.</summary>
  public void Raise(MapId map, AttemptKey key, float progress)
  {
    // Also refuses NaN, which compares false with everything.
    if (!(progress > (Read(map, key) ?? 0f)))
      return;
    if (!_maps.TryGetValue(map, out Dictionary<AttemptKey, float> starts))
      _maps[map] = starts = new Dictionary<AttemptKey, float>();
    starts[key] = progress > 1f ? 1f : progress;
  }
}
