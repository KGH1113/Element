using Element.Configuration.KeyViewer;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// Hands a viewer's notes straight to the canvas, behind its keys.
/// Only the CPU fallback can require more than one graphic per viewer.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class KeyViewerNotesGraphic : MaskableGraphic
{
  private KeyViewerNoteMesh _notes;
  public KeyViewerNoteMesh Notes => _notes ??= new();
  public KeyViewerRainMesh Rain { get; private set; }
  public override Texture mainTexture => Rain?.Styles ?? base.mainTexture;
  public int Drawn => Rain?.Drawn ?? _notes?.Drawn ?? 0;

  public void Configure(Shader shader, KeyViewerNotePaint[] paints, KeyViewerNoteSettings settings, float feather)
  {
    if (shader == null || paints.Length == 0 || paints.Length > SystemInfo.maxTextureSize)
    {
      if (Rain != null)
      {
        material = null;
        Rain.Dispose();
        Rain = null;
      }
      return;
    }
    Rain ??= new KeyViewerRainMesh(shader);
    Rain.Configure(paints, settings, feather);
    material = Rain.Material;
    SetMaterialDirty();
  }

  /// <summary>Counts up each time the mesh goes to the renderer.</summary>
  public int DrawnVersion { get; private set; }

  /// <summary>Queues one upload for the current frame.</summary>
  public void Commit() => SetVerticesDirty();

  protected override void UpdateGeometry()
  {
    Mesh mesh = workerMesh;
    mesh.Clear(false);
    if (Rain != null)
      Rain.Upload(mesh);
    else if (_notes != null)
    {
      mesh.SetVertices(_notes.Positions);
      mesh.SetColors(_notes.Colors);
      mesh.SetTriangles(_notes.Triangles, 0);
    }
    canvasRenderer.SetMesh(mesh);
    DrawnVersion++;
  }

  protected override void OnPopulateMesh(VertexHelper mesh) => mesh.Clear();

  protected override void OnDestroy()
  {
    base.OnDestroy();
    Rain?.Dispose();
    Rain = null;
  }
}
