using System;
using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Domain.ElementNoteMod;
using Element.Domain.Layout;
using UnityEngine;

namespace Element.Domain.KeyViewer;

/// <summary>ElementNote measured a viewer pixel in desktop points. Element's overlay
/// measures it in 1080p layout units. Convert once when placing a viewer so that a
/// later resize or offline render still scales the whole overlay together.</summary>
internal static class KeyViewerScale
{
  public static float Valid(float value) => value is >= .2f and <= 5f ? value : 1;

  public static float Reference(Vector2 screen, Vector2 window, IReadOnlyList<OverlayLayoutSettings> layouts)
  {
    if (screen.x > 0 && screen.y > 0 && window.x > 0 && window.y > 0)
    {
      // With letterboxing only the part of the window occupied by the game counts.
      float pointsPerPixel = Math.Min(window.x / screen.x, window.y / screen.y);
      float pointsPerUnit = pointsPerPixel * OverlayLayoutPosition.ScreenScale(screen.x, screen.y);
      if (pointsPerUnit > 0 && OverlayLayoutGeometry.Finite(pointsPerUnit))
        return Valid(1 / pointsPerUnit);
    }
    return Previous(layouts);
  }

  // No window available. Only reuse a common reference: individually resized
  // hand and foot elements must not arbitrarily choose one another's size.
  private static float Previous(IReadOnlyList<OverlayLayoutSettings> layouts)
  {
    if (layouts == null)
      return 1;
    float previous = 0;
    foreach (var layout in layouts)
    {
      if (
        layout == null
        || !layout.Enabled
        || !layout.Customized
        || layout.TemplateId != ElementNoteModViewer.TemplateId
      )
        continue;
      float scale = Valid(layout.Scale);
      if (previous > 0 && Math.Abs(previous - scale) > .0005f)
        return 1;
      previous = scale;
    }
    return previous > 0 ? (float)Math.Round(previous, 4) : 1;
  }

  // A player who already matched the old viewers keeps the identical physical
  // transform and anchor. Only record what 100% means for that placement.
  public static void RememberMatching(IReadOnlyList<OverlayLayoutSettings> layouts)
  {
    float previous = Previous(layouts);
    if (previous == 1)
      return;
    foreach (var layout in layouts)
      if (
        layout != null
        && layout.Customized
        && layout.TemplateId == OverlayElementKinds.KeyViewer
        && layout.KeyViewer?.ReferenceScale == 0
        && Math.Abs(layout.Scale - previous) <= .0005f
      )
        layout.KeyViewer.ReferenceScale = previous;
  }
}
