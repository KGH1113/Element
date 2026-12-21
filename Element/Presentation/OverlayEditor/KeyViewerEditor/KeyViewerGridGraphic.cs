using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>
/// The canvas's grid, as ElementNote draws it: fine one-pixel square lines at
/// every grid step. Zoomed out the fine lines fade away and only every fourth
/// line stays, then every eighth, so the grid thins instead of turning to mush.
/// Redrawn only when the view moves; its color is the line's color at full strength.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class KeyViewerGridGraphic : MaskableGraphic
{
  // Fine lines are fully drawn from this many area units apart and gone below the lower one.
  private const float FineGone = 3;
  private const float FineFull = 7;

  // Every fourth line is a stronger one; zoomed out they alone remain, spread at least this far apart.
  private const int MajorEvery = 4;
  private const float MajorMinimum = 12;
  private const float MajorStrength = 1.5f;

  // A mesh holds 65,000 vertices; a view this dense is not worth drawing.
  private const int MaxVertices = 60000;

  private Vector2 _pan;
  private float _zoom = 1;
  private float _step = 5;

  /// <summary>Where the canvas's origin sits in this rect (top left, y down) and its zoom.</summary>
  public void SetView(Vector2 pan, float zoom, float step)
  {
    if (pan == _pan && zoom == _zoom && step == _step)
      return;
    _pan = pan;
    _zoom = zoom;
    _step = step;
    SetVerticesDirty();
  }

  /// <summary>How strong the fine lines are at a spacing of <paramref name="spacing"/> area units, 0 to 1.</summary>
  public static float FineStrength(float spacing) =>
    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FineGone, FineFull, spacing));

  protected override void OnPopulateMesh(VertexHelper mesh)
  {
    mesh.Clear();
    Rect rect = rectTransform.rect;
    float spacing = _step * _zoom;
    if (spacing <= 0 || rect.width <= 0 || rect.height <= 0)
      return;
    float fine = FineStrength(spacing);
    // Only the major lines when the fine ones are gone, and fewer of those as they crowd.
    int stride = 1;
    while (spacing * MajorEvery * stride < MajorMinimum)
      stride *= 2;
    int increment = fine > 0 ? 1 : MajorEvery * stride;
    Color minor = color,
      major = color;
    minor.a = color.a * fine;
    major.a = Mathf.Min(1, color.a * MajorStrength);
    Lines(mesh, rect, true, spacing, increment, stride, minor, major);
    Lines(mesh, rect, false, spacing, increment, stride, minor, major);
  }

  private void Lines(
    VertexHelper mesh,
    Rect rect,
    bool vertical,
    float spacing,
    int increment,
    int stride,
    Color minor,
    Color major
  )
  {
    float extent = vertical ? rect.width : rect.height,
      pan = vertical ? _pan.x : _pan.y;
    int first = Mathf.CeilToInt(-pan / spacing),
      last = Mathf.FloorToInt((extent - pan) / spacing);
    // Start on a multiple of the increment so a line keeps its rank as the view pans.
    first = Mathf.CeilToInt(first / (float)increment) * increment;
    for (int k = first; k <= last; k += increment)
    {
      bool strong = Mod(k, MajorEvery) == 0;
      if (strong && Mod(k / MajorEvery, stride) != 0)
        continue;
      Color c = strong ? major : minor;
      if (c.a <= 0)
        continue;
      if (mesh.currentVertCount + 4 > MaxVertices)
        return;
      // One whole pixel wide, on a pixel, so a line is never a blur.
      float at = Mathf.Floor(pan + k * spacing);
      if (vertical)
        Quad(mesh, rect.xMin + at, rect.yMin, rect.xMin + at + 1, rect.yMax, c);
      else
        Quad(mesh, rect.xMin, rect.yMax - at - 1, rect.xMax, rect.yMax - at, c);
    }
  }

  private static int Mod(int value, int by) => (value % by + by) % by;

  private static void Quad(VertexHelper mesh, float left, float bottom, float right, float top, Color color)
  {
    int start = mesh.currentVertCount;
    mesh.AddVert(new Vector3(left, bottom), color, Vector2.zero);
    mesh.AddVert(new Vector3(left, top), color, Vector2.zero);
    mesh.AddVert(new Vector3(right, top), color, Vector2.zero);
    mesh.AddVert(new Vector3(right, bottom), color, Vector2.zero);
    mesh.AddTriangle(start, start + 1, start + 2);
    mesh.AddTriangle(start, start + 2, start + 3);
  }
}
