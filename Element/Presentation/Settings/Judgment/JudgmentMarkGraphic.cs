using Element.Domain.Judgement;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.Settings.Judgment;

/// <summary>
/// A mark as the game draws it on the track: a red X or a black skull on a white
/// disc. Faded, it sinks into the card it stands on.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class JudgmentMarkGraphic : UiVectorGraphic
{
  // Measured on the game's sprites, from the middle of the disc.
  private const float Radius = 53.5f;
  private const float Faint = .32f;
  private static readonly Color Red = new(.988f, .302f, .302f);

  private JudgementMark _mark;
  private bool _faded;

  protected override float DesignSize => Radius * 2;

  public void Show(JudgementMark mark, bool faded)
  {
    _mark = mark;
    _faded = faded;
    SetVerticesDirty();
  }

  protected override void OnPopulateMesh(VertexHelper mesh)
  {
    mesh.Clear();
    Use(Color.white);
    Round(mesh, 0, 0, Radius);
    if (_mark == JudgementMark.TooEarly)
      DrawX(mesh);
    else
      DrawSkull(mesh);
  }

  private void DrawX(VertexHelper mesh)
  {
    Use(Red);
    Bar(mesh, -24.8f, -24.8f, 24.8f, 24.8f, 12.3f);
    Bar(mesh, 24.8f, -24.8f, -24.8f, 24.8f, 12.3f);
  }

  private void DrawSkull(VertexHelper mesh)
  {
    Use(Color.black);
    // The head, wider at the eyes, then three teeth, the outer ones leaning out.
    Bar(mesh, -5, -5.5f, 5, -5.5f, 57);
    Bar(mesh, -13.5f, -4, 13.5f, -4, 48);
    Bar(mesh, 0, 24.5f, 0, 31.5f, 15);
    Bar(mesh, -12, 22.5f, -16, 29, 10);
    Bar(mesh, 12, 22.5f, 16, 29, 10);
    Use(Color.white);
    Round(mesh, -15.5f, 3.5f, 9.5f);
    Round(mesh, 15.5f, 3.5f, 9.5f);
    Bar(mesh, 0, 13.5f, 0, 15.5f, 5);
  }

  // Mixed rather than see-through: the disc must not show through what is drawn on it.
  private void Use(Color color) => Ink = _faded ? Color.Lerp(UiPalette.Surface, color, Faint) : color;

  private void Round(VertexHelper mesh, float x, float y, float radius) => Dot(mesh, Radius + x, Radius + y, radius);

  private void Bar(VertexHelper mesh, float x, float y, float x2, float y2, float width) =>
    Line(mesh, Radius + x, Radius + y, Radius + x2, Radius + y2, width);
}
