using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>
/// The overview: every box as a small block, and the part of the canvas the
/// view shows as a frame. Drawn in one mesh, rebuilt only when told the canvas
/// or the view moved. Its color is the accent (the frame and the picked blocks).
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class KeyViewerOverviewGraphic : MaskableGraphic
{
  private readonly List<KeyViewerOverviewBox> _boxes = new();
  private KeyViewerOverviewMap _map;
  private Rect _view;

  /// <summary>Draws <paramref name="boxes"/> and the frame of <paramref name="view"/> (canvas units) through <paramref name="map"/>.</summary>
  public void Show(KeyViewerOverviewMap map, IReadOnlyList<KeyViewerOverviewBox> boxes, Rect view)
  {
    _map = map;
    _view = view;
    _boxes.Clear();
    for (int i = 0; i < boxes.Count; i++)
      _boxes.Add(boxes[i]);
    SetVerticesDirty();
  }

  protected override void OnPopulateMesh(VertexHelper mesh)
  {
    mesh.Clear();
    if (!_map.Valid)
      return;
    Rect local = rectTransform.rect;
    Rect bounds = new(0, 0, local.width, local.height);
    Color accent = color;
    Color idle = new(1, 1, 1, .55f);
    foreach (KeyViewerOverviewBox box in _boxes)
    {
      Rect at = _map.ToOverview(box.Box);
      // Never smaller than two units, so a far-off box still shows.
      Rect drawn = new(at.x, at.y, Mathf.Max(2, at.width), Mathf.Max(2, at.height));
      Quad(mesh, local, Clip(drawn, bounds), box.Picked ? accent : idle);
    }

    Rect frame = Clip(_map.ToOverview(_view), bounds);
    if (frame.width <= 0 || frame.height <= 0)
      return;
    Color fill = new(accent.r, accent.g, accent.b, .16f);
    Quad(mesh, local, frame, fill);
    float line = Mathf.Min(1, Mathf.Min(frame.width, frame.height) * .5f);
    Quad(mesh, local, Rect.MinMaxRect(frame.xMin, frame.yMin, frame.xMax, frame.yMin + line), accent);
    Quad(mesh, local, Rect.MinMaxRect(frame.xMin, frame.yMax - line, frame.xMax, frame.yMax), accent);
    Quad(mesh, local, Rect.MinMaxRect(frame.xMin, frame.yMin + line, frame.xMin + line, frame.yMax - line), accent);
    Quad(mesh, local, Rect.MinMaxRect(frame.xMax - line, frame.yMin + line, frame.xMax, frame.yMax - line), accent);
  }

  private static Rect Clip(Rect box, Rect bounds) =>
    Rect.MinMaxRect(
      Mathf.Clamp(box.xMin, bounds.xMin, bounds.xMax),
      Mathf.Clamp(box.yMin, bounds.yMin, bounds.yMax),
      Mathf.Clamp(box.xMax, bounds.xMin, bounds.xMax),
      Mathf.Clamp(box.yMax, bounds.yMin, bounds.yMax)
    );

  // A rect from the overview's top left (y down), written in this graphic's own space.
  private static void Quad(VertexHelper mesh, Rect local, Rect box, Color color)
  {
    if (box.width <= 0 || box.height <= 0)
      return;
    float left = local.xMin + box.xMin,
      right = local.xMin + box.xMax,
      top = local.yMax - box.yMin,
      bottom = local.yMax - box.yMax;
    int start = mesh.currentVertCount;
    mesh.AddVert(new Vector3(left, bottom), color, Vector2.zero);
    mesh.AddVert(new Vector3(left, top), color, Vector2.zero);
    mesh.AddVert(new Vector3(right, top), color, Vector2.zero);
    mesh.AddVert(new Vector3(right, bottom), color, Vector2.zero);
    mesh.AddTriangle(start, start + 1, start + 2);
    mesh.AddTriangle(start, start + 2, start + 3);
  }
}
