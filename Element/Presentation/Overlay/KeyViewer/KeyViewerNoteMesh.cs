using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using UnityEngine;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// CPU fallback for platforms without the rain shader. Each note is a rounded box with a one-pixel soft edge, its color and opacity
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
  private readonly float[] _across = new float[16]; // up to 7 lines a side
  private readonly float[] _along = new float[24];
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
  /// one screen pixel in viewer units. False only when this mesh is too full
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
    float aa = Mathf.Max(1e-3f, feather);
    float border = paint.BorderColor.a > 0 || paint.Border > 0 ? paint.Border : 0;
    // Where the rounded corners end, so a corner's fade stays in its corner.
    float radius = Mathf.Clamp(paint.Radius, 0, Mathf.Min(half, halfLength));
    bool borderAcross = border > 0 && paint.Side != KeyViewerNoteBorderSide.Horizontal;
    bool borderAlong = border > 0 && paint.Side != KeyViewerNoteBorderSide.Vertical;

    // Across: the glow's reach, the soft edge, the border's inner edge, on both sides.
    _acrossCount = 0;
    AddDepths(_across, ref _acrossCount, half, glow, aa, borderAcross ? border : 0, radius);
    // Along: the same at both ends, then where the fades and the track's ends bend the look.
    _alongCount = 0;
    float middle = lo + halfLength;
    AddDepths(_along, ref _alongCount, halfLength, glow, aa, borderAlong ? border : 0, radius);
    for (int i = 0; i < _alongCount; i++)
      _along[i] += middle;
    float first = _along[0],
      last = _along[_alongCount - 1];
    AddBend(0, first, last);
    AddBend(length, first, last);
    AddBend(reverse ? length - fadeBottom : fadeBottom, first, last);
    AddBend(reverse ? fadeTop : length - fadeTop, first, last);
    Sort(_along, _alongCount);

    int columns = _acrossCount,
      rows = _alongCount;
    if (Positions.Count + columns * rows > MaxVertices)
      return false;
    Vector2 across = new(-track.Along.y, track.Along.x);
    int start = Positions.Count;
    for (int r = 0; r < rows; r++)
    {
      float s = _along[r];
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
      float y = s - middle;
      int row = Colors.Count;
      for (int c = 0; c < columns; c++)
      {
        float x = _across[c];
        Vector2 point = center + across * x;
        Positions.Add(new Vector3(point.x, -point.y, 0));
        // Shade depends on |x|. Reuse the opposite column for the rounded
        // edge, glow and border. A narrow center line supplies its own color.
        int mirror = columns - 1 - c;
        Colors.Add(
          mirror < c && _across[mirror] == -x
            ? Colors[row + mirror]
            : Shade(
              x,
              y,
              half,
              halfLength,
              radius,
              paint,
              body,
              glowColor,
              glow,
              border,
              borderAcross,
              borderAlong,
              aa,
              fade
            )
        );
      }
    }
    for (int r = 0; r < rows - 1; r++)
    for (int c = 0; c < columns - 1; c++)
    {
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

  // The note shader at one point, (x, y) from the note's middle.
  private static Color32 Shade(
    float x,
    float y,
    float halfWidth,
    float halfLength,
    float radius,
    in KeyViewerNotePaint paint,
    Color body,
    Color glowColor,
    float glow,
    float border,
    bool borderAcross,
    bool borderAlong,
    float aa,
    float fade
  )
  {
    float qx = Mathf.Abs(x) - (halfWidth - radius),
      qy = Mathf.Abs(y) - (halfLength - radius);
    float outsideX = Mathf.Max(qx, 0),
      outsideY = Mathf.Max(qy, 0);
    float distance = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY) + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
    float outer = Mathf.Clamp01(1 - distance / aa);
    float inner = outer;
    if (border > 0)
    {
      if (borderAcross && borderAlong)
        inner = Mathf.Clamp01(1 - (distance + border) / aa);
      else
      {
        float edge = borderAcross ? halfWidth - Mathf.Abs(x) : halfLength - Mathf.Abs(y);
        inner = outer * (1 - Mathf.Clamp01((border - edge) / aa));
      }
    }
    float bodyAlpha = body.a * inner * fade;
    float borderAlpha = paint.BorderColor.a * (outer - inner) * fade;
    float glowAlpha = 0;
    if (glow > 0)
    {
      float falloff = Mathf.Clamp01(1 - Mathf.Max(distance, 0) / glow);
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
    float radius
  )
  {
    int before = count;
    if (glow > aa)
    {
      lines[count++] = -(half + glow);
      if (glow * .5f > aa)
        lines[count++] = -(half + glow * .5f);
    }
    lines[count++] = -(half + aa);
    lines[count++] = -half;
    if (border > 0 && border < half)
    {
      if (border - aa > 0)
        lines[count++] = -(half - border + aa);
      lines[count++] = -(half - border);
    }
    if (radius > aa * .5f && radius < half)
      lines[count++] = -(half - radius);
    Sort(lines, before, count);
    // Lines closer than a hundredth of a unit are one.
    int kept = before + 1;
    for (int i = before + 1; i < count; i++)
      if (lines[i] > lines[kept - 1] + 1e-2f)
        lines[kept++] = lines[i];
    count = kept;
    // The other side mirrors this one; a span too thin for the inner lines meets in the middle.
    int side = count - before;
    for (int i = side - 1; i >= 0; i--)
    {
      float mirrored = -lines[before + i];
      if (mirrored > lines[count - 1] + 1e-2f)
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
