using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.Settings.JudgmentLimit;

/// <summary>A band of the judgment meter: square where the next band follows, round where the meter ends.</summary>
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class JudgmentBandGraphic : MaskableGraphic
{
  private const int Segments = 8;

  // The edge fades out over this much, as the cards' edges do: Canvas UI gets no MSAA.
  private const float Feather = .75f;

  private float _left,
    _right;

  public void Round(float left, float right)
  {
    _left = left;
    _right = right;
    SetVerticesDirty();
  }

  protected override void OnPopulateMesh(VertexHelper mesh)
  {
    mesh.Clear();
    Rect rect = rectTransform.rect;
    if (rect.width <= 0 || rect.height <= 0)
      return;
    mesh.AddVert(rect.center, color, Vector2.zero);
    Corner(mesh, new Vector2(rect.xMax - _right, rect.yMax - _right), _right, 0);
    Corner(mesh, new Vector2(rect.xMin + _left, rect.yMax - _left), _left, 1);
    Corner(mesh, new Vector2(rect.xMin + _left, rect.yMin + _left), _left, 2);
    Corner(mesh, new Vector2(rect.xMax - _right, rect.yMin + _right), _right, 3);
    const int points = (Segments + 1) * 4;
    for (int i = 0; i < points; i++)
    {
      int current = 1 + i * 2,
        next = 1 + (i + 1) % points * 2;
      mesh.AddTriangle(0, current, next);
      mesh.AddTriangle(current, current + 1, next + 1);
      mesh.AddTriangle(current, next + 1, next);
    }
  }

  // A quarter turn around center, counterclockwise from the right.
  private void Corner(VertexHelper mesh, Vector2 center, float radius, int quarter)
  {
    // A corner with no radius keeps one inner point. Turned past its center instead, the
    // triangles would overlap there and show as dotted lines on a faded band.
    float inner = Mathf.Max(0, radius - Feather * .5f),
      inset = inner - (radius - Feather * .5f);
    Vector2 inward = new(quarter is 0 or 3 ? -inset : inset, quarter < 2 ? -inset : inset);
    Color clear = color;
    clear.a = 0;
    for (int step = 0; step <= Segments; step++)
    {
      float angle = (quarter + (float)step / Segments) * Mathf.PI * .5f;
      Vector2 outward = new(Mathf.Cos(angle), Mathf.Sin(angle));
      mesh.AddVert(center + inward + outward * inner, color, Vector2.zero);
      mesh.AddVert(center + outward * (radius + Feather * .5f), clear, Vector2.zero);
    }
  }
}
