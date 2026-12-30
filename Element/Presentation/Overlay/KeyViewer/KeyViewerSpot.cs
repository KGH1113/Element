using Element.Application.KeyViewer;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Domain.Overlay.Shape;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Images;
using Element.Presentation.Overlay.Shape;
using Element.Presentation.Overlay.Text;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// One box of a key viewer: a key, the look a
/// ghost key gives its spot, or a stat. A rounded box with its border, a
/// picture in place of box and label when it has one (the resting picture
/// dimmed while held without one of its own), its label, and its press count
/// inside the box or next to it, which bounces when it goes up. The box turns
/// with its rotation; a count outside it doesn't.
/// </summary>
internal sealed class KeyViewerSpot
{
  // Dim the resting picture to 62% while the key is held without a held picture.
  private const float DimmedPicture = .62f;
  private const string CountFormat = "{0}";

  private readonly GameObject _object;
  private readonly RectTransform _root;
  private readonly ShapeGraphic _box;
  private readonly ShapeGraphic _picture;
  private readonly RectTransform _pictureRect;
  private readonly RectTransform _content;
  private readonly RectMask2D _textClip;
  private Mask _turnedClip;
  private Image _turnedShape;
  private readonly TextMeshProUGUI _label;
  private readonly TextMeshProUGUI _count;
  private readonly TextMeshProUGUI _outside;
  private TextMeshProUGUI CounterText => _counter.Placement == KeyViewerCounterPlacement.Outside ? _outside : _count;
  private readonly OverlayShapeSettings _boxShape = OverlayShapeGeometry.Create(OverlayShapeKind.Square);
  private readonly OverlayShapeSettings _pictureShape = OverlayShapeGeometry.Create(OverlayShapeKind.Square);

  private readonly KeyViewerFontMaterials _materials;
  private Material _plainCounter,
    _idleCounter,
    _heldCounter;
  private OverlayFonts _fonts;
  private OverlayImages _images;
  private KeyViewerKeyStyle _style;
  private KeyViewerCounterStyle _counter;
  private Rect _rect;
  private bool _countShown;
  private bool _hidden = true;
  private bool _active;
  private bool _drawnActive;
  private bool _drawn;
  private int _countValue = int.MinValue;
  private double _countedAt = -1;
  private float _scale = 1;
  private float _countLine;
  private float _labelWidth;
  private bool _imageReady;
  private KeyViewerGraphGraphic _graph;
  private UiIcon _placeholder;
  private string _visualId;
  private float _rotation;

  public KeyViewerSpot(Transform boxes, Transform counts, string name, KeyViewerFontMaterials materials = null)
  {
    _materials = materials;
    _object = new GameObject(name, typeof(RectTransform));
    _root = (RectTransform)_object.transform;
    _root.SetParent(boxes, false);
    _root.anchorMin = _root.anchorMax = new Vector2(0, 1);
    _root.pivot = new Vector2(.5f, .5f);

    _box = Stretched("Box", _root).gameObject.AddComponent<ShapeGraphic>();
    _box.raycastTarget = false;
    _box.FitsRect = true;
    _pictureRect = Stretched("Picture", _root);
    _picture = _pictureRect.gameObject.AddComponent<ShapeGraphic>();
    _picture.raycastTarget = false;
    _picture.FitsRect = true;
    // The box hides what spills past its border.
    _content = Stretched("Content", _root);
    _textClip = _content.gameObject.AddComponent<RectMask2D>();
    _label = Text("Label", _content);
    _count = Text("Count", _content);
    _count.rectTransform.pivot = new Vector2(.5f, 0);
    _outside = Text(name + " Count", counts);
    _outside.rectTransform.pivot = new Vector2(.5f, 0);
    // Nothing shows until it is configured: a key without a ghost never configures its ghost's spot.
    _object.SetActive(false);
    _outside.gameObject.SetActive(false);
  }

  public GameObject Object => _object;

