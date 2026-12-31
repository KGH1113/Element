using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using UnityEngine;
using static Element.Domain.KeyViewer.ViewerCoverRuns;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// A native surface behind the overlay needs the visible runs, not the four transparent corners
/// of a rain quad. Intersect upright notes with pixel rows at the same alpha cut as the other
/// overlay elements. Keep the mesh clipper for tilted tracks and soft one-axis borders.
/// </summary>
internal sealed class KeyViewerRainCover
{
  private const float Cut = 8f / 255;
  private KeyViewerNoteMesh _fallback;

  public void Add(
    in KeyViewerTrack track,
    in KeyViewerNotePaint paint,
    in KeyViewerNote note,
    bool reverse,
    float fadeTop,
    float fadeBottom,
    float feather,
    in Matrix4x4 matrix,
    int height,
    ViewerCoverRuns runs
  )
  {
    float middle = (note.Near + note.Far) * .5f;
    Vector2 at = track.At(middle);
    Vector3 center = matrix.MultiplyPoint3x4(new Vector3(at.x, -at.y));
    float cx = center.x,
      cy = height - center.y;
    Vector2 axis = track.Along;
    Vector3 along = matrix.MultiplyVector(new Vector3(axis.x, -axis.y));
    Vector3 across = matrix.MultiplyVector(new Vector3(-axis.y, -axis.x));
    float w = track.Width * .5f,
      h = (note.Far - note.Near) * .5f;
    float pad = Mathf.Max(feather, paint.Glow);
    float dx = Mathf.Abs(across.x) * (w + pad) + Mathf.Abs(along.x) * (h + pad);
    float dy = Mathf.Abs(across.y) * (w + pad) + Mathf.Abs(along.y) * (h + pad);
    if (cx + dx <= runs.Left || cx - dx >= runs.Right || cy + dy <= runs.Top || cy - dy >= runs.Bottom)
      return;

    float fromKey = reverse ? track.Length - middle : middle;
    if (
      Mathf.Abs(along.x) > 1e-6f
      || Mathf.Abs(across.y) > 1e-6f
      || (feather > 0 && paint.Border > 0 && paint.Side != KeyViewerNoteBorderSide.All)
    )
    {
      _fallback ??= new KeyViewerNoteMesh();
      _fallback.Clear();
      _fallback.Add(track, paint, note.Near, note.Far, reverse, fadeTop, fadeBottom, feather);
      ViewerDrawingCover.Trace(_fallback, matrix, height, runs);
      return;
    }
    if (Mathf.Abs(along.y) <= 1e-6f)
      return;

    float radius = Mathf.Min(paint.Radius, Mathf.Min(w, h));
    float scale = Mathf.Abs(across.x);
    bool aligned = track.AxisAligned;
    int first = Mathf.Max(runs.Top, FirstPixel(cy - dy, runs.Top, runs.Bottom));
    int end = Mathf.Min(runs.Bottom, FirstPixel(cy + dy, runs.Top, runs.Bottom));
    for (int row = first; row < end; row++)
    {
      float y = (cy - (row + .5f)) / along.y;
      float distance = reverse ? fromKey - y : fromKey + y;
      float t = Mathf.Clamp01(distance / track.Length);
      float fade = Fade(distance, track.Length, fadeTop, fadeBottom);
      float body = Mathf.LerpUnclamped(paint.Bottom.a, paint.Top.a, t) * fade;
      float glow = paint.Glow > 0 ? Mathf.LerpUnclamped(paint.GlowBottom.a, paint.GlowTop.a, t) * body : 0;
      float border = paint.BorderColor.a * fade;
      float offset = Mathf.Abs(y);
      float half,
        gap;
      if (feather == 0 || (aligned && (radius == 0 || offset <= h - radius)))
      {
        // A visible halo extends past both hard edges and fills the center.
        if (glow > Cut)
        {
          float light = paint.Glow * (1 - Mathf.Sqrt(Cut / glow));
          float extent = Chord(w, h, radius, offset, light) * scale;
          if (extent > 0)
          {
            runs.Add(
              row,
              FirstPixel(cx - extent, runs.Left, runs.Right),
              FirstPixel(cx + extent, runs.Left, runs.Right)
            );
            continue;
          }
        }
        if (offset > h && glow > 0)
        {
          float falloff = Mathf.Max(0, 1 - (offset - h) / paint.Glow);
          glow *= falloff * falloff;
        }
        var section = new KeyViewerRainSection(w, h, radius, offset, paint, feather);
        float edge = border * section.OuterAlpha + glow;
        float centerAlpha = edge + (body - border) * section.InnerAlpha;
        if (centerAlpha <= Cut && edge <= Cut)
          continue;
        half = (edge > Cut ? section.Outer : section.Inner) * scale;
        gap = centerAlpha > Cut ? 0 : section.Inner * scale;
      }
      else
      {
        // At soft corners, alpha interpolates from fill to rim. A border can be
        // transparent, or can itself be the only visible part of a ghost note.
        float fill = body + glow;
        float rim = fill + (border - body) * Mathf.Clamp01(paint.Border / feather);
        if (fill <= Cut && rim <= Cut)
          continue;
        float reach =
          rim <= Cut
            ? feather * (fill - Cut) / (body - border) - paint.Border
            : Outside(body, border, paint.Border, glow, paint.Glow, feather, rim);
        half = Chord(w, h, radius, offset, reach) * scale;
        if (aligned)
        {
          // The shader clips the body and rim to their straight sides even at
          // the corner. Only the glow can extend past that silhouette.
          float limit = border + glow > Cut ? w : w - paint.Border;
          if (glow > Cut)
            limit += paint.Glow * (1 - Mathf.Sqrt(Cut / glow));
          half = Mathf.Min(half, limit * scale);
        }
        gap = 0;
        if (fill <= Cut)
        {
          float hole = feather * (Cut - fill) / (border - body) - paint.Border;
          gap = Chord(w, h, radius, offset, hole) * scale;
          if (aligned)
            gap = Mathf.Min(gap, Mathf.Max(0, w - paint.Border) * scale);
        }
      }
      if (half <= gap)
        continue;
      int left = FirstPixel(cx - half, runs.Left, runs.Right);
      int right = FirstPixel(cx + half, runs.Left, runs.Right);
      if (gap <= 0)
        runs.Add(row, left, right);
      else
      {
        runs.Add(row, left, FirstPixel(cx - gap, runs.Left, runs.Right));
        runs.Add(row, FirstPixel(cx + gap, runs.Left, runs.Right), right);
      }
    }
  }

