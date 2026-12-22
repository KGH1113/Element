using System;
using System.Collections.Generic;

namespace Element.Configuration.Overlay;

// A profile-wide storage. Key is its stable formula reference. Initial
// seeds a new storage, and Current keeps the last result across sessions.
[Serializable]
[CopiedInPlace]
public sealed class OverlayStorageSettings
{
  public string Key = string.Empty;

  // What the player typed; empty to be called by what the storage does.
  public string Name = string.Empty;
  public string Type = string.Empty;
  public string Initial = string.Empty;
  public OverlayStoredValue Current;
  public List<OverlayStorageRule> Rules = new();

  public OverlayStorageSettings Clone()
  {
    OverlayStorageSettings copy = new()
    {
      Key = Key ?? string.Empty,
      Name = Name ?? string.Empty,
      Type = Type ?? string.Empty,
      Initial = Initial ?? string.Empty,
      Current = Current?.Clone(),
    };
    if (Rules != null)
      foreach (OverlayStorageRule rule in Rules)
        if (rule != null)
          copy.Rules.Add(rule.Clone());
    return copy;
  }

  // History follows edits, not live changes caused by playing a level.
  public bool SameAs(OverlayStorageSettings other) =>
    SameDefinition(other) && (Name ?? string.Empty) == (other.Name ?? string.Empty);

  internal bool SameDefinition(OverlayStorageSettings other)
  {
    if (
      other == null
      || (Key ?? string.Empty) != (other.Key ?? string.Empty)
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