  /// <summary>Its count outside the box, in the viewer's layer for those.</summary>
  public GameObject CountObject => _outside.gameObject;

  public void Destroy()
  {
    UiFactory.Destroy(_outside.gameObject);
    UiFactory.Destroy(_object);
  }

  /// <summary>Whether its count is bouncing now; <see cref="Animate"/> then moves it on.</summary>
  public bool Bouncing { get; private set; }

  /// <summary>
  /// Sets what the box shows. <paramref name="rect"/> is its place in the
  /// viewer (top left, y down); <paramref name="countShown"/> whether it shows
  /// a count at all (a ghost's or a stat's too).
  /// </summary>
  public void Configure(
    KeyViewerKeyStyle style,
    KeyViewerCounterStyle counter,
    string label,
    Rect rect,
    float rotation,
    bool countShown,
    OverlayFonts fonts,
    OverlayImages images
  )
  {
    _style = style ?? new KeyViewerKeyStyle();
    _counter = counter ?? new KeyViewerCounterStyle();
    _fonts = fonts;
    _images = images;
    _rect = rect;
    _countShown = countShown && _counter.Enabled;
    _root.anchoredPosition = new Vector2(rect.center.x, -rect.center.y);
    _root.sizeDelta = rect.size;
    _root.localEulerAngles = new Vector3(0, 0, -rotation);
    _rotation = rotation;
    ClipText(countShown, rotation);

    float border = Mathf.Clamp(_style.BorderWidth, 0, Mathf.Min(rect.width, rect.height) * .5f);
    _boxShape.StrokeWidth = border;
    _box.FitRounding = Mathf.Max(0, _style.Radius);
    _pictureRect.offsetMin = _content.offsetMin = new Vector2(border, border);
    _pictureRect.offsetMax = _content.offsetMax = new Vector2(-border, -border);
    _picture.FitRounding = Mathf.Max(0, _style.Radius - border);

    TMP_FontAsset labelFont = Font(_style.Font, out Material labelMaterial);
    Dress(
      _label,
      labelFont,
      labelMaterial,
      _style.FontSize,
      _style.Bold,
      _style.Italic,
      _style.Underline,
      _style.Strikethrough
    );
    _label.text = label ?? string.Empty;
    _labelWidth = _label.preferredWidth;
    // A count without a font of its own takes the label's.
    TMP_FontAsset countFont = labelFont;
    Material countMaterial = labelMaterial;
    if (!string.IsNullOrEmpty(_counter.Font))
      countFont = Font(_counter.Font, out countMaterial);
    _plainCounter = countMaterial;
    CounterMaterials();
    DressCount(_count);
    DressCount(_outside);
    _countLine = LineHeight(countFont, _counter.FontSize);
    _countValue = int.MinValue;
    _drawn = false;
    Apply(_active, true);

    void DressCount(TextMeshProUGUI text) =>
      Dress(
        text,
        countFont,
        _active ? _heldCounter : _idleCounter,
        _counter.FontSize,
        _counter.Bold,
        _counter.Italic,
        _counter.Underline,
        _counter.Strikethrough
      );
  }

  internal void MoveTo(Vector2 position)
  {
    if (_rect.position.Equals(position))
      return;
    _rect.position = position;
    _root.anchoredPosition = new Vector2(_rect.center.x, -_rect.center.y);
    if (_outside.gameObject.activeSelf)
      PlaceOutside(_outside.rectTransform.sizeDelta);
  }

  // RectMask2D assumes its corners stay axis-aligned. A wide rotated key can
  // otherwise lose its label and count altogether. Only turned text needs a
  // stencil. Graphs and pictures already clip their own meshes.
  private void ClipText(bool text, float angle)
  {
    bool rotated = text && angle % 360 != 0;
    _textClip.enabled = text && !rotated;
    if (rotated && _turnedClip == null)
    {
      _turnedShape = _content.gameObject.AddComponent<Image>();
      _turnedShape.raycastTarget = false;
      _turnedClip = _content.gameObject.AddComponent<Mask>();
      _turnedClip.showMaskGraphic = false;
    }
    if (_turnedClip == null)
      return;
    _turnedShape.enabled = rotated;
    _turnedClip.enabled = rotated;
  }

