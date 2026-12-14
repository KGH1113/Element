using System;
using System.Collections.Generic;

namespace Element.Configuration.Overlay;

// One storage of an element: a value the element keeps. It starts at
// Initial when a level starts, and each frame and after each game event
// every rule whose When gives true puts its Value in, top to bottom. All
// three are formulas in the variable syntax; Key is how formulas read it,
// together with the element's id. Type is what it holds ("number", "text",
// "bool", "color", "time", "key" or "list"); empty, its first value says.
[Serializable]
[CopiedInPlace]
public sealed class OverlayStorageSettings
{
  public string Key = string.Empty;
  public string Name = string.Empty;
  public string Type = string.Empty;
  public string Initial = string.Empty;
  public List<OverlayStorageRule> Rules = new();

  public OverlayStorageSettings Clone()
  {
    OverlayStorageSettings copy = new()
    {
      Key = Key ?? string.Empty,
      Name = Name ?? string.Empty,
      Type = Type ?? string.Empty,
      Initial = Initial ?? string.Empty,
    };
    if (Rules != null)
      foreach (OverlayStorageRule rule in Rules)
        if (rule != null)
          copy.Rules.Add(rule.Clone());
    return copy;
  }

  public bool SameAs(OverlayStorageSettings other)
  {
    if (
      other == null
      || (Key ?? string.Empty) != (other.Key ?? string.Empty)
      || (Name ?? string.Empty) != (other.Name ?? string.Empty)
      || (Type ?? string.Empty) != (other.Type ?? string.Empty)
      || (Initial ?? string.Empty) != (other.Initial ?? string.Empty)
    )
      return false;
    int count = Rules?.Count ?? 0;
    if (count != (other.Rules?.Count ?? 0))
      return false;
    for (int i = 0; i < count; i++)
      if (!(Rules[i]?.SameAs(other.Rules[i]) ?? other.Rules[i] == null))
        return false;
    return true;
  }
}

// "만약 When → Value": while When gives true, the storage takes Value.
[Serializable]
[CopiedInPlace]
public sealed class OverlayStorageRule
{
  public string When = string.Empty;
  public string Value = string.Empty;

  public OverlayStorageRule Clone() => new() { When = When ?? string.Empty, Value = Value ?? string.Empty };

  public bool SameAs(OverlayStorageRule other) =>
    other != null
    && (When ?? string.Empty) == (other.When ?? string.Empty)
    && (Value ?? string.Empty) == (other.Value ?? string.Empty);
}
