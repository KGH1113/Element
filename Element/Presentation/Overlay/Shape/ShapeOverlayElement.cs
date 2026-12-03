using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Domain.Overlay.Defaults;
using Element.Domain.Overlay.Images;
using Element.Domain.Overlay.Shape;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Images;
using Element.Presentation.Overlay.Migration;
using Element.Presentation.Overlay.Text;
using Element.Presentation.Overlay.Values;
using Element.Presentation.Ui.Theme;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;
using NVector2 = System.Numerics.Vector2;

namespace Element.Presentation.Overlay.Shape;

/// <summary>
/// A square, triangle or circle whose box is the element's rectangle. Numbers
/// tied to live values are worked out into a copy of the settings, which is
/// what is drawn; it is redone only when one of those values changes. Its
/// fill can be an image: the shape is then called an image, and the key
/// viewers behind it leave out only where the image draws.
/// </summary>
internal sealed class ShapeOverlayElement : OverlayElementTarget
{
  // An image pixel this opaque or less leaves the key viewer behind it.
  private const float CoverAlpha = 8 / 255f;

  private readonly ShapeGraphic _graphic;
  private readonly OverlayValues _values;
  private readonly OverlayImages _images;
  private readonly ViewerCoverRuns _outlineRuns = new();
  private readonly OverlayShapeSettings _resolved = new();
  private readonly OverlayShapeResolver _formulas = new();

  // The outline in screen pixels for the key viewers behind it; outer, then inner for a border.
  private readonly List<NVector2> _coverPoints = new(128);
  private readonly List<int> _coverContours = new(2);
  private int _themeVersion = -1;
  private float _resolvedScale = -1;
  private bool _preview;
  private bool _usesImages;
  private int _imagesVersion = -1;

  public ShapeOverlayElement(Transform parent, OverlayValues values, OverlayImages images)
    : base(parent, "Shape element")
  {
    _values = values;
    _images = images;
    _graphic = Rect.gameObject.AddComponent<ShapeGraphic>();
    _graphic.raycastTarget = false;
  }

  public override string Label =>
    Id switch
    {
      OverlayElementDefaults.ProgressBarId => L("진행도 바", "Progress bar"),
      OverlayElementDefaults.ProgressTrackId => L("진행도 바 배경", "Progress bar track"),
      OverlayElementDefaults.ProgressFillId => L("진행도 바 채우기", "Progress bar fill"),
      _ when IsImage => ImageName(Shape.Fill),
      _ => Shape?.Kind switch
      {
        OverlayShapeKind.Triangle => L("삼각형", "Triangle"),
        OverlayShapeKind.Circle => L("원", "Circle"),
        _ => L("사각형", "Square"),
      },
    };

  public OverlayShapeSettings Shape => Settings?.Shape;

  /// <summary>Filled with an image: its own, or ones its conditions give; as last applied.</summary>
  public bool IsImage => _usesImages;

  /// <summary>Whether <paramref name="fill"/> is an image, or has conditions that give images.</summary>
  public static bool HoldsImages(OverlayColorSettings fill) => OverlayImageUse.Holds(fill);

  // An image element is called by its picture's file name.
  private static string ImageName(OverlayColorSettings fill) => fill.IsImage ? fill.Image : L("이미지", "Image");

  /// <summary>The images shapes are filled with.</summary>
  internal OverlayImages Images => _images;

  /// <summary>The shape as drawn right now, with live values worked in.</summary>
  public OverlayShapeSettings Resolved => _resolved;

  internal OverlayValues Values => _values;

  /// <summary>The values this shape's numbers use.</summary>
  public OverlayValueMask ValueMask => _formulas.Mask;

  /// <summary>
  /// Pixels per reference unit of the shape's box, in whatever the canvas is
  /// drawn into: the game window, or OrbitRender's video while it renders.
  /// </summary>
  public float PixelsPerUnit
  {
    get
    {
      Rect bounds = CanvasRectBounds;
      return _resolved.Width > 0 ? bounds.width * CanvasScale / _resolved.Width : 1;
    }
  }

  protected override bool TryGetLocalContent(out Rect local)
  {
    local = Rect.rect;
    return true;
  }

  protected override void ApplyContent()
  {
    Settings.Shape ??= OverlayShapeGeometry.Create();
    OverlayShapeGeometry.Normalize(Settings.Shape);
    _formulas.Compile(Settings.Shape);
    _usesImages = HoldsImages(Settings.Shape.Fill);
    Redraw();
  }

