using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Images;
using Element.Domain.Overlay.Shape;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Images;
using Element.Presentation.Overlay.Text;
using Element.Presentation.Ui.Theme;
using UnityEngine;
using UnityEngine.UI;
using NVector2 = System.Numerics.Vector2;

namespace Element.Presentation.Overlay.Shape;

// A filled, optionally stroked shape. Canvas UI has no MSAA, so every edge
// gets a one-pixel fade. The mesh is rebuilt only when the shape, its colors
// or its size on screen change. A gradient layer reads its colors from a
// small texture (OverlayGradientTexture); solid layers keep theirs in the
// vertices. An image fill reads the image's own texture, tinted by the fill
// color; its border, which needs another texture, is drawn by a second
// graphic on a child in front, and its flips mirror the picture, not the
// shape. The shape's rotation turns every vertex around the box's middle
// after its colors are found, so a fill turns with the shape.
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class ShapeGraphic : MaskableGraphic
{
  private readonly List<NVector2> _corners = new(4);
  private readonly List<float> _radii = new(4);
  private readonly List<NVector2> _outline = new(128);
  private readonly List<Vector2> _local = new(128);
  private readonly List<Vector2> _normals = new(128);
  private readonly List<int> _triangles = new(384);
  private OverlayShapeSettings _shape;
  private readonly OverlayGradientTexture _gradients = new();
  private Color _fill,
    _stroke;
  private OverlayResolvedGradient _fillGradient,
    _strokeGradient;
  private OverlayGradientLayer _fillLayer,
    _strokeLayer;
  private bool _textured;
  private float _pixelsPerUnit = 1;
  private bool _drawn;
  private OverlayImage _image;
  private OverlayImageFit _fit;
  private bool _flipX,
    _flipY;

  // The texture the renderer was last given: a picture read after its first
  // mesh needs it handed over, though the image itself is the same.
  private Texture _rendered;
  private ShapeGraphic _border;

  // The shadow under the fill and border: its color, its fall (rect units,
  // y up), how far it grows past the outline and how wide its soft edge is.
  private Color _shadowColor = Color.clear;
  private Vector2 _shadowOffset;
  private float _shadowSpread,
    _shadowBlur;

  // The rotation: a vertex's place in the rect is _center + _turn applied to its offset.
  private Vector2 _center;
  private Vector2 _turnX = Vector2.right,
    _turnY = Vector2.up;
  private readonly List<Vector2> _drawnOutline = new(128);
  private readonly List<Vector2> _drawnNormals = new(128);

  /// <summary>Counts up each time the mesh is built again.</summary>
  public int DrawnVersion { get; private set; }

  /// <summary>
  /// Whether the last mesh drew anything: then <see cref="DrawnOutline"/> holds
  /// its outline in the rect's local space (the outer edge of fill and border).
  /// </summary>
  public bool Drawn => _drawn && (DrawnFill || DrawnBorder > 0);

  public IReadOnlyList<Vector2> DrawnOutline => _drawnOutline;

  /// <summary>Outward offsets of <see cref="DrawnOutline"/>; a border is the band up to its width inside.</summary>
  public IReadOnlyList<Vector2> DrawnNormals => _drawnNormals;

  /// <summary>The image the last mesh filled the shape with; null for a color or a gradient.</summary>
  public OverlayImage DrawnImage { get; private set; }

  /// <summary>How opaque the last image fill was drawn (its tint's alpha); 0 without one.</summary>
  public float DrawnImageAlpha { get; private set; }

  /// <summary>
  /// Where a point of the rect's local space is in the drawn image (0 to 1
  /// across it, v up), through the shape's rotation and flips and the fit.
  /// </summary>
  public Vector2 ImageUv(Vector2 local)
  {
    Vector2 offset = local - _center;
    // The turn is a rotation: its inverse is its transpose.
    Vector2 straight = _center + new Vector2(Vector2.Dot(offset, _turnX), Vector2.Dot(offset, _turnY));
    return ImageUvStraight(straight);
  }

  /// <summary>The last mesh filled the outline with something not fully transparent.</summary>
  public bool DrawnFill { get; private set; }

  /// <summary>How wide a border the last mesh drew inside the outline, in the rect's units; 0 for none.</summary>
  public float DrawnBorder { get; private set; }

  /// <summary>
  /// Draws the shape as large as the rect, so it follows a resize at once,
  /// with every corner rounded by <see cref="FitRounding"/> at most half the
  /// shorter side. For boxes other mods draw; Element's own shapes size the rect.
  /// </summary>
  public bool FitsRect;

  public float FitRounding;

  public void SetShape(OverlayShapeSettings shape, Color fill, Color stroke) =>
    SetShape(shape, fill, stroke, null, null);

  /// <summary>Null gradients are solid layers in <paramref name="fill"/> and <paramref name="stroke"/>.</summary>
  public void SetShape(
    OverlayShapeSettings shape,
    Color fill,
    Color stroke,
    OverlayResolvedGradient fillGradient,
    OverlayResolvedGradient strokeGradient
  ) => SetShape(shape, fill, stroke, fillGradient, strokeGradient, null, OverlayImageFit.Fit, false, false);

  /// <summary>
  /// With <paramref name="image"/>, the shape is filled with it, tinted by
  /// <paramref name="fill"/>, sits in the box as <paramref name="fit"/> says
  /// and is mirrored by the flips; an image not ready yet fills nothing.
  /// </summary>
  public void SetShape(
    OverlayShapeSettings shape,
    Color fill,
    Color stroke,
    OverlayResolvedGradient fillGradient,
    OverlayResolvedGradient strokeGradient,
    OverlayImage image,
    OverlayImageFit fit,
    bool flipX,
    bool flipY
  )
  {
    _flipX = flipX;
    _flipY = flipY;
    _shape = shape;
    _fill = fill;
    _stroke = stroke;
    _fillGradient = image != null ? null : fillGradient;
    _strokeGradient = strokeGradient;
    _image = image;
    _fit = fit;
    UpdateTexture();
    UpdateBorder();
    if (mainTexture != _rendered)
      SetMaterialDirty();
    SetVerticesDirty();
  }

  protected override void UpdateMaterial()
  {
    base.UpdateMaterial();
    _rendered = mainTexture;
  }

  // An image fill takes the texture; its border then draws on a child of its own.
  private bool ImageFill => _image != null;

  private bool ImageReady => _image != null && _image.Ready;

  private void UpdateBorder()
  {
    bool needed = ImageFill && _shape != null && _shape.StrokeWidth > 0 && (_strokeGradient != null || _stroke.a > 0);
    if (!needed)
    {
      if (_border != null && _border.gameObject.activeSelf)
        _border.gameObject.SetActive(false);
      return;
    }
    if (_border == null)
    {
      // A copy of this graphic's object already has the child: it is used again.
      Transform found = transform.Find(BorderName);
      _border = found != null ? found.GetComponent<ShapeGraphic>() : null;
      if (_border == null)
      {
        GameObject child = new(BorderName, typeof(RectTransform));
        child.layer = gameObject.layer;
        child.transform.SetParent(transform, false);
        _border = child.AddComponent<ShapeGraphic>();
        _border.raycastTarget = false;
      }
      RectTransform rect = (RectTransform)_border.transform;
      rect.anchorMin = Vector2.zero;
      rect.anchorMax = Vector2.one;
      rect.offsetMin = rect.offsetMax = Vector2.zero;
      rect.pivot = rectTransform.pivot;
    }
    if (!_border.gameObject.activeSelf)
      _border.gameObject.SetActive(true);
    _border._pixelsPerUnit = _pixelsPerUnit;
    _border.SetShape(_shape, Color.clear, _stroke, null, _strokeGradient);
  }

  private const string BorderName = "Border";

  /// <summary>
  /// Draws what <paramref name="other"/> draws, as a copied graphic must:
  /// a copy of its object keeps none of the shape it was given.
  /// </summary>
  public void CopyFrom(ShapeGraphic other)
  {
    if (other == null)
      return;
    FitsRect = other.FitsRect;
    FitRounding = other.FitRounding;
    _pixelsPerUnit = other._pixelsPerUnit;
    _shadowColor = other._shadowColor;
    _shadowOffset = other._shadowOffset;
    _shadowSpread = other._shadowSpread;
    _shadowBlur = other._shadowBlur;
    SetShape(
      other._shape,
      other._fill,
      other._stroke,
      other._fillGradient,
      other._strokeGradient,
      other._image,
      other._fit,
      other._flipX,
      other._flipY
    );
  }

  // Edge fades are one screen pixel wide whatever the element's scale.
  public void SetPixelsPerUnit(float pixelsPerUnit)
  {
    if (pixelsPerUnit <= 0 || Mathf.Abs(pixelsPerUnit - _pixelsPerUnit) < .01f)
      return;
    _pixelsPerUnit = pixelsPerUnit;
    UpdateTexture();
    if (_border != null && _border.gameObject.activeSelf)
      _border.SetPixelsPerUnit(pixelsPerUnit);
    SetVerticesDirty();
  }

  /// <summary>
  /// A shadow under the shape as <paramref name="look"/> has it, in the box's
  /// units: fallen right and down, grown past the outline and softened over its
  /// blur. An image fill draws none: its picture takes the texture.
  /// </summary>
  public void SetShadow(in OverlayShadowLook look)
  {
    Color color = look.Shows ? look.Color : Color.clear;
    Vector2 offset = look.Shows ? new Vector2(look.X, -look.Y) : Vector2.zero;
    float spread = look.Shows ? look.Size : 0,
      blur = look.Shows ? look.Blur : 0;
    if (color == _shadowColor && offset == _shadowOffset && spread == _shadowSpread && blur == _shadowBlur)
      return;
    _shadowColor = color;
    _shadowOffset = offset;
    _shadowSpread = spread;
    _shadowBlur = blur;
    SetVerticesDirty();
  }

  public override Texture mainTexture =>
    ImageFill ? (ImageReady ? _image.Texture : s_WhiteTexture)
    : _textured && _gradients.Texture != null ? _gradients.Texture
    : s_WhiteTexture;

  private void UpdateTexture()
  {
    // An image's border has its own texture on the child.
    bool textured = _shape != null && !ImageFill && (_fillGradient != null || _strokeGradient != null);
    if (!textured)
    {
      _fillLayer = _strokeLayer = default;
      if (_textured)
      {
        _textured = false;
        SetMaterialDirty();
      }
      return;
    }
    Texture before = _gradients.Texture;
    _gradients.Update(
      _fillGradient,
      _strokeGradient,
      _shape.Width,
      _shape.Height,
      _shape.Height * _pixelsPerUnit,
      out _fillLayer,
      out _strokeLayer
    );
    // A new texture goes to the renderer; new colors in the same one are already there.
    if (!_textured || before != _gradients.Texture)
    {
      _textured = true;
      SetMaterialDirty();
    }
  }

  protected override void OnDestroy()
  {
    _gradients.Dispose();
    base.OnDestroy();
  }

  protected override void OnPopulateMesh(VertexHelper mesh)
  {
    mesh.Clear();
    DrawnVersion++;
    _drawn = false;
    DrawnFill = false;
    DrawnBorder = 0;
    DrawnImage = null;
    DrawnImageAlpha = 0;
    _drawnOutline.Clear();
    _drawnNormals.Clear();
    if (_shape == null)
      return;
    Rect rect = rectTransform.rect;
    if (FitsRect)
    {
      _shape.Width = Mathf.Max(OverlayShapeGeometry.MinimumSize, rect.width);
      _shape.Height = Mathf.Max(OverlayShapeGeometry.MinimumSize, rect.height);
      float radius = Mathf.Clamp(FitRounding, 0, Mathf.Min(_shape.Width, _shape.Height) * .5f);
      foreach (OverlayShapePoint point in _shape.Points)
        point.Radius = radius;
    }
    float width = _shape.Width,
      height = _shape.Height;
    if (_shape.Kind == OverlayShapeKind.Circle)
      OverlayShapeGeometry.Ellipse(
        width,
        height,
        Mathf.Clamp(Mathf.CeilToInt((width + height) * _pixelsPerUnit * .25f), 24, 128),
        _outline
      );
    else
    {
      OverlayShapeGeometry.Corners(_shape, _corners);
      _radii.Clear();
      foreach (OverlayShapePoint point in _shape.Points)
        _radii.Add(point.Radius);
      OverlayShapeGeometry.Outline(_corners, _radii, Mathf.Max(.05f, _pixelsPerUnit * .35f), _outline);
    }
    RemoveDuplicates(_outline);
    if (_outline.Count < 3)
      return;
    // Box space has y down; the rect's local space has y up from its bottom left.
    _local.Clear();
    foreach (NVector2 point in _outline)
      _local.Add(new Vector2(rect.xMin + point.X, rect.yMax - point.Y));
    float area = 0;
    for (int i = 0, j = _local.Count - 1; i < _local.Count; j = i++)
      area += _local[j].x * _local[i].y - _local[i].x * _local[j].y;
    if (Mathf.Abs(area) < 1e-4f)
      return;
    ComputeNormals(area > 0);
    OverlayShapeGeometry.Triangulate(_outline, _triangles);
    float feather = 1f / Mathf.Max(.01f, _pixelsPerUnit);
    float stroke = Mathf.Min(_shape.StrokeWidth, Mathf.Min(width, height) * .5f);
    _box = rect;
    SetTurn(rect);
    if (ImageFill)
    {
      if (ImageReady)
      {
        FrameImage();
        AddFill(mesh, feather);
        DrawnImage = _image;
        DrawnImageAlpha = _fill.a;
      }
    }
    else
    {
      AddShadow(mesh, feather, width, height);
      AddFill(mesh, feather);
      if (stroke > 0 && (_strokeLayer.Gradient || _stroke.a > 0))
        AddRing(mesh, 0, stroke, _strokeLayer.Gradient ? Color.white : _stroke, _strokeLayer, feather);
    }
    for (int i = 0; i < _local.Count; i++)
    {
      _drawnOutline.Add(Turned(_local[i]));
      _drawnNormals.Add(TurnedOffset(_normals[i]));
    }
    _drawn = true;
    DrawnFill =
      ImageFill ? DrawnImage != null && _fill.a > 0
      : _fillLayer.Gradient ? Shows(_fillGradient)
      : _fill.a > 0;
    DrawnBorder = stroke > 0 && (_strokeGradient != null ? Shows(_strokeGradient) : _stroke.a > 0) ? stroke : 0;
  }

  // ---- The rotation ----

  private void SetTurn(Rect rect)
  {
    _center = rect.center;
    float radians = -_shape.Rotation * Mathf.Deg2Rad;
    float cos = Mathf.Cos(radians),
      sin = Mathf.Sin(radians);
    // Turned clockwise as the screen shows it (the rect's y is up).
    _turnX = new Vector2(cos, sin);
    _turnY = new Vector2(-sin, cos);
  }

  private Vector2 Turned(Vector2 local) => _center + TurnedOffset(local - _center);

  private Vector2 TurnedOffset(Vector2 offset) => _turnX * offset.x + _turnY * offset.y;

  // ---- An image fill ----

  // Where the image sits in the box, in box units with y down.
  private float _imageX,
    _imageY,
    _imageWidth = 1,
    _imageHeight = 1;

  private void FrameImage() =>
    OverlayImageFitting.Frame(
      _fit,
      _shape.Width,
      _shape.Height,
      _image.Width,
      _image.Height,
      out _imageX,
      out _imageY,
      out _imageWidth,
      out _imageHeight
    );

  // A point of the rect's local space before the turn, in the image (0 to 1 across, v up).
  private Vector2 ImageUvStraight(Vector2 local)
  {
    float x = local.x - _box.xMin,
      y = _box.yMax - local.y;
    float u = (x - _imageX) / Mathf.Max(1e-4f, _imageWidth),
      v = 1 - (y - _imageY) / Mathf.Max(1e-4f, _imageHeight);
    // The picture mirrored inside its frame.
    return new Vector2(_flipX ? 1 - u : u, _flipY ? 1 - v : v);
  }

  // A gradient with any stop that isn't fully transparent.
  private static bool Shows(OverlayResolvedGradient gradient)
  {
    if (gradient == null)
      return false;
    for (int i = 0; i < gradient.Stops.Count; i++)
      if (gradient.Stops[i].Color.A > 0)
        return true;
    return false;
  }

  private Rect _box;

  // A vertex of a layer: its texture coordinate comes from where it sits in
  // the box (in the image, for an image fill), before the turn; then it is
  // turned into place. An image fill draws nothing else, its border being the child's.
  private void Vert(VertexHelper mesh, Vector2 position, Color color, in OverlayGradientLayer layer)
  {
    Vector2 uv;
    if (ImageReady)
    {
      Vector2 picture = ImageUvStraight(position);
      uv = _image.Uv(picture.x, picture.y);
    }
    else
      uv = layer.Uv(position.x - _box.xMin, _box.yMax - position.y, _shape.Width, _shape.Height);
    mesh.AddVert(Turned(position), color, uv);
  }

  // The outline moved by the fall and grown by the spread, solid up to its
  // soft edge, which fades out across the blur (one pixel's fade at least).
  private void AddShadow(VertexHelper mesh, float feather, float width, float height)
  {
    if (_shadowColor.a <= 0)
      return;
    OverlayGradientLayer layer = _textured ? _gradients.White : default;
    Color clear = _shadowColor;
    clear.a = 0;
    float soft = Mathf.Max(feather, _shadowBlur);
    // A soft edge wider than the shape can't pull its core inside out.
    float inner = Mathf.Max(_shadowSpread - soft * .5f, -Mathf.Min(width, height) * .45f),
      outer = _shadowSpread + soft * .5f;
    int start = mesh.currentVertCount;
    int count = _local.Count;
    for (int i = 0; i < count; i++)
      Vert(mesh, _local[i] + _shadowOffset + _normals[i] * inner, _shadowColor, layer);
    for (int i = 0; i < _triangles.Count; i += 3)
      mesh.AddTriangle(start + _triangles[i], start + _triangles[i + 1], start + _triangles[i + 2]);
    int edge = mesh.currentVertCount;
    for (int i = 0; i < count; i++)
      Vert(mesh, _local[i] + _shadowOffset + _normals[i] * outer, clear, layer);
    for (int i = 0; i < count; i++)
    {
      int next = (i + 1) % count;
      mesh.AddTriangle(start + i, edge + i, edge + next);
      mesh.AddTriangle(start + i, edge + next, start + next);
    }
  }

  private void AddFill(VertexHelper mesh, float feather)
  {
    bool gradient = _fillLayer.Gradient;
    if (!gradient && _fill.a <= 0)
      return;
    Color color = gradient ? Color.white : _fill;
    Color clear = color;
    clear.a = 0;
    int start = mesh.currentVertCount;
    int count = _local.Count;
    // Solid core pulled half a fade inward, then a ring fading outward.
    for (int i = 0; i < count; i++)
      Vert(mesh, _local[i] - _normals[i] * feather * .5f, color, _fillLayer);
    for (int i = 0; i < _triangles.Count; i += 3)
      mesh.AddTriangle(start + _triangles[i], start + _triangles[i + 1], start + _triangles[i + 2]);
    int outer = mesh.currentVertCount;
    for (int i = 0; i < count; i++)
      Vert(mesh, _local[i] + _normals[i] * feather * .5f, clear, _fillLayer);
    for (int i = 0; i < count; i++)
    {
      int next = (i + 1) % count;
      mesh.AddTriangle(start + i, outer + i, outer + next);
      mesh.AddTriangle(start + i, outer + next, start + next);
    }
  }

  // A band from `inset` to `inset + width` inside the outline, faded on both sides.
  private void AddRing(
    VertexHelper mesh,
    float inset,
    float width,
    Color color,
    in OverlayGradientLayer layer,
    float feather
  )
  {
    Color clear = color;
    clear.a = 0;
    int count = _local.Count;
    // Four offsets in locals: a key viewer's keys redraw their rings on every press, so no array.
    float offset0 = inset - feather * .5f,
      offset1 = inset + feather * .5f,
      offset2 = inset + width - feather * .5f,
      offset3 = inset + width + feather * .5f;
    if (offset2 < offset1)
      offset1 = offset2 = inset + width * .5f;
    int start = mesh.currentVertCount;
    for (int i = 0; i < count; i++)
    {
      Vert(mesh, _local[i] - _normals[i] * offset0, clear, layer);
      Vert(mesh, _local[i] - _normals[i] * offset1, color, layer);
      Vert(mesh, _local[i] - _normals[i] * offset2, color, layer);
      Vert(mesh, _local[i] - _normals[i] * offset3, clear, layer);
    }
    for (int i = 0; i < count; i++)
    {
      int a = start + i * 4,
        b = start + (i + 1) % count * 4;
      for (int band = 0; band < 3; band++)
      {
        mesh.AddTriangle(a + band, b + band, b + band + 1);
        mesh.AddTriangle(a + band, b + band + 1, a + band + 1);
      }
    }
  }

  // Outward unit normals, lengthened at corners so offsets keep a constant
  // distance from both edges, and capped so spikes stay short.
  private void ComputeNormals(bool counterClockwise)
  {
    _normals.Clear();
    int count = _local.Count;
    float side = counterClockwise ? 1 : -1;
    for (int i = 0; i < count; i++)
    {
      Vector2 previous = _local[(i + count - 1) % count],
        current = _local[i],
        next = _local[(i + 1) % count];
      Vector2 before = (current - previous).normalized,
        after = (next - current).normalized;
      Vector2 normalBefore = new Vector2(before.y, -before.x) * side;
      Vector2 normalAfter = new Vector2(after.y, -after.x) * side;
      Vector2 normal = (normalBefore + normalAfter).normalized;
      if (normal == Vector2.zero)
        normal = normalAfter;
      float miter = Vector2.Dot(normal, normalAfter);
      _normals.Add(normal / Mathf.Max(.25f, miter));
    }
  }

  private static void RemoveDuplicates(List<NVector2> points)
  {
    for (int i = points.Count - 1; i > 0 && points.Count > 0; i--)
      if (NVector2.DistanceSquared(points[i], points[i - 1]) < 1e-6f)
        points.RemoveAt(i);
    if (points.Count > 1 && NVector2.DistanceSquared(points[0], points[points.Count - 1]) < 1e-6f)
      points.RemoveAt(points.Count - 1);
  }

  public static Color Resolve(OverlayColorSettings color) => OverlayTextComposer.Resolve(color, UiTheme.Accent);
}
