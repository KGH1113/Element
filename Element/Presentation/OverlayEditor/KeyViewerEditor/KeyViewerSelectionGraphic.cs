using System.Collections.Generic;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>
/// The picked boxes, drawn last and in the area's own units: ONE thin solid
/// frame around the pick (one box or the whole group) and the eight square
/// handles. Nothing is filled or tinted, so a box's label and picture are seen
/// as they are. When several are picked, each picked box also gets four short
/// right-angle marks just outside its corners, never joined into an outline,
/// so a pick with gaps in it is told from the boxes between. Its color is the
/// accent. It never takes a click; the panel's pointer hit-tests
/// <see cref="KeyViewerHandles"/>. Rebuilt only when told the pick moved.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class KeyViewerSelectionGraphic : MaskableGraphic
{
  private readonly List<KeyViewerBox> _members = new();
  private KeyViewerBox _single;
  private Rect _frame;
  private bool _shown;

  /// <summary>Whether a frame is drawn now.</summary>
  public bool Visible => _shown;

  /// <summary>How many boxes carry corner marks: the picked ones when several are picked, else none.</summary>
  public int Marked => _members.Count;

  /// <summary>Shows the frame around <paramref name="frame"/>, and corner marks on each of <paramref name="members"/> when there are several.</summary>
  public void Show(IReadOnlyList<KeyViewerBox> members, Rect frame)
  {
    _members.Clear();
    _single = members.Count == 1 ? members[0] : default;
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
    // Marks go under the frame and handles. Every dark edge first, then every mark, so an edge never covers a neighbor's mark.
    Color halo = new(0, 0, 0, .65f * accent.a);
    Color mark = Color.Lerp(accent, Color.white, .25f);
    for (int pass = 0; pass < 2; pass++)
      foreach (KeyViewerBox member in _members)
        for (int corner = 0; corner < 4; corner++)
        {
          KeyViewerHandles.Mark(member.Rect, corner, out Rect across, out Rect down);
          if (pass == 0)
          {
            Quad(mesh, view, Grow(across, KeyViewerHandles.MarkHalo), halo, member);
            Quad(mesh, view, Grow(down, KeyViewerHandles.MarkHalo), halo, member);
          }
          else
          {
            Quad(mesh, view, across, mark, member);
            Quad(mesh, view, down, mark, member);
          }
        }

    float line = KeyViewerHandles.Stroke,
      half = line * .5f;
    Rect f = _frame;
    if (_members.Count > 1)
      accent.a *= .68f;
    // The line is centered on the frame, so its inside edge meets the box.
    Quad(mesh, view, Rect.MinMaxRect(f.xMin - half, f.yMin - half, f.xMax + half, f.yMin + half), accent, _single);
    Quad(mesh, view, Rect.MinMaxRect(f.xMin - half, f.yMax - half, f.xMax + half, f.yMax + half), accent, _single);
    Quad(mesh, view, Rect.MinMaxRect(f.xMin - half, f.yMin + half, f.xMin + half, f.yMax - half), accent, _single);
    Quad(mesh, view, Rect.MinMaxRect(f.xMax - half, f.yMin + half, f.xMax + half, f.yMax - half), accent, _single);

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
      Quad(mesh, view, new Rect(c.x - s - ring, c.y - s - ring, size + ring * 2, size + ring * 2), edge, _single);
      Quad(mesh, view, new Rect(c.x - s, c.y - s, size, size), Color.white, _single);
    }
  }

  private static Rect Grow(Rect rect, float by) =>
    Rect.MinMaxRect(rect.xMin - by, rect.yMin - by, rect.xMax + by, rect.yMax + by);

  // A rect given from the area's top left (y down), written in this graphic's own space.
  private static void Quad(VertexHelper mesh, Rect view, Rect box, Color color, KeyViewerBox pose)
  {
    if (box.width <= 0 || box.height <= 0)
      return;
    int start = mesh.currentVertCount;
    Corner(box.xMin, box.yMax);
    Corner(box.xMin, box.yMin);
    Corner(box.xMax, box.yMin);
    Corner(box.xMax, box.yMax);

    void Corner(float x, float y)
    {
      Vector2 point = pose.Rotate(new Vector2(x, y));
      mesh.AddVert(new Vector3(view.xMin + point.x, view.yMax - point.y), color, Vector2.zero);
    }
    mesh.AddTriangle(start, start + 1, start + 2);
    mesh.AddTriangle(start, start + 2, start + 3);
  }
}