  // Built-in shapes start where they belong; others in the middle.
  protected override void ResetPose()
  {
    Vector2 center = new(.5f, .5f);
    bool placed = ShapeDefaultPlacement.TryGet(
      Settings?.DefaultPlacement,
      out Vector2 anchor,
      out Vector2 pivot,
      out Vector2 position
    );
    SetPose(
      Rect,
      placed ? anchor : center,
      placed ? pivot : center,
      placed ? position : Vector2.zero,
      new Vector2(_resolved.Width, _resolved.Height)
    );
    if (Rect.localScale != Vector3.one)
      Rect.localScale = Vector3.one;
  }

  /// <inheritdoc/>
  protected override IOverlayNumberSource FieldValues => _preview ? _values?.WithSamples : _values;

  public override void SetPreview(bool preview)
  {
    if (_preview == preview)
      return;
    _preview = preview;
    base.SetPreview(preview);
    if (Shape != null && !_formulas.Mask.IsEmpty)
      Redraw();
  }

  public void Redraw()
  {
    if (Shape == null)
      return;
    _themeVersion = UiTheme.Version;
    _resolvedScale = EffectiveScale;
    IOverlayNumberSource source = _preview ? _values?.WithSamples : _values;
    _formulas.Resolve(Shape, source, _resolvedScale, _resolved);
    Vector2 size = new(_resolved.Width, _resolved.Height);
    bool resized = Rect.sizeDelta != size;
    if (resized)
      Rect.sizeDelta = size;
    _formulas.ResolvePaints(_resolved, source, UiTheme.Accent);
    _imagesVersion = _images?.Version ?? 0;
    // An image fill without a picture yet shows nothing.
    string picture = _formulas.FillImage(_resolved, source);
    OverlayImage image = picture != null ? _images?.Get(picture) : null;
    _graphic.SetShape(
      _resolved,
      picture == null ? _formulas.FillColor(_resolved, source, UiTheme.Accent)
        : image != null ? _formulas.ImageTint(_resolved, source, UiTheme.Accent)
        : Color.clear,
      _formulas.StrokeColor(_resolved, source, UiTheme.Accent),
      _formulas.FillGradient,
      _formulas.StrokeGradient,
      image,
      _resolved.Fill?.ImageFit ?? OverlayImageFit.Fit,
      _formulas.FlipX(_resolved, source),
      _formulas.FlipY(_resolved, source)
    );
    _graphic.SetPixelsPerUnit(PixelsPerUnit);
    // A size that follows a value grows away from the point that stays put.
    if (resized)
      ContentSizeChanged();
  }

  /// <summary>Redraws when its values, the highlight color or (for formulas) its scale changed; a mask test otherwise.</summary>
  public override void Refresh(OverlayValueMask changes, bool settle = false)
  {
    FollowGrowth(changes, _preview ? _values?.WithSamples : _values);
    FollowFields(changes);
    if (
      _themeVersion != UiTheme.Version
      || changes.Overlaps(_formulas.Mask)
      || (_usesImages && _images != null && _images.Version != _imagesVersion)
      || (!_formulas.Mask.IsEmpty && !Mathf.Approximately(_resolvedScale, EffectiveScale))
    )
      Redraw();
  }

  protected override Mesh DrawnMesh => _graphic != null && _graphic.Drawn ? _graphic.DrawnMesh : null;

  protected override Material DrawnMaterial => _graphic != null ? _graphic.materialForRendering : null;

  protected override Texture DrawnTexture => _graphic != null ? _graphic.mainTexture : null;

  /// <summary>Keeps edges one screen pixel soft after the screen or the layout changed.</summary>
  public void RefreshPixels() => _graphic.SetPixelsPerUnit(PixelsPerUnit);

  // Both only count up, so their sum changes whenever either does.
  public override int CoverVersion => base.CoverVersion + _graphic.DrawnVersion;

  public override bool TryGetCoverBounds(out LayoutBounds screenTopLeft)
  {
    screenTopLeft = default;
    if (!_graphic.Drawn || !base.TryGetCoverBounds(out screenTopLeft))
      return false;
    // Turned, what it draws reaches past its box.
    if (Turned && TryGetDrawnBounds(out Rect drawn))
      screenTopLeft = new LayoutBounds(drawn.x, drawn.y, drawn.width, drawn.height);
    return true;
  }

  /// <summary>Turned, it is picked and caught by a marquee by all it draws, not only its box.</summary>
  public override Rect SelectionBounds
  {
    get
    {
      Rect box = base.SelectionBounds;
      if (!Turned || box.width <= 0 || !TryGetDrawnBounds(out Rect drawn))
        return box;
      return UnityEngine.Rect.MinMaxRect(
        Mathf.Min(box.xMin, drawn.xMin),
        Mathf.Min(box.yMin, drawn.yMin),
        Mathf.Max(box.xMax, drawn.xMax),
        Mathf.Max(box.yMax, drawn.yMax)
      );
    }
  }

  private bool Turned => Mathf.Abs(Mathf.DeltaAngle(0, _resolved.Rotation)) > .01f;