  public void ConfigureVisual(KeyViewerStat stat, bool previewGraph = false)
  {
    KeyViewerVisualKind kind = stat.Visual?.Kind ?? KeyViewerVisualKind.Statistic;
    if (_visualId != stat.Id)
      ResetHistory();
    _visualId = stat.Id;
    // A graph box draws its graph and no words; a statistic is only ever its number.
    if (kind == KeyViewerVisualKind.Graph && stat.Graph != null)
    {
      if (_graph == null)
      {
        _graph = Stretched("Graph", _content).gameObject.AddComponent<KeyViewerGraphGraphic>();
        _graph.transform.SetAsFirstSibling();
      }
      _graph.Configure(stat);
      _graph.SetPreview(previewGraph);
    }
    else if (_graph != null)
    {
      _graph.Configure(null);
      _graph.ResetHistory();
    }

    bool icon = (kind is KeyViewerVisualKind.Image or KeyViewerVisualKind.Knob) && !_picture.gameObject.activeSelf;
    if (icon)
    {
      if (_placeholder == null)
      {
        _placeholder = Stretched("Symbol", _content).gameObject.AddComponent<UiIcon>();
        _placeholder.raycastTarget = false;
      }
      _placeholder.Kind = kind == KeyViewerVisualKind.Knob ? UiIconKind.Knob : UiIconKind.Image;
      _placeholder.rectTransform.localScale = Vector3.one * (kind == KeyViewerVisualKind.Knob ? .9f : .54f);
      _placeholder.color = _style.IdleText.Resolve(UiTheme.Accent);
      _placeholder.SetVerticesDirty();
    }
    if (_placeholder != null)
      _placeholder.gameObject.SetActive(icon);
  }

  public void ResetHistory() => _graph?.ResetHistory();

  /// <summary>Shows or ends the fixed styling graph of the private canvas; nothing for a box without a graph.</summary>
  public void SetGraphPreview(bool preview) => _graph?.SetPreview(preview);

  /// <summary>Its graph while that is drawn: on, and the spot shown. Null otherwise.</summary>
  internal KeyViewerGraphGraphic DrawnGraph => _graph != null && _graph.isActiveAndEnabled ? _graph : null;

  /// <summary>Counts up each time its graph's mesh goes to the renderer; 0 without a graph.</summary>
  internal int GraphDrawnVersion => _graph != null ? _graph.DrawnVersion : 0;

  public bool TickVisual(KeyViewerStat stat, double now, double value, IKeyViewerAxes axes)
  {
    if (stat.Visual?.Kind != KeyViewerVisualKind.Knob)
    {
      _graph?.Tick(now, value);
      return false;
    }
    KeyViewerVisual visual = stat.Visual;
    if (axes == null || !axes.TryRead(visual.AxisId, out float turns))
      return false;
    float angle = stat.Rotation + turns * 360 * Mathf.Clamp(visual.Sensitivity, .01f, 100) * (visual.Reverse ? -1 : 1);
    if (float.IsNaN(angle) || float.IsInfinity(angle) || Mathf.Approximately(angle, _rotation))
      return false;
    _rotation = angle;
    _root.localEulerAngles = new Vector3(0, 0, -angle);
    return true;
  }

  /// <summary>Shows or hides the whole spot: a hidden key, or an owner while its ghost shows.</summary>
  public void SetHidden(bool hidden)
  {
    if (_hidden == hidden)
      return;
    _hidden = hidden;
    Apply(_active, true);
  }

