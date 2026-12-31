using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using UnityEngine;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// CPU fallback for platforms without the rain shader. Each note is a rounded box with its color and opacity
/// running from the far end of the track to the key, a border on the chosen
/// sides, a glow fading with the square of the distance and scaled by the
/// note's own opacity, and fades at the track's ends. The colors are worked out at the corners of a grid laid on
/// each note where its look changes (its edges, its border, the glow's reach
/// and the fades' ends) and blended in between.
/// Positions are in the viewer's rect: x right, y up from its top left.
/// Nothing is allocated once the lists have grown.
/// </summary>
internal sealed class KeyViewerNoteMesh
{
  /// <summary>UGUI meshes index vertices with 16 bits: a note past this many vertices goes into the next mesh.</summary>
  public const int MaxVertices = 64000;

  // Grid lines along a note's width (c, from its middle) and length (s, from the track's start).
  private readonly float[] _across = new float[18]; // up to 7 lines and 2 splits per side
  private readonly float[] _along = new float[28];
  private int _acrossCount,
    _alongCount;

  public readonly List<Vector3> Positions = new(4096);
  public readonly List<Color32> Colors = new(4096);
  public readonly List<int> Triangles = new(8192);

  /// <summary>How many notes the last build drew.</summary>
  public int Drawn { get; private set; }

  public void Clear()
  {
    Positions.Clear();
    Colors.Clear();
    Triangles.Clear();
    Drawn = 0;
  }

