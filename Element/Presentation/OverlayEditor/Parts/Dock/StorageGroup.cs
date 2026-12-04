using System.Collections.Generic;
using System.Text;
using Element.Domain.Overlay.Values;
using Element.Presentation.Overlay.Values;

namespace Element.Presentation.OverlayEditor.Parts.Dock;

/// <summary>One element's storages in the list to pick another element's storage from.</summary>
internal sealed class StorageGroup
{
  public StorageGroup(string element, string name, string kind, OverlayValueDefinition[] storages, string[] readings)
  {
    Element = element;
    Name = name;
    Kind = kind;
    Storages = storages;
    Readings = readings;
  }

  public readonly string Element;
  public readonly string Name;

  /// <summary>What kind the element is ("text", "shape", a mod's element), for its mark.</summary>
  public readonly string Kind;

  public readonly OverlayValueDefinition[] Storages;

  /// <summary>What each storage holds now, as a text shows it; empty while it holds nothing.</summary>
  public readonly string[] Readings;

  /// <summary>
  /// Every element but <paramref name="own"/> that keeps storages, each with
  /// them and what they hold now, in the overlay's order.
  /// </summary>
  public static StorageGroup[] Others(string own, OverlayValues values)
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
    StringBuilder reading = new(32);
    for (int i = 0; i < groups.Length; i++)
    {
      OverlayValueDefinition[] storages = by[order[i]].ToArray();
      string[] readings = new string[storages.Length];
      for (int s = 0; s < storages.Length; s++)
      {
        reading.Clear();
        readings[s] = values != null && values.TryAppendText(storages[s].Id, reading) ? reading.ToString() : "";
      }
      groups[i] = new StorageGroup(
        order[i],
        values?.ElementName?.Invoke(order[i]) ?? order[i],
        values?.ElementKind?.Invoke(order[i]) ?? "",
        storages,
        readings
      );
    }
    return groups;
  }
}