  /// <summary>Held or not, and the count with when it last went up (negative for never).</summary>
  public void SetState(bool active, int count, double countedAt, double now)
  {
    _countedAt = countedAt;
    bool countChanged = _countShown && count != _countValue;
    if (countChanged)
    {
      _countValue = count;
      // Configure resets the value when placement changes. Only the selected
      // label needs new glyphs or a width measurement for this press.
      CounterText.SetText(CountFormat, count);
    }
    Apply(active, false, countChanged);
    Bouncing = !_hidden && _countShown && KeyViewerBounce.Bouncing(_counter, now, _countedAt);
    if (Bouncing)
      Animate(now);
    else
      SetScale(1);
  }

  /// <summary>Moves the count's bounce on to <paramref name="now"/>.</summary>
  public void Animate(double now)
  {
    Bouncing = !_hidden && _countShown && KeyViewerBounce.Bouncing(_counter, now, _countedAt);
    SetScale(Bouncing ? KeyViewerBounce.Scale(_counter, now, _countedAt) : 1);
  }

  /// <summary>Edges fade over one screen pixel at <paramref name="pixelsPerUnit"/> pixels per viewer unit.</summary>
  public void SetPixelsPerUnit(float pixelsPerUnit)
  {
    _box.SetPixelsPerUnit(pixelsPerUnit);
    _picture.SetPixelsPerUnit(pixelsPerUnit);
  }

  private void CounterMaterials()
  {
    _idleCounter = _heldCounter = _plainCounter;
    if (_materials == null || !_countShown)
      return;
    _idleCounter = _materials.Counter(_plainCounter, _counter.IdleStroke.Resolve(UiTheme.Accent), _counter.FontSize);
    _heldCounter = _materials.Counter(_plainCounter, _counter.ActiveStroke.Resolve(UiTheme.Accent), _counter.FontSize);
  }

  /// <summary>Refreshes linked paints without disturbing the count or the graph's history.</summary>
  public void RefreshHighlight(KeyViewerStat stat = null)
  {
    // All live counter materials need to be retained, including fixed-color ones.
    CounterMaterials();
    if (stat?.Visual?.Kind == KeyViewerVisualKind.Graph && stat.Graph?.Color.Highlight == true)
      _graph?.Configure(stat);
    if (
      (_active ? _style.ActiveText : _style.IdleText).Highlight
      || (_active ? _style.ActiveBorder : _style.IdleBorder).Highlight
      || (_active ? _style.ActiveBackground : _style.IdleBackground).Highlight
      || (
        _countShown
        && (
          (_active ? _counter.ActiveFill : _counter.IdleFill).Highlight
          || (_active ? _counter.ActiveStroke : _counter.IdleStroke).Highlight
        )
      )
    )
      Apply(_active, true);
  }

