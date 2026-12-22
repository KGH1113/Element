using System;
using System.Collections.Generic;
using System.Threading;
using ElementKit.Hosting;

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
  public const int ApiVersion = 4;

  private static readonly object WatchesGate = new();
  private static readonly List<ISettingsWatch> Watches = new();
  private static CurrentElement _current;
  private static Action<string, Exception> _logError;

  /// <summary>Element's applied settings. Null until ready and after Element stops.
  /// Safe to retain: it never changes, Element publishes a new one instead.</summary>
  public static CurrentElement Current => Volatile.Read(ref _current);

  /// <summary>
  /// Calls <paramref name="changed"/> with the part of Element's applied settings
  /// that <paramref name="part"/> picks: once with what it is now (before is
  /// default), then each time it becomes something else. Parts that did not
  /// change stay the same objects, so watching a whole list or section costs a
  /// comparison. When Element stops, after is default and <see cref="Current"/>
  /// is null. Call it on the game thread; the calls come there too. Dispose the
  /// result when your mod stops.
  /// </summary>
  /// <example><code>
  /// var watch = Kit.Watch(e => e.Profile.Id, (before, after) => Swap(before, after));
  /// watch.Dispose();
  /// </code></example>
  public static IDisposable Watch<T>(Func<CurrentElement, T> part, Action<T, T> changed)
  {
    if (part == null)
      throw new ArgumentNullException(nameof(part));
    if (changed == null)
      throw new ArgumentNullException(nameof(changed));
    var watch = new SettingsWatch<T>(part, changed, Forget);
    lock (WatchesGate)
      Watches.Add(watch);
    watch.See(Current, _logError);
    return watch;
  }

  internal static void Publish(CurrentElement next, Action<string, Exception> logError)
  {
    if (ReferenceEquals(Current, next))
      return;
    if (logError != null)
      _logError = logError;
    Volatile.Write(ref _current, next);
    ISettingsWatch[] watches;
    lock (WatchesGate)
    {
      if (Watches.Count == 0)
        return;
      watches = Watches.ToArray();
    }
    foreach (ISettingsWatch watch in watches)
      watch.See(next, _logError);
  }

  private static void Forget(ISettingsWatch watch)
  {
    lock (WatchesGate)
      Watches.Remove(watch);
  }
}
