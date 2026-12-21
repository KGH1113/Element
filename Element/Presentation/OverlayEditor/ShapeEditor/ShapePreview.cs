using Element.Configuration.Overlay;
using Element.Domain.Layout;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Images;
using Element.Presentation.Overlay.Shape;
using Element.Presentation.Overlay.Text;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.Ui.Theme;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Element.Presentation.OverlayEditor.ShapeEditor;

/// <summary>
/// The shape at its in-game size in the middle of the editor, made smaller
/// only to fit between the bar and the dock, with its formulas worked out on
/// the samples. Its box, in frame units, is where the numbers and handles go.
/// </summary>
internal sealed class ShapePreview
{
  private readonly OverlayValues _values;
  private readonly OverlayImages _images;
  private readonly OverlayShapeResolver _resolver = new();
  private readonly OverlayShapeSettings _resolved = new();
  private RectTransform _shapeRect;
  private ShapeGraphic _graphic;

  public ShapePreview(OverlayValues values, OverlayImages images)
  {
    _values = values;
    _images = images;
  }

  /// <summary>The image the fill shows now, with the examples; null while it shows a color.</summary>
  public OverlayImage Image { get; private set; }

  /// <summary>The picture's name the fill shows now: empty for an image yet to be picked, null for a color.</summary>
  public string Picture { get; private set; }

  /// <summary>The shape as drawn: its formulas worked out.</summary>
  public OverlayShapeSettings Resolved => _resolved;

  /// <summary>The values the drawn shape uses.</summary>
  public OverlayValueMask Mask => _resolver.Mask;

  public OverlayResolvedGradient FillGradient => _resolver.FillGradient;

  public OverlayResolvedGradient StrokeGradient => _resolver.StrokeGradient;

  /// <summary>The fill's color as drawn, its condition worked out with the examples.</summary>
  public Color FillShown { get; private set; } = Color.white;

  /// <summary>The border's color as drawn.</summary>
  public Color StrokeShown { get; private set; } = Color.white;

  /// <summary>The box's top left in frame units.</summary>
  public Vector2 TopLeft { get; private set; }

  /// <summary>How much larger than in the game it is drawn.</summary>
  public float Shown { get; private set; } = 1;

  /// <summary>Frame units per unit of the shape.</summary>
  public float UnitsToFrame { get; private set; } = 1;

  public void Build(EditorFramePanel screen)
  {
    _shapeRect = screen.Ui.Rect("Shape", screen.Stage, 0, 0, 10, 10);
    _graphic = _shapeRect.gameObject.AddComponent<ShapeGraphic>();
    _graphic.raycastTarget = false;
  }

  /// <summary>
  /// Draws <paramref name="shape"/> centered between <paramref name="left"/>
  /// and <paramref name="right"/>, from <paramref name="top"/> down to the dock.
  /// </summary>
  public void Draw(
    OverlayShapeSettings shape,
    float elementScale,
    EditorFramePanel screen,
    InputDockPanel dock,
    float top,
    float left,
    float right,
    PreviewZoom zoom,
    bool editingColor,
    bool reduceMotion
  )
  {
    _resolver.Compile(shape);
    _resolver.Resolve(shape, _values.WithSamples, elementScale, _resolved);
    float bottom = dock.Top - 28;
    float availableWidth = Mathf.Max(60, right - left - 260);
    float availableHeight = Mathf.Max(40, bottom - top - FormulaFieldView.Height - ShapeMeasures.Gap - 20);
    float units = elementScale * ScreenScale / screen.Scale;
    float fit = Mathf.Min(
      zoom.For(editingColor, _resolved.Width * units, _resolved.Height * units, reduceMotion),
      availableWidth / Mathf.Max(1, _resolved.Width * units),
      availableHeight / Mathf.Max(1, _resolved.Height * units)
    );
    UnitsToFrame = units * fit;
    Shown = fit;
    float boxWidth = _resolved.Width * UnitsToFrame,
      boxHeight = _resolved.Height * UnitsToFrame;
    TopLeft = new Vector2((left + right - boxWidth) * .5f, top + (availableHeight - boxHeight) * .5f);
    float pixels = UnitsToFrame * screen.Scale;
    _shapeRect.anchorMin = _shapeRect.anchorMax = _shapeRect.pivot = new Vector2(0, 1);
    _shapeRect.anchoredPosition = new Vector2(TopLeft.x * screen.Scale, -TopLeft.y * screen.Scale);
    _shapeRect.sizeDelta = new Vector2(_resolved.Width, _resolved.Height);
    _shapeRect.localScale = new Vector3(pixels, pixels, 1);
    IOverlayNumberSource samples = _values.WithSamples;
    _resolver.ResolvePaints(_resolved, samples, UiTheme.Accent);
    string picture = _resolver.FillImage(_resolved, samples);
    Picture = picture;
    Image = picture != null ? _images?.Get(picture) : null;
    FillShown =
      picture == null ? _resolver.FillColor(_resolved, samples, UiTheme.Accent)
      : Image != null ? _resolver.ImageTint(_resolved, samples, UiTheme.Accent)
      : Color.clear;
    StrokeShown = _resolver.StrokeColor(_resolved, samples, UiTheme.Accent);
    _graphic.SetShape(
      _resolved,
      FillShown,
      StrokeShown,
      _resolver.FillGradient,
      _resolver.StrokeGradient,
      Image,
      _resolved.Fill?.ImageFit ?? OverlayImageFit.Fit,
      _resolver.FlipX(_resolved, samples),
      _resolver.FlipY(_resolved, samples)
    );
    _graphic.SetPixelsPerUnit(pixels);
    ShadowShown = _resolver.Shadow(shape, samples, UiTheme.Accent, elementScale);
    _graphic.SetShadow(ShadowShown);
  }

  /// <summary>The shadow as the preview draws it, in the box's units; its color for the shadow's row.</summary>
  public OverlayShadowLook ShadowShown { get; private set; }

  /// <summary>A point of the shape's box in frame units.</summary>
  public Vector2 Frame(NVector2 point) => TopLeft + new Vector2(point.X, point.Y) * UnitsToFrame;

  // Screen pixels per reference unit of the overlay canvas.
  private static float ScreenScale => OverlayLayoutPosition.ScreenScale(Screen.width, Screen.height);
}
