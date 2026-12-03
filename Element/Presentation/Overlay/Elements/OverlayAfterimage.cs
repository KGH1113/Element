using System.Collections.Generic;
using UnityEngine;

namespace Element.Presentation.Overlay.Elements;

/// <summary>
/// 잔상: what an element drew, frame by frame, left where it was drawn for
/// so many seconds. Each frame the element's finished mesh is copied (only
/// when it moved or changed, and only while something of it can be seen),
/// and every copy younger than the 잔상's length is drawn again as one mesh.
/// Copies stay in world space, so they stay put when the element moves on;
/// how far apart they lie is the element's move per frame, as the player
/// works it out with the frame time. Nothing is drawn or copied while the
/// 잔상 is 0 and no copy is left.
/// </summary>
internal sealed class OverlayAfterimage : MonoBehaviour
{
  // A frame's copy: where its vertices and triangles start in the lists, and when it was made.
  private struct Copy
  {
    public double Time;
    public int Vertex;
    public int VertexCount;
    public int Index;
    public int IndexCount;
  }

  // Enough for long trails of large shapes; past it the oldest copies go first.
  private const int MostVertices = 60000;

  private readonly List<Copy> _copies = new();
  private readonly List<Vector3> _world = new();
  private readonly List<Color32> _colors = new();
  private readonly List<Vector4> _uv0 = new();
  private readonly List<Vector2> _uv1 = new();
  private readonly List<int> _indices = new();

  // Read from the source mesh, reused.
  private readonly List<Vector3> _readVertices = new();
  private readonly List<Color32> _readColors = new();
  private readonly List<Vector4> _readUv0 = new();
  private readonly List<Vector2> _readUv1 = new();
  private readonly List<int> _readIndices = new();

  // Written to the mesh drawn, reused.
  private readonly List<Vector3> _local = new();
  private readonly List<Color32> _drawnColors = new();
  private readonly List<Vector4> _drawnUv0 = new();
  private readonly List<Vector2> _drawnUv1 = new();
  private readonly List<int> _drawnIndices = new();

  private CanvasRenderer _renderer;
  private Mesh _mesh;
  private Matrix4x4 _lastMatrix;
  private long _lastLook = -1;
  private bool _drawnEmpty = true;

  /// <summary>Copies what <paramref name="mesh"/> draws in <paramref name="owner"/>'s space, at <paramref name="now"/>.</summary>
  public void Take(Mesh mesh, Transform owner, double now)
  {
    if (mesh == null || owner == null)
      return;
    Matrix4x4 toWorld = owner.localToWorldMatrix;
    mesh.GetVertices(_readVertices);
    if (_readVertices.Count == 0)
      return;
    mesh.GetColors(_readColors);
    // Unchanged and in the same place: one more copy would only darken the last.
    long look = Look(_readVertices, _readColors);
    if (look == _lastLook && toWorld == _lastMatrix && _copies.Count > 0)
      return;
    mesh.GetUVs(0, _readUv0);
    mesh.GetUVs(1, _readUv1);
    mesh.GetTriangles(_readIndices, 0);
    if (_readIndices.Count == 0 || !Seen(_readColors))
      return;
    _lastLook = look;
    _lastMatrix = toWorld;
    while (_world.Count + _readVertices.Count > MostVertices && _copies.Count > 0)
      DropOldest();
    Copy copy = new()
    {
      Time = now,
      Vertex = _world.Count,
      VertexCount = _readVertices.Count,
      Index = _indices.Count,
      IndexCount = _readIndices.Count,
    };
    for (int i = 0; i < _readVertices.Count; i++)
    {
      _world.Add(toWorld.MultiplyPoint3x4(_readVertices[i]));
      _colors.Add(i < _readColors.Count ? _readColors[i] : new Color32(255, 255, 255, 255));
      _uv0.Add(i < _readUv0.Count ? _readUv0[i] : Vector4.zero);
      _uv1.Add(i < _readUv1.Count ? _readUv1[i] : Vector2.zero);
    }
    for (int i = 0; i < _readIndices.Count; i++)
      _indices.Add(_readIndices[i]);
    _copies.Add(copy);
  }

  /// <summary>Whether any copy is still to be drawn.</summary>
  public bool Alive => _copies.Count > 0;

