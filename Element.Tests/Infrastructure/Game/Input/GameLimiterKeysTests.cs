using System;
using System.Collections.Generic;
using System.Reflection;
using Element.Domain.KeyLimiter;
using Element.Infrastructure.Game.Input;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.Game.Input;

internal static class GameLimiterKeysTests
{
  [Suite("the game's Unity and async caches survive ownership changes and release back to ADOFAI")]
  public static void Handoff()
  {
    // A private instance of the game's real KeysSetting, never Persistence or player data.
    var target = new KeysSetting("test");
    var note = new GameLimiterKeys(target, Keys(KeyCode.A, 4));
    var element = new GameLimiterKeys(target, Keys(KeyCode.D, 7));
    note.EnsureApplied();
    var oldUnity = target.unityKeysCache;
    var oldAsync = target.asyncKeysCache;
    element.EnsureApplied();
    note.Release();
    Check(target.unityKeysCache.SetEquals(new[] { KeyCode.D }), "Element kept its Unity keys");
    Check(target.asyncKeysCache.SetEquals(new ushort[] { 7 }), "Element kept its async keys");
    Check(
      oldUnity.SetEquals(new[] { KeyCode.A }) && oldAsync.SetEquals(new ushort[] { 4 }),
      "old sets were not mutated"
    );
    var unity = Cache("_unityKeysCache");
    var asyncKeys = Cache("_asyncKeysCache");
    object external = new HashSet<KeyCode> { KeyCode.X };
    unity.SetValue(target, external);
    element.Release();
    Check(unity.GetValue(target) == external && asyncKeys.GetValue(target) == null, "per-cache ownership");

    note.EnsureApplied();
    asyncKeys.SetValue(target, new HashSet<ushort> { 19 });
    note.EnsureApplied();
    Check(target.asyncKeysCache == oldAsync && target.unityKeysCache == oldUnity, "reassert after a game edit");
    long start = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 10000; i++)
      note.EnsureApplied();
    Check(GC.GetAllocatedBytesForCurrentThread() == start, "checking active keys allocates");
    note.Release();
    Check(unity.GetValue(target) == null && asyncKeys.GetValue(target) == null, "ADOFAI reloads both saved sets");
  }

  [Suite("one missing input mapping never opens up every key on that input path")]
  public static void IncompleteMapping()
  {
    var target = new KeysSetting("test");
    new GameLimiterKeys(target, Keys(KeyCode.A, null)).EnsureApplied();
    Check(target.asyncKeysCache.SetEquals(new[] { ushort.MaxValue }), "no async mapping");
    new GameLimiterKeys(target, Keys(null, 4)).EnsureApplied();
    Check(target.unityKeysCache.SetEquals(new[] { KeyCode.None }), "no Unity mapping");
  }

  private static FieldInfo Cache(string name) =>
    typeof(KeysSetting).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

  private static KeyLimiterSnapshot Keys(KeyCode? unity, ushort? native) =>
    new(
      true,
      null,
      null,
      unity.HasValue ? new() { unity.Value } : new(),
      native.HasValue ? new() { native.Value } : new()
    );
}
