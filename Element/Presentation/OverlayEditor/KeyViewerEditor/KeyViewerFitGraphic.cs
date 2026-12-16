using Element.Presentation.Ui.Graphics;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>Four corner brackets: fit everything in the view. Drawn as strokes, so no font has to carry it.</summary>
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class KeyViewerFitGraphic : UiVectorGraphic
{
  protected override void OnPopulateMesh(VertexHelper mesh)
  {
    mesh.Clear();
    Corner(mesh, 4, 9, 4, 4, 9, 4);
    Corner(mesh, 15, 4, 20, 4, 20, 9);
    Corner(mesh, 4, 15, 4, 20, 9, 20);
    Corner(mesh, 20, 15, 20, 20, 15, 20);
  }

  private void Corner(VertexHelper mesh, float x1, float y1, float cx, float cy, float x2, float y2)
  {
    BeginPath();
    PathPoint(x1, y1);
    PathPoint(cx, cy);
    PathPoint(x2, y2);
    Stroke(mesh);
  }
}
