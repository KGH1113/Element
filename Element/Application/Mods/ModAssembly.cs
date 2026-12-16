using System;
using System.Reflection;

namespace Element.Application.Mods;

/// <summary>A loaded mod that may declare overlay elements and values.</summary>
internal sealed class ModAssembly
{
  public ModAssembly(string id, Assembly assembly, Func<bool> isActive, string name = null)
  {
    Id = id;
    Assembly = assembly;
    IsActive = isActive ?? (() => true);
    Name = string.IsNullOrWhiteSpace(name) ? id : name;
  }

  public string Id { get; }

  /// <summary>What the mod list calls it; its id when it has no name.</summary>
  public string Name { get; }
  public Assembly Assembly { get; }
  public Func<bool> IsActive { get; }
}
