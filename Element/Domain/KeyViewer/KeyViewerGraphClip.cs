using System;
using UnityEngine;

namespace Element.Domain.KeyViewer;

/// <summary>
/// Cuts shapes to a box with rounded corners (x right, y down, from the box's
/// top left), so a graph never spills past its styled box. Only a shape that
/// touches an edge or a corner is cut; one in the middle passes untouched.
/// Nothing is allocated once the box's shape is set.
/// </summary>
internal sealed class KeyViewerGraphClip
{
  /// <summary>The most vertices a shape may have going in.</summary>
  public const int MaxShape = 16;

  private const int MaxArc = 16;
  private const int MaxEdges = 4 * (MaxArc + 1);

  /// <summary>How long the array a cut shape goes into must be.</summary>
  public const int Capacity = MaxShape + MaxEdges;

  private readonly Vector2[] _edge = new Vector2[MaxEdges];
  private readonly Vector2[] _a = new Vector2[Capacity];
  private readonly Vector2[] _b = new Vector2[Capacity];
  private int _edges;
  private float _width = -1,
    _height = -1,
    _radius = -1;

  public float Width => _width;
  public float Height => _height;

  /// <summary>The corner radius in use: what was asked for, no more than half the box's shorter side.</summary>
  public float Radius => _radius;

  /// <summary>Shapes the box. A radius beyond half its shorter side is the half.</summary>
  public void Set(float width, float height, float radius)
  {
    width = Mathf.Max(0, width);
    height = Mathf.Max(0, height);
    radius = Mathf.Clamp(radius, 0, Mathf.Min(width, height) * .5f);
    if (width == _width && height == _height && radius == _radius)
      return;
    _width = width;
    _height = height;
    _radius = radius;
    _edges = 0;
    if (radius <= 0)
    {
      _edge[_edges++] = new Vector2(0, 0);
      _edge[_edges++] = new Vector2(width, 0);
      _edge[_edges++] = new Vector2(width, height);
      _edge[_edges++] = new Vector2(0, height);
      return;
    }
    int arcs = Mathf.Clamp(Mathf.CeilToInt(radius / 2f), 2, MaxArc);
    // Clockwise on screen: top left, top right, bottom right, bottom left.
    Corner(radius, radius, 180, arcs);
    Corner(width - radius, radius, 270, arcs);
    Corner(width - radius, height - radius, 0, arcs);
    Corner(radius, height - radius, 90, arcs);
  }

  /// <summary>Whether a shape inside these bounds may go outside the box or into a rounded corner, so it must be cut.</summary>
  public bool Touches(float minX, float minY, float maxX, float maxY)
  {
    if (minX < 0 || minY < 0 || maxX > _width || maxY > _height)
      return true;
    float r = _radius;
    if (r <= 0)
      return false;
    bool left = minX < r,
      right = maxX > _width - r,
      top = minY < r,
      bottom = maxY > _height - r;
    return (left && top) || (right && top) || (left && bottom) || (right && bottom);
  }

  /// <summary>
  /// Cuts a convex shape to the box into <paramref name="result"/> (at least
  /// <see cref="Capacity"/> long). Returns how many vertices are left, none
  /// when the shape is wholly outside.
  /// </summary>
  public int Cut(Vector2[] shape, int count, Vector2[] result)
  {
    if (count > MaxShape)
      throw new ArgumentException("A shape has at most " + MaxShape + " vertices.", nameof(shape));
    if (_edges == 0 || count < 3 || _width <= 0 || _height <= 0)
      return 0;
    Array.Copy(shape, _a, count);
    Vector2[] from = _a,
      to = _b;
    for (int e = 0; e < _edges && count > 0; e++)
    {
      Vector2 start = _edge[e],
        end = _edge[(e + 1) % _edges];
      Vector2 along = end - start;
      int kept = 0;
      Vector2 previous = from[count - 1];
      float previousSide = Side(along, start, previous);
      for (int i = 0; i < count; i++)
      {
        Vector2 current = from[i];
        float side = Side(along, start, current);
        if (side >= 0)
        {
          if (previousSide < 0)
            to[kept++] = Cross(previous, current, previousSide, side);
          to[kept++] = current;
        }
        else if (previousSide >= 0)
          to[kept++] = Cross(previous, current, previousSide, side);
        previous = current;
        previousSide = side;
      }
      count = kept;
      (from, to) = (to, from);
    }
    Array.Copy(from, result, count);
    return count;
  }

  private void Corner(float centerX, float centerY, float startDegrees, int arcs)
  {
    for (int i = 0; i <= arcs; i++)
    {
      float angle = (startDegrees + 90f * i / arcs) * Mathf.Deg2Rad;
      _edge[_edges++] = new Vector2(centerX + Mathf.Cos(angle) * _radius, centerY + Mathf.Sin(angle) * _radius);
    }
  }

  // Positive inside: the box is clockwise on screen, which is positive turning with y down.
  private static float Side(Vector2 along, Vector2 start, Vector2 point) =>
    along.x * (point.y - start.y) - along.y * (point.x - start.x);

  private static Vector2 Cross(Vector2 a, Vector2 b, float sideA, float sideB) =>
    a + (b - a) * (sideA / (sideA - sideB));
}
