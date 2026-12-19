using System;
using System.Collections.Generic;

namespace ElementKit.Hosting;

/// <summary>One part of Element's applied settings that a mod follows.</summary>
internal interface ISettingsWatch
{
  /// <summary>Element published <paramref name="current"/>, or null as it stopped.</summary>
  void See(CurrentElement current, Action<string, Exception> logError);
}

/// <summary>
/// Remembers what its part was and tells the mod only when it becomes
/// something else. A part a mod failed to read is skipped for that snapshot;
/// a mod that throws while told still counts as told.
/// </summary>
internal sealed class SettingsWatch<T> : ISettingsWatch, IDisposable
{
  private readonly Func<CurrentElement, T> _part;
  private readonly Action<ISettingsWatch> _forget;
  private Action<T, T> _changed;
  private bool _seen;
  private T _last;

  public SettingsWatch(Func<CurrentElement, T> part, Action<T, T> changed, Action<ISettingsWatch> forget)
  {
    _part = part;
    _changed = changed;
    _forget = forget;
  }

  public void See(CurrentElement current, Action<string, Exception> logError)
  {
    Action<T, T> changed = _changed;
    if (changed == null)
      return;
    T next = default;
    if (current != null)
    {
      try
      {
        next = _part(current);
      }
      catch (Exception error)
      {
        logError?.Invoke("Read the Element settings " + Owner(changed) + " watches", error);
        return;
      }
      if (_seen && EqualityComparer<T>.Default.Equals(_last, next))
        return;
    }
    else if (!_seen)
      return;
    T before = _last;
    _last = next;
    _seen = current != null;
    try
    {
      changed(before, next);
    }
    catch (Exception error)
    {
      logError?.Invoke("Tell " + Owner(changed) + " that Element's settings changed", error);
    }
  }

  public void Dispose()
  {
    if (_changed == null)
      return;
    _changed = null;
    _last = default;
    _forget(this);
  }

  private static string Owner(Delegate changed) => changed.Method.DeclaringType?.Assembly.GetName().Name ?? "a mod";
}