  private void Apply(bool active, bool force, bool countChanged = false)
  {
    _active = active;
    if (_style == null)
      return;
    OverlayImage idle = Image(_style.IdleImage);
    OverlayImage held = Image(_style.ActiveImage);
    bool imageReady = (idle != null && idle.Ready) || (held != null && held.Ready);
    // A single key event visits every spot. Hidden/configuration changes
    // force a redraw, so unchanged spots need no Unity object queries.
    if (!force && _drawn && _drawnActive == active && imageReady == _imageReady)
    {
      if (countChanged)
        Layout();
      return;
    }
    bool transparent = active ? _style.ActiveTransparent : _style.IdleTransparent;
    bool shown = !_hidden && !transparent;
    if (_object.activeSelf != shown)
      _object.SetActive(shown);
    bool outsideShown = !_hidden && _countShown && _counter.Placement == KeyViewerCounterPlacement.Outside;
    if (_outside.gameObject.activeSelf != outsideShown)
      _outside.gameObject.SetActive(outsideShown);
    _drawn = true;
    _drawnActive = active;
    _imageReady = imageReady;

    // A picture takes the place of the box's color and the label.
    OverlayImage picture = active && held != null ? held : idle;
    bool pictured = picture != null;
    Color accent = UiTheme.Accent;
    KeyViewerColor paint = active ? _style.ActiveBackground : _style.IdleBackground;
    Color background = paint.Resolve(accent);
    if (
      pictured
      && !paint.Highlight
      && (
        background == KeyViewerKeyStyle.DefaultIdleBackground || background == KeyViewerKeyStyle.DefaultActiveBackground
      )
    )
      background = Color.clear;
    Color border = (active ? _style.ActiveBorder : _style.IdleBorder).Resolve(accent);
    _box.SetShape(_boxShape, background, border);
    if (_picture.gameObject.activeSelf != pictured)
      _picture.gameObject.SetActive(pictured);
    if (pictured)
    {
      bool dimmed = active && held == null;
      Color tint = dimmed ? new Color(DimmedPicture, DimmedPicture, DimmedPicture, 1) : Color.white;
      OverlayImageFit fit = active && held != null ? _style.ActiveImageFit : _style.IdleImageFit;
      _picture.SetShape(_pictureShape, tint, Color.clear, null, null, picture, fit, false, false);
    }

    bool insideCount = _countShown && _counter.Placement == KeyViewerCounterPlacement.Inside && !pictured;
    bool labelShown = !pictured && !string.IsNullOrEmpty(_label.text);
    if (_label.gameObject.activeSelf != labelShown)
      _label.gameObject.SetActive(labelShown);
    if (_count.gameObject.activeSelf != insideCount)
      _count.gameObject.SetActive(insideCount);
    _label.color = (active ? _style.ActiveText : _style.IdleText).Resolve(accent);
    Color fill = (active ? _counter.ActiveFill : _counter.IdleFill).Resolve(accent);
    _count.color = _outside.color = fill;
    Material counter = active ? _heldCounter : _idleCounter;
    if (counter != null && _count.fontSharedMaterial != counter)
      _count.fontSharedMaterial = _outside.fontSharedMaterial = counter;
    Layout();
  }

  // Places the label and the count in the box's content (inside its border), or the count outside the box.
  private void Layout()
  {
    float border = _boxShape.StrokeWidth;
    Rect content = new(0, 0, Mathf.Max(0, _rect.width - border * 2), Mathf.Max(0, _rect.height - border * 2));
    // Keep the outer edge fixed even if TMP refines the glyph width after activation.
    TextAlignmentOptions alignment = TextAlignmentOptions.Center;
    // CSS "leading-none": the label's line is as tall as its letters.
    Vector2 label = new(_labelWidth, _style.FontSize);
    Vector2 count = new(_countShown ? CounterText.preferredWidth : 0, _countLine);
    if (_countShown && _counter.Placement == KeyViewerCounterPlacement.Inside && _count.gameObject.activeSelf)
    {
      KeyViewerCounterLayout.Inside(
        content,
        _counter.Side,
        _counter.Arrangement,
        Mathf.Max(0, _counter.Gap),
        label,
        count,
        out Rect labelRect,
        out Rect countRect
      );
      if (_counter.Arrangement == KeyViewerCounterArrangement.Between)
      {
        if (_counter.Side == KeyViewerCounterSide.Right)
          alignment = TextAlignmentOptions.Left;
        else if (_counter.Side == KeyViewerCounterSide.Left)
          alignment = TextAlignmentOptions.Right;
      }
      Place(_label.rectTransform, labelRect);
      Place(_count.rectTransform, countRect);
    }
    else
      Place(_label.rectTransform, content);
    if (_label.alignment != alignment)
      _label.alignment = alignment;
    if (_outside.gameObject.activeSelf)
      PlaceOutside(count);
  }

  private void PlaceOutside(Vector2 count)
  {
    Rect outside = KeyViewerCounterLayout.Outside(_rect, _counter.Side, Mathf.Max(0, _counter.Gap), count);
    RectTransform rect = _outside.rectTransform;
    rect.anchoredPosition = new Vector2(outside.center.x, -outside.yMax);
    rect.sizeDelta = outside.size;
  }

