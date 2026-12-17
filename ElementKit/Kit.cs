using System;
using System.Threading;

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
  public const int ApiVersion = 2;

  private static CurrentElement _current;

  /// <summary>Element's applied settings. Null until ready and after Element stops.
  /// Safe to retain. Read again after Changed to pick up the next snapshot.</summary>
  public static CurrentElement Current => Volatile.Read(ref _current);

  /// <summary>On the game thread, after Current changes, including shutdown.
  /// Unsubscribe when the subscribing mod stops.</summary>
  public static event Action Changed;

  internal static void Publish(CurrentElement next, Action<string, Exception> logError)
  {
    if (ReferenceEquals(Current, next))
      return;
    Volatile.Write(ref _current, next);
    Action listeners = Changed;
    if (listeners == null)
      return;
    foreach (Action listener in listeners.GetInvocationList())
      try
      {
        listener();
      }
      catch (Exception error)
      {
        logError?.Invoke("Notify a mod of changed Element settings", error);
      }
  }
}
