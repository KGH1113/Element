namespace ElementKit;

/// <summary>
/// What every mod that uses ElementKit shares. Element finds your values
/// (<see cref="ValueGroupAttribute"/>) and overlay elements
/// (<see cref="ElementAttribute"/>) on its own: there is nothing to call.
/// </summary>
public static class Kit
{
  /// <summary>
  /// What this ElementKit offers. It goes up when something is added and
  /// never down. <see cref="ElementAttribute"/> and
  /// <see cref="ValueGroupAttribute"/> record the version your mod was built
  /// with, and an older Element leaves out what needs a newer one, saying so.
  /// </summary>
  public const int ApiVersion = 1;
}
