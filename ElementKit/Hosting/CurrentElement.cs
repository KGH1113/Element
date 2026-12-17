namespace ElementKit;

/// <summary>
/// One consistent view of the active profile, applied preferences and game state.
/// The generated Settings property includes all live configuration fields except
/// the library of inactive profiles. Nested lists are read-only too.
/// </summary>
public sealed partial class CurrentElement
{
  internal CurrentElement(CurrentProfile profile, KeyLimiterState limiter)
  {
    Profile = profile;
    KeyLimiter = limiter;
  }

  /// <summary>The active profile. Its values are in Settings.</summary>
  public CurrentProfile Profile { get; }

  /// <summary>Whether Element is actually supplying the game's keys.</summary>
  public KeyLimiterState KeyLimiter { get; }
}

/// <summary>The profile that owns the applied settings.</summary>
public sealed class CurrentProfile
{
  internal CurrentProfile(string id, string name)
  {
    Id = id ?? string.Empty;
    Name = name ?? string.Empty;
  }

  /// <summary>Stable across renames. Empty before the first profile is created.</summary>
  public string Id { get; }

  /// <summary>The player's current name for this profile.</summary>
  public string Name { get; }
}

/// <summary>The applied limiter can be inactive while the option is on if there are no usable keys.</summary>
public readonly struct KeyLimiterState
{
  internal KeyLimiterState(bool active) => Active = active;

  /// <summary>True while the game uses the keys from Element's viewers.</summary>
  public bool Active { get; }
}