  // A rect in the box (top left, y down) on a child anchored to the box's top left.
  private static void Place(RectTransform rect, Rect place)
  {
    rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
    rect.anchoredPosition = new Vector2(
      place.x + rect.pivot.x * place.width,
      -(place.y + (1 - rect.pivot.y) * place.height)
    );
    rect.sizeDelta = place.size;
  }

  private void SetScale(float scale)
  {
    if (Mathf.Approximately(scale, _scale))
      return;
    _scale = scale;
    Vector3 size = new(scale, scale, 1);
    _count.rectTransform.localScale = size;
    _outside.rectTransform.localScale = size;
  }

  private OverlayImage Image(string name) => _images == null || string.IsNullOrEmpty(name) ? null : _images.Get(name);

  private TMP_FontAsset Font(string key, out Material material)
  {
    if (_fonts == null)
    {
      material = null;
      return null;
    }
    TMP_FontAsset asset;
    if (!_fonts.TryFont(key, out asset, out material))
    {
      asset = _fonts.DefaultAsset;
      material = _fonts.DefaultMaterial;
    }
    // The fonts' own materials draw a shadow; the words of a key viewer have none.
    if (_materials != null)
      material = _materials.Plain(material);
    return asset;
  }

  private static float LineHeight(TMP_FontAsset font, float size)
  {
    if (font == null)
      return size * 1.2f;
    UnityEngine.TextCore.FaceInfo face = font.faceInfo;
    return face.pointSize > 0 ? face.lineHeight / face.pointSize * face.scale * size : size * 1.2f;
  }

  private static void Dress(
    TextMeshProUGUI text,
    TMP_FontAsset font,
    Material material,
    float size,
    bool bold,
    bool italic,
    bool underline,
    bool strikethrough
  )
  {
    if (font != null && text.font != font)
      text.font = font;
    if (material != null && text.fontSharedMaterial != material)
      text.fontSharedMaterial = material;
    text.fontSize = Mathf.Max(1, size);
    // Bold letters keep the advance of the face, as in a browser.
    text.characterSpacing = KeyViewerTypography.Tracking(text.font, bold, italic);
    FontStyles style = FontStyles.Normal;
    if (bold)
      style |= FontStyles.Bold;
    if (italic)
      style |= FontStyles.Italic;
    if (underline)
      style |= FontStyles.Underline;
    if (strikethrough)
      style |= FontStyles.Strikethrough;
    text.fontStyle = style;
  }

  private static RectTransform Stretched(string name, Transform parent)
  {
    GameObject child = new(name, typeof(RectTransform));
    RectTransform rect = (RectTransform)child.transform;
    rect.SetParent(parent, false);
    rect.anchorMin = Vector2.zero;
    rect.anchorMax = Vector2.one;
    rect.offsetMin = rect.offsetMax = Vector2.zero;
    return rect;
  }

  private static TextMeshProUGUI Text(string name, Transform parent)
  {
    GameObject child = new(name, typeof(RectTransform));
    child.transform.SetParent(parent, false);
    TextMeshProUGUI text = child.AddComponent<TextMeshProUGUI>();
    // An inactive overlay delays TMP's Awake. Measure in canvas units from the first Configure.
    text.isOrthographic = true;
    text.raycastTarget = false;
    text.richText = false;
    text.parseCtrlCharacters = false;
    text.textWrappingMode = TextWrappingModes.NoWrap;
    text.overflowMode = TextOverflowModes.Overflow;
    text.alignment = TextAlignmentOptions.Center;
    text.margin = Vector4.zero;
    return text;
  }

  public void Rasterize(ShapeCover shapes, ViewerCoverRuns runs)
  {
    shapes.Rasterize(_box, runs);
    shapes.Rasterize(_picture, runs);
    TextOverlayElement.RasterizeText(_label, _fonts, runs);
    TextOverlayElement.RasterizeText(_count, _fonts, runs);
    TextOverlayElement.RasterizeText(_outside, _fonts, runs);
  }
}
