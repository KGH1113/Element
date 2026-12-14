using System;
using System.Linq.Expressions;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Shape;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Shape;
using Element.Presentation.Overlay.Text;
using ElementKit;
using ElementKit.Hosting;
using ElementUI;
using ElementUI.Ugui;
using UnityEngine;

namespace Element.Presentation.Overlay.Mods;

/// <summary>
/// A shape a mod's element fills with a <see cref="Paint"/>
/// (<see cref="Painting.Fill"/>), drawn as Element's own shapes are: the
/// highlight color followed, gradients across the shape, edges one screen
/// pixel soft at any scale. It takes the room it is offered, as ElementUI's shapes do.
/// </summary>
internal sealed class ModPaintFillView : NativeView
{
  private readonly ElementUI.Shape _shape;
  private readonly Expression<Func<Paint>> _paint;
  private readonly OverlayShapeSettings _geometry = OverlayShapeGeometry.Create();
  private readonly OverlayGradientFormulas _formulas = new();
  private readonly OverlayResolvedGradient _gradient = new();
  private ShapeGraphic _graphic;
  private ModBodyScale _scale;
  private OverlayColorSettings _settings;
  private Paint _shown;
  private Color _highlight;
  private Vector2 _size;

  public ModPaintFillView(ElementUI.Shape shape, Expression<Func<Paint>> paint)
  {
    _shape = shape;
    _paint = paint;
  }

  public override string Kind => "PaintFill";

  protected override void Build(RectTransform rect)
  {
    GameObject child = new("Fill", typeof(RectTransform));
    RectTransform fill = child.GetComponent<RectTransform>();
    fill.SetParent(rect, false);
    fill.anchorMin = fill.anchorMax = fill.pivot = new Vector2(0, 1);
    _graphic = child.AddComponent<ShapeGraphic>();
    _graphic.raycastTarget = false;
    _graphic.FitsRect = true;
    _geometry.StrokeWidth = 0;
    _scale = EnvironmentValue(ModBodyScale.Key);
    if (_scale != null)
    {
      _graphic.SetPixelsPerUnit(_scale.PixelsPerUnit);
      _scale.Changed += Rescaled;
    }
    Follow(() => KitTheme.Current.Highlight, Highlighted);
    Watch(_paint, Painted);
  }

  protected override Size PreferredSize(Proposal proposal)
  {
    float width = Finite(proposal.Width),
      height = Finite(proposal.Height);
    if (_shape.Kind == ShapeKind.Circle)
      width = height = Math.Min(width, height);
    return new Size(width, height);
  }

  protected override void Resized(float width, float height)
  {
    _size = new Vector2(width, height);
    RectTransform fill = _graphic.rectTransform;
    float side = Mathf.Min(width, height);
    if (_shape.Kind == ShapeKind.Circle)
    {
      fill.anchoredPosition = new Vector2((width - side) / 2, -(height - side) / 2);
      fill.sizeDelta = new Vector2(side, side);
    }
    else
    {
      fill.anchoredPosition = Vector2.zero;
      fill.sizeDelta = _size;
    }
    _graphic.FitRounding = _shape.Kind switch
    {
      ShapeKind.RoundedRectangle => _shape.Radius,
      ShapeKind.Capsule or ShapeKind.Circle => side / 2,
      _ => 0,
    };
    _graphic.SetVerticesDirty();
    Draw();
  }

  protected override void Teardown()
  {
    if (_scale != null)
      _scale.Changed -= Rescaled;
  }

  private void Painted(Paint paint)
  {
    _shown = paint?.Clone();
    _settings = _shown == null ? null : ModPaints.ToSettings(_shown);
    if (_settings != null)
      _formulas.Compile(_settings);
    Draw();
  }

  private void Highlighted(Color highlight)
  {
    _highlight = highlight;
    if (_shown != null && _shown.Highlight)
      Draw();
  }

  private void Rescaled() => _graphic.SetPixelsPerUnit(_scale.PixelsPerUnit);

  private void Draw()
  {
    if (_graphic == null)
      return;
    if (_settings == null)
    {
      _graphic.SetShape(_geometry, Color.clear, Color.clear);
      return;
    }
    Color color = OverlayTextComposer.Resolve(_settings, _highlight);
    Vector2 size = _graphic.rectTransform.sizeDelta;
    bool gradient = _formulas.Resolve(
      _settings,
      _highlight,
      null,
      Mathf.Max(1, size.x),
      Mathf.Max(1, size.y),
      _gradient
    );
    _graphic.SetShape(_geometry, color, Color.clear, gradient ? _gradient : null, null);
  }

  private static float Finite(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 10 : Mathf.Max(0, value);
}