  /// <summary>
  /// Adds one note from <paramref name="near"/> to <paramref name="far"/> along
  /// <paramref name="track"/>. <paramref name="reverse"/> says the track starts
  /// at its far end, so the key is at its end. <paramref name="feather"/> is
  /// one screen pixel in viewer units or zero with AA off. False only when this mesh is too full
  /// for the note: it goes into another one.
  /// </summary>
  public bool Add(
    in KeyViewerTrack track,
    in KeyViewerNotePaint paint,
    float near,
    float far,
    bool reverse,
    float fadeTop,
    float fadeBottom,
    float feather
  )
  {
    if (!paint.Visible || track.Length <= 0 || track.Width <= 0)
      return true;
    float lo = Mathf.Min(near, far),
      hi = Mathf.Max(near, far);
    float length = track.Length;
    // Cull a note once it is past the track.
    if (lo >= length || hi < 0)
      return true;
    lo = Mathf.Clamp(lo, 0, length);
    hi = Mathf.Clamp(hi, 0, length);
    float half = track.Width * .5f;
    float halfLength = (hi - lo) * .5f;
    float glow = paint.Glow;
    bool hardSides = track.AxisAligned || feather == 0;
    float border = paint.Border;
    // Where the rounded corners end, so a corner's fade stays in its corner.
    float radius = Mathf.Clamp(paint.Radius, 0, Mathf.Min(half, halfLength));
    bool borderAcross = border > 0 && paint.Side != KeyViewerNoteBorderSide.Horizontal;
    bool borderAlong = border > 0 && paint.Side != KeyViewerNoteBorderSide.Vertical;

    // Across: the glow's reach, the soft edge, the border's inner edge, on both sides.
    _acrossCount = 0;
    float inset = borderAcross ? border : 0;
    float sideFeather = hardSides && radius == 0 ? 0 : feather;
    AddDepths(_across, ref _acrossCount, half, glow, sideFeather, inset, feather > 0 ? radius : 0, hardSides);
    // Along: the same at both ends, then where the fades and the track's ends bend the look.
    _alongCount = 0;
    float middle = lo + halfLength;
    AddDepths(_along, ref _alongCount, halfLength, glow, feather, borderAlong ? border : 0, radius, feather == 0);
    float first = _along[0],
      last = _along[_alongCount - 1];
    AddBend(-middle, first, last);
    AddBend(length - middle, first, last);
    AddBend((reverse ? length - fadeBottom : fadeBottom) - middle, first, last);
    AddBend((reverse ? fadeTop : length - fadeTop) - middle, first, last);
    Sort(_along, _alongCount);

    int columns = _acrossCount,
      rows = _alongCount;
    if (Positions.Count + columns * rows > MaxVertices)
      return false;
    Vector2 across = new(-track.Along.y, track.Along.x);
    int start = Positions.Count;
    for (int r = 0; r < rows; r++)
    {
      float y = _along[r];
      float s = middle + y;
      // Where this row is from the key, measured along the track: 0 at the key.
      float fromKey = reverse ? length - s : s;
      float ratio = 1 - Mathf.Clamp01(fromKey / length);
      float fade = 1;
      if (fadeTop > 0)
        fade = Mathf.Min(fade, Mathf.Clamp01(ratio * length / fadeTop));
      if (fadeBottom > 0)
        fade = Mathf.Min(fade, Mathf.Clamp01((1 - ratio) * length / fadeBottom));
      Color body = Color.LerpUnclamped(paint.Top, paint.Bottom, ratio);
      Color glowColor = Color.LerpUnclamped(paint.GlowTop, paint.GlowBottom, ratio);
      Vector2 center = track.At(s);
      float absY = Mathf.Abs(y);
      bool sharp = hardSides && (feather == 0 || radius == 0 || absY <= halfLength - radius);
      KeyViewerRainSection section = sharp
        ? new(half, halfLength, radius, absY, paint, feather, Outside(_along, r, rows))
        : default;
      bool followArc = feather == 0 && radius > 0 && absY > halfLength - radius;
      int row = Colors.Count;
      for (int c = 0; c < columns; c++)
      {
        float column = _across[c];
        float x = column;
        if (followArc)
        {
          if (Mathf.Abs(column) == half)
            x = Mathf.Sign(column) * section.Outer;
          else if (Mathf.Abs(column) == half - inset)
            x = Mathf.Sign(column) * section.Inner;
        }
        Vector2 point = center + across * x;
        Positions.Add(new Vector3(point.x, -point.y, 0));
        // Shade depends on |x|. Reuse the opposite column for the rounded
        // edge, glow and border. A narrow center line supplies its own color.
        int mirror = columns - 1 - c;
        if (mirror < c && _across[mirror] == -column)
        {
          Colors.Add(Colors[row + mirror]);
          continue;
        }
        float outer = sharp ? section.OuterAlpha : 1,
          inner = sharp ? section.InnerAlpha : 1;
        if (hardSides)
        {
          bool outside = Outside(_across, c, columns);
          float offset = Mathf.Abs(column);
          if (!Inside(offset, half, outside))
            outer = 0;
          if (!Inside(offset, half - inset, outside))
            inner = 0;
        }
        Colors.Add(
          Shade(
            Mathf.Abs(x) - half,
            absY - halfLength,
            radius,
            paint,
            body,
            glowColor,
            sharp ? 0 : feather,
            outer,
            inner,
            fade
          )
        );
      }
    }
    for (int r = 0; r < rows - 1; r++)
    for (int c = 0; c < columns - 1; c++)
    {
      if (_across[c] == _across[c + 1] || _along[r] == _along[r + 1])
        continue;
      int a = start + r * columns + c;
      int b = a + columns;
      Triangles.Add(a);
      Triangles.Add(b);
      Triangles.Add(b + 1);
      Triangles.Add(a);
      Triangles.Add(b + 1);
      Triangles.Add(a + 1);
    }
    Drawn++;
    return true;
  }

