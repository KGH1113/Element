using System;
using System.Collections.Generic;
using System.Reflection;
using Element.Domain.KeyLimiter;
using UnityEngine;

namespace Element.Infrastructure.Game.Input;

/// <summary>A single mod's in-memory keys for both of the game's input paths.
/// Never call the game's setters: those also overwrite the player's preferences.</summary>
internal sealed class GameLimiterKeys
{
  private static readonly FieldInfo UnityCache = Cache<KeyCode>("_unityKeysCache");
  private static readonly FieldInfo AsyncCache = Cache<ushort>("_asyncKeysCache");

  private readonly KeysSetting _target;
  private readonly HashSet<KeyCode> _unity;
  private readonly HashSet<ushort> _async;
  private bool _installed;

  public GameLimiterKeys(KeysSetting target, KeyLimiterSnapshot snapshot)
  {
    _target = target;
    _unity = new(snapshot.AllowedKeys);
    _async = new(snapshot.AllowedAsyncKeys);
    // An empty set means "no limit". A missing mapping on one input path
    // must not enable every key on that path.
    if (_unity.Count == 0)
      _unity.Add(KeyCode.None);
    if (_async.Count == 0)
      _async.Add(ushort.MaxValue);
  }

  private static FieldInfo Cache<T>(string name)
  {
    FieldInfo field = typeof(KeysSetting).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
    if (field?.FieldType != typeof(HashSet<T>))
      throw new MissingFieldException(nameof(KeysSetting), name);
    return field;
  }

  // Both public getters are cheap cache hits while active. Only a handoff
  // or a pause-menu edit needs reflection, never an ordinary frame.
  public void EnsureApplied()
  {
    if (!_installed || !ReferenceEquals(_target.unityKeysCache, _unity))
      UnityCache.SetValue(_target, _unity);
    if (!_installed || !ReferenceEquals(_target.asyncKeysCache, _async))
      AsyncCache.SetValue(_target, _async);
    _installed = true;
  }

  public void Release()
  {
    // Null tells KeysSetting to reload the saved keys on its next read.
    // A new owner may already have installed its own keys during a handoff.
    if (ReferenceEquals(UnityCache.GetValue(_target), _unity))
      UnityCache.SetValue(_target, null);
    if (ReferenceEquals(AsyncCache.GetValue(_target), _async))
      AsyncCache.SetValue(_target, null);
    _installed = false;
  }
}
