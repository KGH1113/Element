using System;
using System.Collections.Generic;
using System.Reflection;
using Element.Application.Mods;
using UnityModManagerNet;

namespace Element.Infrastructure.Mods;

/// <summary>
/// The UMM mods built against ElementKit. A mod that loads later, reloads or
/// unloads changes the version; checking costs a pass over UMM's mod list.
/// </summary>
internal sealed class UmmModAssemblies : IModAssemblies
{
  private readonly List<ModAssembly> _mods = new();
  private readonly Dictionary<Assembly, bool> _usesKit = new();
  private (UnityModManager.ModEntry Entry, Assembly Assembly)[] _snapshot;
  private int _version;

  public int Version
  {
    get
    {
      Update();
      return _version;
    }
  }

  public IReadOnlyList<ModAssembly> Current
  {
    get
    {
      Update();
      return _mods;
    }
  }

  public List<ElementClass> FindElements(ModAssembly mod, Action<string> report) =>
    ElementClasses.Find(mod.Id, mod.Assembly, report);

  private void Update()
  {
    List<UnityModManager.ModEntry> entries = UnityModManager.modEntries;
    if (entries == null)
      return;
    // Compare references directly. A replacement entry may use the same
    // assembly but has its own Active flag. Reloading can also replace only
    // Assembly on the same entry. Neither should depend on a hash collision.
    if (Unchanged(entries))
      return;
    if (_snapshot == null || _snapshot.Length != entries.Count)
      _snapshot = new (UnityModManager.ModEntry, Assembly)[entries.Count];
    _mods.Clear();
    for (int i = 0; i < entries.Count; i++)
    {
      UnityModManager.ModEntry entry = entries[i];
      Assembly assembly = entry?.Assembly;
      _snapshot[i] = (entry, assembly);
      if (assembly == null || !UsesKit(assembly))
        continue;
      UnityModManager.ModEntry mod = entry;
      _mods.Add(new ModAssembly(mod.Info.Id, assembly, () => mod.Active, mod.Info.DisplayName));
    }
    _version++;
  }

  private bool Unchanged(List<UnityModManager.ModEntry> entries)
  {
    if (_snapshot == null || entries.Count != _snapshot.Length)
      return false;
    for (int i = 0; i < _snapshot.Length; i++)
    {
      var entry = entries[i];
      if (!ReferenceEquals(entry, _snapshot[i].Entry) || !ReferenceEquals(entry?.Assembly, _snapshot[i].Assembly))
        return false;
    }
    return true;
  }

  private bool UsesKit(Assembly assembly)
  {
    if (!_usesKit.TryGetValue(assembly, out bool uses))
      _usesKit[assembly] = uses = ElementClasses.UsesKit(assembly);
    return uses;
  }
}