  /// <summary>
  /// Forgets copies older than <paramref name="seconds"/> at <paramref name="now"/>,
  /// then draws the rest, the newest one made this frame left out (the
  /// element itself is there), with <paramref name="material"/> and <paramref name="texture"/>.
  /// </summary>
  public void Draw(double now, double seconds, Material material, Texture texture)
  {
    while (_copies.Count > 0 && (seconds <= 0 || now - _copies[0].Time > seconds))
      DropOldest();
    _renderer ??= GetComponent<CanvasRenderer>();
    if (_copies.Count <= 1)
    {
      Clear();
      return;
    }
    Matrix4x4 toLocal = transform.worldToLocalMatrix;
    _local.Clear();
    _drawnColors.Clear();
    _drawnUv0.Clear();
    _drawnUv1.Clear();
    _drawnIndices.Clear();
    // Oldest first, so younger copies lie over older ones; the newest is the element itself.
    for (int c = 0; c < _copies.Count - 1; c++)
    {
      Copy copy = _copies[c];
      int start = _local.Count;
      for (int v = 0; v < copy.VertexCount; v++)
      {
        int at = copy.Vertex + v;
        _local.Add(toLocal.MultiplyPoint3x4(_world[at]));
        _drawnColors.Add(_colors[at]);
        _drawnUv0.Add(_uv0[at]);
        _drawnUv1.Add(_uv1[at]);
      }
      for (int i = 0; i < copy.IndexCount; i++)
        _drawnIndices.Add(start + _indices[copy.Index + i]);
    }
    if (_mesh == null)
    {
      _mesh = new Mesh { name = "Element Afterimage" };
      _mesh.MarkDynamic();
      _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
    }
    _mesh.Clear();
    _mesh.SetVertices(_local);
    _mesh.SetColors(_drawnColors);
    _mesh.SetUVs(0, _drawnUv0);
    _mesh.SetUVs(1, _drawnUv1);
    _mesh.SetTriangles(_drawnIndices, 0);
    _renderer.SetMesh(_mesh);
    _renderer.materialCount = 1;
    _renderer.SetMaterial(material, 0);
    if (texture != null)
      _renderer.SetTexture(texture);
    _drawnEmpty = false;
  }

  /// <summary>Forgets every copy and draws nothing.</summary>
  public void Clear()
  {
    _copies.Clear();
    _world.Clear();
    _colors.Clear();
    _uv0.Clear();
    _uv1.Clear();
    _indices.Clear();
    _lastLook = -1;
    if (_drawnEmpty)
      return;
    _renderer ??= GetComponent<CanvasRenderer>();
    _renderer.Clear();
    _drawnEmpty = true;
  }

  private void DropOldest()
  {
    Copy oldest = _copies[0];
    _copies.RemoveAt(0);
    _world.RemoveRange(0, oldest.VertexCount);
    _colors.RemoveRange(0, oldest.VertexCount);
    _uv0.RemoveRange(0, oldest.VertexCount);
    _uv1.RemoveRange(0, oldest.VertexCount);
    _indices.RemoveRange(0, oldest.IndexCount);
    for (int i = 0; i < _copies.Count; i++)
    {
      Copy copy = _copies[i];
      copy.Vertex -= oldest.VertexCount;
      copy.Index -= oldest.IndexCount;
      _copies[i] = copy;
    }
  }

  // A cheap summary of where the vertices are and how they are colored.
  private static long Look(List<Vector3> vertices, List<Color32> colors)
  {
    unchecked
    {
      long look = vertices.Count;
      for (int i = 0; i < vertices.Count; i++)
      {
        Vector3 v = vertices[i];
        look = look * 31 + v.x.GetHashCode();
        look = look * 31 + v.y.GetHashCode();
      }
      for (int i = 0; i < colors.Count; i++)
      {
        Color32 c = colors[i];
        look = look * 31 + ((c.r << 24) | (c.g << 16) | (c.b << 8) | c.a);
      }
      return look;
    }
  }

  // Something of it can be seen: a vertex that isn't fully clear.
  private static bool Seen(List<Color32> colors)
  {
    if (colors.Count == 0)
      return true;
    for (int i = 0; i < colors.Count; i++)
      if (colors[i].a > 0)
        return true;
    return false;
  }

  private void OnDestroy()
  {
    if (_mesh != null)
      Destroy(_mesh);
  }
}
