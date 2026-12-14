using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>
/// The canvas's dot grid, as ElementNote's: a dot at every grid step, every
/// few steps when zoomed out so dots stay apart. Redrawn only when the view moves.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class KeyViewerGridGraphic : MaskableGraphic
{
  // Dots closer than this on screen (UI units) are thinned out.
  private const float MinimumSpacing = 10;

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

  protected override void OnPopulateMesh(VertexHelper mesh)
  {
    mesh.Clear();
    Rect rect = rectTransform.rect;
    float spacing = _step * _zoom;
    if (spacing <= 0)
      return;
    while (spacing < MinimumSpacing)
      spacing *= 2;
    float radius = 1f;
    Color32 dot = color;
    float startX = Mathf.Repeat(_pan.x, spacing),
      startY = Mathf.Repeat(_pan.y, spacing);
    for (float y = startY; y < rect.height; y += spacing)
    for (float x = startX; x < rect.width; x += spacing)
    {
      if (mesh.currentVertCount > 60000)
        return;
      Vector2 center = new(rect.xMin + x, rect.yMax - y);
      int start = mesh.currentVertCount;
      mesh.AddVert(center + new Vector2(-radius, -radius), dot, Vector2.zero);
      mesh.AddVert(center + new Vector2(-radius, radius), dot, Vector2.zero);
      mesh.AddVert(center + new Vector2(radius, radius), dot, Vector2.zero);
      mesh.AddVert(center + new Vector2(radius, -radius), dot, Vector2.zero);
      mesh.AddTriangle(start, start + 1, start + 2);
      mesh.AddTriangle(start, start + 2, start + 3);
    }
  }
}
