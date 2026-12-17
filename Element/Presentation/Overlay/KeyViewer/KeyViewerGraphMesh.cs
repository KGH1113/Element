using System.Collections.Generic;
using Element.Domain.KeyViewer;
using UnityEngine;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// Builds a stat's graph into one mesh the way ElementNote's graph panel draws
/// it, inside a box with its top left at the rect's top left and y down: the
/// numbers run left (oldest) to right, the box's height is the biggest number
/// since the start. A line graph is a translucent fill under a line that
/// fades in from the left, with the average as a dashed line across it; a bar
/// graph is rounded bars fading in the same way. Everything is cut to the
/// box's rounded corners. Colors only change with x, so the cut needs no
/// colors of its own. Nothing is allocated once the lists have grown.
/// </summary>
internal sealed class KeyViewerGraphMesh
{
  /// <summary>UGUI meshes index vertices with 16 bits; the rest of a graph that would pass this is left out.</summary>
  public const int MaxVertices = 64000;

  // Where a zero sits, as a part of the height: just under the box, so the line of zeros is hidden.
  private const float Baseline = 1.01f;
  private const float LineHalf = 1;
  private const float MiterLimit = 2;
  private const float AverageHalf = .5f;
  private const float Dash = 2;
  private const float BarGap = 1;
  private const float BarRadius = 2;
  private const float FillFrom = .05f,
    FillTo = .15f;
  private const float LineFrom = .3f,
    LineTo = 1;
  private const float BarFrom = .3f,
    BarTo = 1;
  private const float AverageAlpha = .5f;

  public readonly List<Vector3> Positions = new(1024);
  public readonly List<Color32> Colors = new(1024);
  public readonly List<int> Triangles = new(2048);

  private readonly KeyViewerGraphClip _clip = new();
  private readonly Vector2[] _shape = new Vector2[KeyViewerGraphClip.MaxShape];
  private readonly Vector2[] _cut = new Vector2[KeyViewerGraphClip.Capacity];
  private Vector2[] _points = new Vector2[64];
  private Vector2[] _inLeft = new Vector2[64],
    _inRight = new Vector2[64],
    _outLeft = new Vector2[64],
    _outRight = new Vector2[64];
  private Vector2[] _direction = new Vector2[64];
  private float[] _length = new float[64];

  private Rect _rect;
  private byte _r,
    _g,
    _b;
  private float _alpha;
  private float _gradientX,
    _gradientWidth,
    _from,
    _to;

  public void Clear()
  {
    Positions.Clear();
    Colors.Clear();
    Triangles.Clear();
  }

  /// <summary>
  /// Draws <paramref name="history"/> into the lists inside <paramref name="rect"/>,
  /// cut to its corners of <paramref name="radius"/>. <paramref name="color"/>'s own opacity multiplies every part.
  /// </summary>
  public void Build(KeyViewerGraphHistory history, Rect rect, float radius, bool bars, bool showAverage, Color color) =>
    Build((IKeyViewerGraphSamples)history, rect, radius, bars, showAverage, color);

  /// <summary>The same for any numbers the graph is to draw, such as the ones <see cref="KeyViewerGraphMotion"/> has got to so far.</summary>
  public void Build(IKeyViewerGraphSamples history, Rect rect, float radius, bool bars, bool showAverage, Color color)
  {
    Clear();
    float width = rect.width,
      height = rect.height;
    if (history == null || history.Count < 2 || width <= 0 || height <= 0 || color.a <= 0)
      return;
    _rect = rect;
    _clip.Set(width, height, radius);
    _r = ToByte(color.r);
    _g = ToByte(color.g);
    _b = ToByte(color.b);
    _alpha = Mathf.Clamp01(color.a);
    if (bars)
      Bars(history, width, height);
    else
      Line(history, width, height, showAverage);
  }

