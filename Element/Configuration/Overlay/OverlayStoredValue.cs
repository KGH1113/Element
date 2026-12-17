using System;
using System.Collections.Generic;

namespace Element.Configuration.Overlay;

// The result, kept independently from its input formula. In particular a
// stored string is never parsed as code, and a time keeps fractional seconds.
[Serializable]
[CopiedInPlace]
public sealed class OverlayStoredValue
{
  public string Type;
  public double Number;
  public string Text;
  public List<OverlayStoredValue> Items;

  public OverlayStoredValue Clone()
  {
    OverlayStoredValue copy = new()
    {
      Type = Type,
      Number = Number,
      Text = Text,
    };
    if (Items != null)
    {
      copy.Items = new();
      foreach (OverlayStoredValue item in Items)
        copy.Items.Add(item?.Clone());
    }
    return copy;
  }
}
