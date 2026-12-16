using System.Collections.Generic;
using Element.Domain.Layout;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>
/// The picked boxes, drawn last and in the area's own units: ONE thin solid
/// frame around the pick (one box or the whole group), a faint fill inside each
/// member when several are picked, and the eight square handles. Its color is
/// the accent. It never takes a click; the panel's pointer hit-tests
/// <see cref="KeyViewerHandles"/>. Rebuilt only when told the pick moved.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class KeyViewerSelectionGraphic : MaskableGraphic
{
  private readonly List<Rect> _members = new();
  private Rect _frame;
  private bool _shown;

  /// <summary>Whether a frame is drawn now.</summary>
  public bool Visible => _shown;

  /// <summary>Shows the frame around <paramref name="frame"/>, filling each of <paramref name="members"/> when there are several.</summary>
  public void Show(IReadOnlyList<Rect> members, Rect frame)
  {
    _members.Clear();
    if (members.Count > 1)
      for (int i = 0; i < members.Count; i++)
        _members.Add(members[i]);
    _frame = frame;
    _shown = true;
    SetVerticesDirty();
  }

  public void Hide()
  {
    if (!_shown)
      return;
    _shown = false;
    _members.Clear();
    SetVerticesDirty();
  }

  protected override void OnPopulateMesh(VertexHelper mesh)
  {
    mesh.Clear();
    if (!_shown)
      return;
    Rect view = rectTransform.rect;
    Color accent = color;
    Color fill = new(accent.r, accent.g, accent.b, accent.a * .14f);
    foreach (Rect member in _members)
    {
      float inset = Mathf.Min(2, Mathf.Min(member.width, member.height) * .25f);
      Quad(
        mesh,
        view,
        Rect.MinMaxRect(member.xMin + inset, member.yMin + inset, member.xMax - inset, member.yMax - inset),
        fill
      );
    }

    float line = KeyViewerHandles.Stroke,
      half = line * .5f;
    Rect f = _frame;
    // The line is centered on the frame, so its inside edge meets the box.
    Quad(mesh, view, Rect.MinMaxRect(f.xMin - half, f.yMin - half, f.xMax + half, f.yMin + half), accent);
    Quad(mesh, view, Rect.MinMaxRect(f.xMin - half, f.yMax - half, f.xMax + half, f.yMax + half), accent);
    Quad(mesh, view, Rect.MinMaxRect(f.xMin - half, f.yMin + half, f.xMin + half, f.yMax - half), accent);
    Quad(mesh, view, Rect.MinMaxRect(f.xMax - half, f.yMin + half, f.xMax + half, f.yMax - half), accent);

    // White squares edged in a deep shade of the accent: readable on the dark canvas and on any key color.
    Color edge = Color.Lerp(accent, Color.black, .72f);
    edge.a = 1;
    float size = Mathf.Round(KeyViewerHandles.Size(f));
    float ring = 1.25f;
    for (int i = 0; i < KeyViewerHandles.Count; i++)
    {
      LayoutHandle handle = KeyViewerHandles.At(i);
      if (!KeyViewerHandles.Shown(f, handle))
        continue;
      Vector2 c = KeyViewerHandles.Center(f, handle);
      float s = size * .5f;
      Quad(mesh, view, new Rect(c.x - s - ring, c.y - s - ring, size + ring * 2, size + ring * 2), edge);
      Quad(mesh, view, new Rect(c.x - s, c.y - s, size, size), Color.white);
    }
  }

  // A rect given from the area's top left (y down), written in this graphic's own space.
  private static void Quad(VertexHelper mesh, Rect view, Rect box, Color color)
  {
    if (box.width <= 0 || box.height <= 0)
      return;
    float left = view.xMin + box.xMin,
      right = view.xMin + box.xMax,
      top = view.yMax - box.yMin,
      bottom = view.yMax - box.yMax;
    int start = mesh.currentVertCount;
    mesh.AddVert(new Vector3(left, bottom), color, Vector2.zero);
    mesh.AddVert(new Vector3(left, top), color, Vector2.zero);
    mesh.AddVert(new Vector3(right, top), color, Vector2.zero);
    mesh.AddVert(new Vector3(right, bottom), color, Vector2.zero);
    mesh.AddTriangle(start, start + 1, start + 2);
    mesh.AddTriangle(start, start + 2, start + 3);
  }
}