  // x and y are signed distances to the straight edges. Hard rows already
  // have their coverage from the mesh, so only a glow needs the distance.
  private static Color32 Shade(
    float x,
    float y,
    float radius,
    in KeyViewerNotePaint paint,
    Color body,
    Color glowColor,
    float aa,
    float outer,
    float inner,
    float fade
  )
  {
    float distance = 0;
    if (aa > 0 || paint.Glow > 0)
    {
      float qx = x + radius,
        qy = y + radius;
      float outsideX = Mathf.Max(qx, 0),
        outsideY = Mathf.Max(qy, 0);
      distance = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY) + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
    }
    if (aa > 0)
    {
      outer *= Mathf.Clamp01(1 - distance / aa);
      if (paint.Border > 0)
      {
        float side = paint.Side == KeyViewerNoteBorderSide.Vertical ? x : y;
        inner *=
          paint.Side == KeyViewerNoteBorderSide.All
            ? Mathf.Clamp01(1 - (distance + paint.Border) / aa)
            : outer * Mathf.Clamp01(1 - (side + paint.Border) / aa);
      }
      else
        inner = outer;
    }
    float bodyAlpha = body.a * inner * fade;
    float borderAlpha = paint.BorderColor.a * (outer - inner) * fade;
    float glowAlpha = 0;
    if (paint.Glow > 0)
    {
      float falloff = Mathf.Clamp01(1 - Mathf.Max(distance, 0) / paint.Glow);
      glowAlpha = glowColor.a * body.a * falloff * falloff * fade;
    }
    float alpha = bodyAlpha + borderAlpha + glowAlpha;
    if (alpha <= 0)
      return new Color32((byte)(body.r * 255), (byte)(body.g * 255), (byte)(body.b * 255), 0);
    // The shader adds premultiplied colors and keeps only the alpha within 0 to 1, so where body and glow
    // add up past 1 (the glow reaches inside its own note) the colors stay and the note comes out brighter
    // than its color: the glow's 70% over a note at 80% is 1.36 times its color. The canvas blends straight
    // colors, so they divide by the alpha that is kept, not by the sum.
    float kept = Mathf.Min(alpha, 1f);
    float r = body.r * bodyAlpha + paint.BorderColor.r * borderAlpha + glowColor.r * glowAlpha;
    float g = body.g * bodyAlpha + paint.BorderColor.g * borderAlpha + glowColor.g * glowAlpha;
    float b = body.b * bodyAlpha + paint.BorderColor.b * borderAlpha + glowColor.b * glowAlpha;
    return new Color32(Byte(r / kept), Byte(g / kept), Byte(b / kept), Byte(kept));
  }

  // Coincident grid lines let the two adjacent cells have different colors at the same edge.
  private static bool Outside(float[] lines, int i, int count)
  {
    int neighbor = lines[i] < 0 ? i + 1 : i - 1;
    return neighbor >= 0 && neighbor < count && lines[i] == lines[neighbor];
  }

  private static bool Inside(float position, float extent, bool outside) =>
    position < extent || (position == extent && !outside);

  // Lines at these depths into a span of half-width `half` from both its sides,
  // as offsets from its middle: the glow's reach and its middle (the square
  // falloff drawn in two straight pieces), the soft edge, the border's inner
  // edge and where a rounded corner ends.
  private static void AddDepths(
    float[] lines,
    ref int count,
    float half,
    float glow,
    float aa,
    float border,
    float radius,
    bool split
  )
  {
    int before = count;
    if (glow > aa)
    {
      lines[count++] = -(half + glow);
      if (glow * .5f > aa)
        lines[count++] = -(half + glow * .5f);
    }
    if (aa > 0)
      lines[count++] = -(half + aa);
    lines[count++] = -half;
    if (border > 0 && border < half)
    {
      if (aa > 0 && border > aa)
        lines[count++] = -(half - border + aa);
      lines[count++] = -(half - border);
    }
    if (radius > 0)
      lines[count++] = -(half - radius);
    if (aa == 0 && radius > 0)
    {
      lines[count++] = -(half - radius * .5f);
      lines[count++] = -(half - radius * .125f);
    }
    Sort(lines, before, count);
    // Keep exact edge positions, even for a subpixel border.
    int kept = before + 1;
    for (int i = before + 1; i < count; i++)
      if (lines[i] > lines[kept - 1])
        lines[kept++] = lines[i];
    count = kept;
    if (split)
    {
      if (aa > 0 || glow > 0)
        lines[count++] = -half;
      if (border > 0 && border < half)
        lines[count++] = -(half - border);
      Sort(lines, before, count);
    }
    // The other side mirrors this one; a span too thin for the inner lines meets in the middle.
    int side = count - before;
    for (int i = side - 1; i >= 0; i--)
    {
      float mirrored = -lines[before + i];
      if (mirrored > 0)
        lines[count++] = mirrored;
    }
  }

  private void AddBend(float s, float first, float last)
  {
    if (s <= first + 1e-4f || s >= last - 1e-4f || _alongCount >= _along.Length)
      return;
    for (int i = 0; i < _alongCount; i++)
      if (Mathf.Abs(_along[i] - s) < 1e-3f)
        return;
    _along[_alongCount++] = s;
  }

  private static void Sort(float[] values, int count) => Sort(values, 0, count);

  private static void Sort(float[] values, int start, int end)
  {
    for (int i = start + 1; i < end; i++)
    {
      float value = values[i];
      int j = i - 1;
      for (; j >= start && values[j] > value; j--)
        values[j + 1] = values[j];
      values[j + 1] = value;
    }
  }

  private static byte Byte(float value) => (byte)(Mathf.Clamp01(value) * 255f + .5f);
}
