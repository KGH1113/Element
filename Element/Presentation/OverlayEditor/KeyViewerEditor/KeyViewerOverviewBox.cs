using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>One box of the viewer in the overview: where it sits on the canvas, and whether it is picked.</summary>
internal readonly struct KeyViewerOverviewBox
{
  public readonly Rect Box;
  public readonly bool Picked;

  public KeyViewerOverviewBox(Rect box, bool picked)
  {
    Box = box;
    Picked = picked;
  }
}