  // What the graphic drew, in screen pixels from the top left.
  private bool TryGetDrawnBounds(out Rect bounds)
  {
    bounds = default;
    IReadOnlyList<Vector2> outline = _graphic.DrawnOutline;
    if (Rect == null || outline.Count == 0)
      return false;
    Matrix4x4 toWorld = Rect.localToWorldMatrix;
    float height = Screen.height;
    float left = float.PositiveInfinity,
      top = float.PositiveInfinity,
      right = float.NegativeInfinity,
      bottom = float.NegativeInfinity;
    for (int i = 0; i < outline.Count; i++)
    {
      NVector2 point = ToScreen(toWorld, outline[i], height);
      left = Mathf.Min(left, point.X);
      right = Mathf.Max(right, point.X);
      top = Mathf.Min(top, point.Y);
      bottom = Mathf.Max(bottom, point.Y);
    }
    bounds = UnityEngine.Rect.MinMaxRect(left, top, right, bottom);
    return true;
  }

  /// <summary>
  /// The outline the graphic drew, with the border's width: all of it with a
  /// fill, the band inside the outline for a border alone.
  /// </summary>
  public override void Rasterize(ViewerCoverRuns runs)
  {
    if (!OnScreen || !_graphic.Drawn)
      return;
    IReadOnlyList<Vector2> outline = _graphic.DrawnOutline;
    IReadOnlyList<Vector2> normals = _graphic.DrawnNormals;
    Matrix4x4 toWorld = Rect.localToWorldMatrix;
    float height = Screen.height;
    _coverPoints.Clear();
    _coverContours.Clear();
    _coverContours.Add(0);
    for (int i = 0; i < outline.Count; i++)
      _coverPoints.Add(ToScreen(toWorld, outline[i], height));
    float border = _graphic.DrawnBorder;
    if (_graphic.DrawnImage != null)
    {
      RasterizeImage(runs, toWorld.inverse, height);
      if (border <= 0)
        return;
    }
    // A border as wide as half the shape leaves no hole.
    bool hollow = !_graphic.DrawnFill || _graphic.DrawnImage != null;
    if (hollow && border < Mathf.Min(_resolved.Width, _resolved.Height) * .5f - .01f)
    {
      _coverContours.Add(_coverPoints.Count);
      for (int i = 0; i < outline.Count && i < normals.Count; i++)
        _coverPoints.Add(ToScreen(toWorld, outline[i] - normals[i] * border, height));
    }
    runs.FillEvenOdd(_coverPoints, _coverContours);
  }

  /// <summary>
  /// The pixels inside the outline where the image draws: those its mask
  /// holds, through the fit and the turn. The outline's runs are found
  /// first; each of their pixels then reads the mask once.
  /// </summary>
  private void RasterizeImage(ViewerCoverRuns runs, Matrix4x4 toLocal, float height)
  {
    OverlayImage image = _graphic.DrawnImage;
    Domain.Overlay.Images.OverlayImageMask mask = image.Mask;
    if (mask == null)
      return;
    float alpha = _graphic.DrawnImageAlpha;
    if (alpha <= CoverAlpha)
      return;
    // The cell's alpha must pass this for the drawn pixel to pass CoverAlpha.
    int least = Mathf.Clamp(Mathf.FloorToInt(CoverAlpha / alpha * 255), 0, 254);
    _outlineRuns.Reset(runs.Left, runs.Top, runs.Right, runs.Bottom);
    _outlineRuns.FillEvenOdd(_coverPoints, _coverContours);
    // A pixel's place in the image is affine in the pixel: found at one, then stepped.
    Vector2 origin = UvAt(toLocal, 0, 0, height),
      across = UvAt(toLocal, 1, 0, height) - origin,
      down = UvAt(toLocal, 0, 1, height) - origin;
    for (int r = 0; r < _outlineRuns.Count; r++)
    {
      _outlineRuns.Run(r, out int row, out int start, out int end);
      Vector2 uv = origin + across * start + down * row;
      int open = -1;
      for (int x = start; x < end; x++, uv += across)
      {
        bool drawn = mask.At(uv.x, uv.y) > least;
        if (drawn && open < 0)
          open = x;
        else if (!drawn && open >= 0)
        {
          runs.Add(row, open, x);
          open = -1;
        }
      }
      if (open >= 0)
        runs.Add(row, open, end);
    }
  }

  // Where the center of screen pixel (x, y), counted from the top left, falls in the image.
  private Vector2 UvAt(Matrix4x4 toLocal, float x, float y, float height)
  {
    Vector3 local = toLocal.MultiplyPoint3x4(new Vector3(x + .5f, height - (y + .5f), 0));
    return _graphic.ImageUv(local);
  }
}