  private void Line(IKeyViewerGraphSamples history, float width, float height, bool showAverage)
  {
    int count = history.Count;
    Grow(count);
    float max = history.Max;
    float baseline = height * Baseline;
    bool any = false;
    for (int i = 0; i < count; i++)
    {
      float value = history[i];
      float y = value <= 0 ? baseline : height - Mathf.Min(value / max, 1) * height;
      _points[i] = new Vector2(width * i / (count - 1), y);
      any |= value > 0;
    }

    Gradient(0, width, FillFrom, FillTo);
    for (int i = 0; i + 1 < count; i++)
    {
      Vector2 a = _points[i],
        b = _points[i + 1];
      if (a.y >= baseline && b.y >= baseline)
        continue;
      _shape[0] = a;
      _shape[1] = b;
      _shape[2] = new Vector2(b.x, baseline);
      _shape[3] = new Vector2(a.x, baseline);
      Add(_shape, 4);
    }

    if (showAverage)
    {
      Gradient(0, width, AverageAlpha, AverageAlpha);
      float y = height - Mathf.Min(history.Average / max, 1) * height;
      for (float x = 0; x < width; x += Dash * 2)
      {
        float end = Mathf.Min(x + Dash, width);
        _shape[0] = new Vector2(x, y - AverageHalf);
        _shape[1] = new Vector2(end, y - AverageHalf);
        _shape[2] = new Vector2(end, y + AverageHalf);
        _shape[3] = new Vector2(x, y + AverageHalf);
        Add(_shape, 4);
      }
    }

    if (any)
    {
      Gradient(0, width, LineFrom, LineTo);
      Stroke(count, LineHalf);
    }
  }

  // The polyline as one strip of quads that never overlap, so its translucency stays even:
  // a corner takes a miter, or a bevel when it is too sharp.
  private void Stroke(int count, float half)
  {
    int segments = count - 1;
    for (int j = 0; j < segments; j++)
    {
      Vector2 step = _points[j + 1] - _points[j];
      float length = step.magnitude;
      _length[j] = length;
      _direction[j] = length > 1e-6f ? step / length : Vector2.right;
    }

    Vector2 first = Normal(_direction[0]) * half;
    _outLeft[0] = _points[0] + first;
    _outRight[0] = _points[0] - first;
    Vector2 last = Normal(_direction[segments - 1]) * half;
    _inLeft[count - 1] = _points[count - 1] + last;
    _inRight[count - 1] = _points[count - 1] - last;

    for (int j = 1; j < count - 1; j++)
      Join(j, half);

    for (int j = 0; j < segments; j++)
    {
      _shape[0] = _outLeft[j];
      _shape[1] = _outRight[j];
      _shape[2] = _inRight[j + 1];
      Add(_shape, 3);
      _shape[1] = _inRight[j + 1];
      _shape[2] = _inLeft[j + 1];
      Add(_shape, 3);
    }
  }

  private void Join(int j, float half)
  {
    Vector2 point = _points[j];
    Vector2 d0 = _direction[j - 1],
      d1 = _direction[j];
    Vector2 n0 = Normal(d0),
      n1 = Normal(d1);
    Vector2 sum = n0 + n1;
    float sumLength = sum.magnitude;
    float miter = sumLength > 1e-4f ? half * 2 / sumLength : float.MaxValue;
    Vector2 bisector = sumLength > 1e-4f ? sum / sumLength : n0;
    if (miter <= half * MiterLimit)
    {
      Vector2 offset = bisector * miter;
      _inLeft[j] = _outLeft[j] = point + offset;
      _inRight[j] = _outRight[j] = point - offset;
      return;
    }

    // Too sharp for a miter: the outer side is cut off flat, the inner side meets itself.
    bool leftIsInner = d0.x * d1.y - d0.y * d1.x > 0;
    float inner = Mathf.Min(miter, Mathf.Min(_length[j - 1], _length[j]));
    Vector2 meet = point + bisector * (leftIsInner ? inner : -inner);
    Vector2 outerIn = point + n0 * (leftIsInner ? -half : half);
    Vector2 outerOut = point + n1 * (leftIsInner ? -half : half);
    if (leftIsInner)
    {
      _inLeft[j] = _outLeft[j] = meet;
      _inRight[j] = outerIn;
      _outRight[j] = outerOut;
    }
    else
    {
      _inRight[j] = _outRight[j] = meet;
      _inLeft[j] = outerIn;
      _outLeft[j] = outerOut;
    }
    _shape[0] = meet;
    _shape[1] = outerIn;
    _shape[2] = outerOut;
    Add(_shape, 3);
  }

