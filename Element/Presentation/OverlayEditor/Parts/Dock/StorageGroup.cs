using System;
using System.Collections.Generic;
using Element.Domain.Overlay.Values;

namespace Element.Presentation.OverlayEditor.Parts.Dock;

/// <summary>One element's storages in the list to pick another element's storage from.</summary>
internal sealed class StorageGroup
{
  public StorageGroup(string element, string name, OverlayValueDefinition[] storages)
  {
    Element = element;
    Name = name;
    Storages = storages;
  }

  public readonly string Element;
  public readonly string Name;
  public readonly OverlayValueDefinition[] Storages;

  /// <summary>
  /// Every element but <paramref name="own"/> that keeps storages, each with
  /// them, in the overlay's order; <paramref name="name"/> says what an
  /// element is called.
  /// </summary>
  public static StorageGroup[] Others(string own, Func<string, string> name)
  {
    List<string> order = new();
    Dictionary<string, List<OverlayValueDefinition>> by = new();
    foreach (OverlayValueDefinition value in OverlayValueCatalog.All)
    {
      if (!value.IsStorage || !value.Available || value.Group == null || value.Group.Source == own)
        continue;
      if (!by.TryGetValue(value.Group.Source, out List<OverlayValueDefinition> list))
      {
        by[value.Group.Source] = list = new();
        order.Add(value.Group.Source);
      }
      list.Add(value);
    }
    StorageGroup[] groups = new StorageGroup[order.Count];
    for (int i = 0; i < groups.Length; i++)
      groups[i] = new StorageGroup(order[i], name?.Invoke(order[i]) ?? order[i], by[order[i]].ToArray());
    return groups;
  }
}
