using Element.Configuration.KeyViewer;
using UnityEngine;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>Cross section of a note where the mesh and the native mask need exact side edges.</summary>
internal readonly struct KeyViewerRainSection
{
  public readonly float Outer;
  public readonly float Inner;
  public readonly float OuterAlpha;
  public readonly float InnerAlpha;

  public KeyViewerRainSection(
    float w,
    float h,
    float radius,
    float y,
    in KeyViewerNotePaint paint,
    float feather,
    bool outside = false
  )
  {
    float across = paint.Side == KeyViewerNoteBorderSide.Horizontal ? 0 : paint.Border;
    float along = paint.Side == KeyViewerNoteBorderSide.Vertical ? 0 : paint.Border;
    OuterAlpha = End(h, y, feather, outside);
    InnerAlpha = End(h - along, y, feather, outside);
    if (paint.Side == KeyViewerNoteBorderSide.Horizontal && along > 0)
      InnerAlpha *= OuterAlpha;
    Outer = w;
    Inner = Mathf.Max(0, w - across);
    if (y > h - radius && radius > 0)
    {
      // With AA off the rows follow the circular outline, including its inset.
      Outer = Arc(w, h, radius, y);
      Inner =
        paint.Side == KeyViewerNoteBorderSide.All
          ? Arc(Inner, h - along, Mathf.Max(0, radius - across), y)
          : Mathf.Min(Inner, Outer);
    }
  }

  private static float End(float extent, float y, float feather, bool outside)
  {
    if (feather > 0)
      return Mathf.Clamp01(1 - (y - extent) / feather);
    return y < extent || (y == extent && !outside) ? 1 : 0;
  }

  private static float Arc(float w, float h, float radius, float y)
  {
    float offset = Mathf.Min(y, h) - (h - radius);
    return w - radius + Mathf.Sqrt(Mathf.Max(0, radius * radius - offset * offset));
  }
}
