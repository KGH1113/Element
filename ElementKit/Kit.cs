using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using ElementKit.Hosting;
using UnityModManagerNet;

namespace ElementKit;

/// <summary>
/// Connects your mod's values to Element. Write your mod as usual (read the
/// game, patch it with Harmony) and hand what you work out to Element as
/// values players put in their texts.
/// </summary>
/// <remarks>
/// Overlay elements of your own (<see cref="OverlayElement"/>) need no call:
/// Element finds them. Values need <see cref="Attach"/>, so a mod that sets
/// values needs Element installed, or must call it only when Element is there.
/// </remarks>
/// <example>
/// <code>
/// public static bool Load(UnityModManager.ModEntry mod)
/// {
///     new Harmony(mod.Info.Id).PatchAll();
///     return Kit.Attach(mod);
/// }
/// </code>
/// </example>
public static class Kit
{
  /// <summary>
  /// What this ElementKit offers. It goes up when something is added and
  /// never down. A constant is compiled into your mod, so read the running
  /// Element's by reflection (<c>typeof(Kit).GetField("ApiVersion")</c>)
  /// before using something newer than the oldest Element you support.
  /// </summary>
  public const int ApiVersion = 1;

  /// <summary>
  /// Adds the values your mod keeps in static fields. Call it once from your
  /// mod's <c>Load</c>. A UMM reload attaches again and replaces what the
  /// earlier load added; texts that use your values keep them.
  /// </summary>
  /// <returns>True, so <c>return Kit.Attach(mod);</c> can end <c>Load</c>.</returns>
  /// <remarks>
  /// Problems, such as a key texts can't save, are written to your mod's
  /// log; only the value with the problem is left out.
  /// </remarks>
  [MethodImpl(MethodImplOptions.NoInlining)]
  public static bool Attach(UnityModManager.ModEntry mod)
  {
    if (mod == null)
      throw new ArgumentNullException(nameof(mod));
    Assembly assembly = mod.Assembly ?? Assembly.GetCallingAssembly();
    UnityModManager.ModEntry entry = mod;
    KitRegistry.Attach(
      mod.Info.Id,
      assembly,
      () => entry.Active,
      message => entry.Logger.Error(message),
      mod.Info.DisplayName
    );
    // Detach when UMM unloads or reloads the mod, after its own handler.
    // Having an unload handler also turns on UMM's Reload button.
    Func<UnityModManager.ModEntry, bool> previous = mod.OnUnload;
    mod.OnUnload = unloading =>
    {
      bool unloaded = previous == null || previous(unloading);
      if (unloaded)
        Detach(unloading);
      return unloaded;
    };
    return true;
  }

  /// <summary>Takes your mod's values out of Element. Texts keep them and show nothing until you attach again.</summary>
  public static void Detach(UnityModManager.ModEntry mod)
  {
    if (mod != null)
      KitRegistry.Detach(mod.Info.Id);
  }
}