  // The rounded rectangle at signed distance d, intersected with the current row.
  private static float Chord(float w, float h, float radius, float y, float d)
  {
    if (y >= h + d || w + d <= 0)
      return 0;
    float offset = y - (h - radius);
    if (offset <= 0)
      return w + d;
    float r = radius + d;
    return w - radius + Mathf.Sqrt(Mathf.Max(0, r * r - offset * offset));
  }

  private static float Outside(float body, float border, float width, float glow, float size, float aa, float rim)
  {
    if (glow <= 0)
    {
      if (width <= 0)
        return aa * (1 - Cut / body);
      // The inner edge can end within the outer feather on a subpixel border.
      return border * width / aa >= Cut ? aa * (1 - Cut / border) : aa * (rim - Cut) / body;
    }
    if (glow > Cut)
    {
      float reach = size * (1 - Mathf.Sqrt(Cut / glow));
      if (reach >= aa)
        return reach;
    }
    // Only a very faint halo overlaps the one-pixel feather here. Locate the combined cut to 1/32px.
    float lo = 0,
      hi = aa;
    for (int i = 0; i < 5; i++)
    {
      float d = (lo + hi) * .5f;
      float outer = 1 - d / aa;
      float inner = Mathf.Max(0, outer - width / aa);
      float light = Mathf.Max(0, 1 - d / size);
      if (inner * body + (outer - inner) * border + light * light * glow > Cut)
        lo = d;
      else
        hi = d;
    }
    return (lo + hi) * .5f;
  }

  private static float Fade(float d, float length, float top, float bottom)
  {
    float fade = top > 0 ? Mathf.Clamp01((length - d) / top) : 1;
    return bottom > 0 ? Mathf.Min(fade, Mathf.Clamp01(d / bottom)) : fade;
  }
}