  private void Bars(IKeyViewerGraphSamples history, float width, float height)
  {
    int count = history.Count;
    float max = history.Max;
    float bar = (width - BarGap * (count - 1)) / count;
    if (bar <= 0)
      return;
    float pitch = bar + BarGap;
    int first = -1,
      last = -1;
    for (int i = 0; i < count; i++)
    {
      if (history[i] <= 0)
        continue;
      if (first < 0)
        first = i;
      last = i;
    }
    if (first < 0)
      return;
    // The fade runs across the bars that are drawn, not across the box.
    float from = first * pitch;
    Gradient(from, last * pitch + bar - from, BarFrom, BarTo);
    for (int i = first; i <= last; i++)
    {
      float value = history[i];
      if (value <= 0)
        continue;
      float tall = Mathf.Min(value / max, 1) * height;
      float top = height - tall;
      float x = i * pitch,
        right = x + bar;
      float rx = Mathf.Min(BarRadius, bar * .5f),
        ry = Mathf.Min(BarRadius, tall);
      _shape[0] = new Vector2(x, height);
      _shape[1] = new Vector2(x, top + ry);
      _shape[2] = new Vector2(x + rx * .25f, top + ry * .25f);
      _shape[3] = new Vector2(x + rx, top);
      _shape[4] = new Vector2(right - rx, top);
      _shape[5] = new Vector2(right - rx * .25f, top + ry * .25f);
      _shape[6] = new Vector2(right, top + ry);
      _shape[7] = new Vector2(right, height);
      Add(_shape, 8);
    }
  }

  // A convex shape, cut to the box where it touches its edge or a corner, as a fan of triangles.
  private void Add(Vector2[] shape, int count)
  {
    float minX = shape[0].x,
      maxX = minX,
      minY = shape[0].y,
      maxY = minY;
    for (int i = 1; i < count; i++)
    {
      Vector2 p = shape[i];
      minX = Mathf.Min(minX, p.x);
      maxX = Mathf.Max(maxX, p.x);
      minY = Mathf.Min(minY, p.y);
      maxY = Mathf.Max(maxY, p.y);
    }
    Vector2[] drawn = shape;
    if (_clip.Touches(minX, minY, maxX, maxY))
    {
      count = _clip.Cut(shape, count, _cut);
      drawn = _cut;
    }
    if (count < 3 || Positions.Count + count > MaxVertices)
      return;
    int start = Positions.Count;
    for (int i = 0; i < count; i++)
    {
      Vector2 p = drawn[i];
      Positions.Add(new Vector3(_rect.xMin + p.x, _rect.yMax - p.y, 0));
      Colors.Add(ColorAt(p.x));
    }
    for (int i = 1; i + 1 < count; i++)
    {
      Triangles.Add(start);
      Triangles.Add(start + i);
      Triangles.Add(start + i + 1);
    }
  }

  // The opacity goes from one end to the other across [x, x + width] and holds beyond.
  private void Gradient(float x, float width, float from, float to)
  {
    _gradientX = x;
    _gradientWidth = width;
    _from = from;
    _to = to;
  }

  private Color32 ColorAt(float x)
  {
    float t = _gradientWidth > 0 ? Mathf.Clamp01((x - _gradientX) / _gradientWidth) : 1;
    float alpha = _alpha * (_from + (_to - _from) * t);
    return new Color32(_r, _g, _b, ToByte(alpha));
  }

  private void Grow(int count)
  {
    if (_points.Length >= count)
      return;
    int size = Mathf.Max(count, _points.Length * 2);
    _points = new Vector2[size];
    _inLeft = new Vector2[size];
    _inRight = new Vector2[size];
    _outLeft = new Vector2[size];
    _outRight = new Vector2[size];
    _direction = new Vector2[size];
    _length = new float[size];
  }

  private static Vector2 Normal(Vector2 direction) => new(-direction.y, direction.x);

  private static byte ToByte(float value) => (byte)Mathf.Clamp(Mathf.RoundToInt(value * 255), 0, 255);
}
