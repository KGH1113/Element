using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// Every note of one key viewer as one mesh, behind its keys. The mesh is
/// built by <see cref="KeyViewerNoteMesh"/> and handed straight to the
/// renderer, without going through a vertex helper.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class KeyViewerNotesGraphic : MaskableGraphic
{
  public KeyViewerNoteMesh Notes { get; } = new();

  /// <summary>Counts up each time the mesh goes to the renderer.</summary>
  public int DrawnVersion { get; private set; }

  /// <summary>Draws what <see cref="Notes"/> holds now.</summary>
  public void Commit() => SetVerticesDirty();

  protected override void UpdateGeometry()
  {
    Mesh mesh = workerMesh;
    mesh.Clear();
    mesh.SetVertices(Notes.Positions);
    mesh.SetColors(Notes.Colors);
    mesh.SetTriangles(Notes.Triangles, 0);
    canvasRenderer.SetMesh(mesh);
    DrawnVersion++;
  }

  protected override void OnPopulateMesh(VertexHelper mesh) => mesh.Clear();
}
