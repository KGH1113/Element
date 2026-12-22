using System;
using System.Reflection;

namespace Element.Updater;

/// <summary>
/// The ElementKit the running Element brought. Mods built with a newer one stay
/// off beside it. Read by reflection: an updater must run without Element too.
/// </summary>
internal static class LoadedElementKit
{
  /// <summary>Its <c>Kit.ApiVersion</c>; 0 for one from before it had one, null when no Element runs.</summary>
  public static int? Version()
  {
    foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
    {
      if (assembly.GetName().Name == "ElementKit")
        return VersionOf(assembly);
    }
    return null;
  }

  private static int VersionOf(Assembly kit)
  {
    try
    {
      object version = kit
        .GetType("ElementKit.Kit")
        ?.GetField("ApiVersion", BindingFlags.Public | BindingFlags.Static)
        ?.GetRawConstantValue();
      return version is int number ? number : 0;
    }
    catch (Exception)
    {
      return 0;
    }
  }
}
