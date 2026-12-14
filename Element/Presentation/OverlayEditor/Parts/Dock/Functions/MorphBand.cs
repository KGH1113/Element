using System;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// One row of a function's own layout, drawn low so an input method fits in
/// with it: what it shows, how tall it is, and the slots it holds. The
/// input method of a slot opens right under the row that holds it.
/// </summary>
internal sealed class MorphBand
{
  public MorphBand(float height, View view, params int[] slots)
  {
    Height = height;
    View = view;
    Slots = slots ?? Array.Empty<int>();
  }

  public readonly float Height;
  public readonly View View;
  public readonly int[] Slots;

  public bool Holds(int slot) => Array.IndexOf(Slots, slot) >= 0;
}
