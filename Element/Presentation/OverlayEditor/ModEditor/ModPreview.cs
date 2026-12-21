using System;
using Element.Application.Mods;
using Element.Configuration.Overlay;
using Element.Domain.Layout;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Mods;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementKit;
using ElementKit.Hosting;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.ModEditor;

/// <summary>
/// The live preview on a mod element's editing screen: a second instance of
/// the mod's element showing its body where the screen put its Preview part,
/// at its in-game size unless that doesn't fit, following each change as it
/// happens; while Grow from is open, a dot marks its point.
/// </summary>
internal sealed class ModPreview
{
  private readonly ModFailureGuard _guard;
  private RectTransform _place;
  private RectTransform _holder;
  private ModBodyPanel _body;
  private OverlayElement _instance;
  private UiCapsuleGraphic _growMark;
  private Rect _area;
  private float _elementScale = 1;
  private Vector2 _boxTopLeft;
  private float _unitsToFrame = 1;

  public ModPreview(ModFailureGuard guard) => _guard = guard;

  /// <summary>The mod's preview instance; null when it couldn't be made.</summary>
  public OverlayElement Instance => _instance;

  /// <summary>The element's own scale, which the preview draws at.</summary>
  public float ElementScale
  {
    set => _elementScale = value;
  }

  /// <summary>The rect its Preview part laid out, which it draws in; null while the screen has none.</summary>
  public RectTransform Place => _place;

  /// <summary>The room it fits in, inside its place (frame units); the editor narrows it while a tool reaches over.</summary>
  public Rect Area
  {
    get => _area;
    set => _area = value;
  }

  /// <summary>A second instance of <paramref name="type"/>, with <paramref name="data"/>; false when the mod failed.</summary>
  public bool Create(ElementClass type, string data)
  {
    OverlayElement instance = type.Create(out Exception error);
    if (instance == null)
    {
      _guard.Failed("being made", error);
      return false;
    }
    _instance = instance;
    return _guard.Run(
      "starting",
      () =>
      {
        instance.RunLoad(data);
        instance.RunShow(true, Korean);
      }
    );
  }

  /// <summary>
  /// Draws the body under <paramref name="place"/>, the Preview part's rect;
  /// false when the mod failed to draw it.
  /// </summary>
  public bool Attach(RectTransform place, UiFactory ui, OverlayFonts fonts)
  {
    Detach();
    if (_instance == null || place == null)
      return false;
    _place = place;
    _holder = ui.Rect("Preview", place, 0, 0, 10, 10);
    _holder.anchorMin = _holder.anchorMax = _holder.pivot = new Vector2(0, 1);
    _body = new ModBodyPanel(_holder, "Mod body", fonts);
    _growMark = ui.Capsule("Grow point", place, 0, 0, 12, 12, UiPalette.SoftAccent);
    _growMark.gameObject.SetActive(false);
    Exception drawn = _body.Show(_instance.RunBody);
    if (drawn == null)
      return true;
    _guard.Failed("drawing", drawn);
    return false;
  }

  /// <summary>Its place went (the screen no longer shows the part): the body goes with it.</summary>
  public void Detach()
  {
    _body?.Dispose();
    _body = null;
    if (_holder != null)
      UiFactory.Destroy(_holder.gameObject);
    if (_growMark != null)
      UiFactory.Destroy(_growMark.gameObject);
    _holder = null;
    _growMark = null;
    _place = null;
  }

  /// <summary>Once a frame: the body follows what it reads and the screen's scale. One that fails stays as it last drew.</summary>
  public void Tick(float frameScale)
  {
    if (_instance == null || _guard.HasFailed("drawing") || _guard.HasFailed("reading its mod"))
      return;
    KitFrame.Publish(UiTheme.Accent);
    if (!_guard.Run("reading its mod", _instance.RunPolls))
      return;
    if (_body == null)
      return;
    Exception error = _body.Tick(_unitsToFrame * frameScale);
    if (error != null)
      _guard.Failed("drawing", error);
  }

  /// <summary>
  /// The element at its in-game size, made smaller only to fit its area;
  /// false before there is a drawing. <paramref name="box"/> is its size on screen (frame units).
  /// </summary>
  public bool Fit(float frameScale, out Vector2 box)
  {
    box = default;
    if (_body == null || !_body.Shown)
      return false;
    Vector2 size = _body.Size;
    size = new Vector2(Mathf.Max(1, size.x), Mathf.Max(1, size.y));
    float units = _elementScale * OverlayLayoutPosition.ScreenScale(Screen.width, Screen.height) / frameScale;
    float fit = Mathf.Min(
      1,
      Mathf.Max(0, _area.width) / (size.x * units),
      Mathf.Max(0, _area.height) / (size.y * units)
    );
    _unitsToFrame = units * Mathf.Max(fit, .0001f);
    box = size * _unitsToFrame;
    _boxTopLeft = new Vector2(_area.center.x - box.x * .5f, _area.center.y - box.y * .5f);
    _holder.anchoredPosition = new Vector2(_boxTopLeft.x, -_boxTopLeft.y);
    _holder.sizeDelta = size;
    _holder.localScale = new Vector3(_unitsToFrame, _unitsToFrame, 1);
    return true;
  }

  /// <summary>While Grow from is open (<paramref name="show"/>), a dot at <paramref name="point"/> of the box.</summary>
  public void PlaceGrowMark(Vector2 box, bool show, Anchor9 point)
  {
    if (_growMark == null)
      return;
    if (_growMark.gameObject.activeSelf != show)
      _growMark.gameObject.SetActive(show);
    if (!show)
      return;
    Vector2 at =
      _boxTopLeft
      + new Vector2(box.x * OverlayLayoutPosition.AnchorX(point), box.y * OverlayLayoutPosition.AnchorY(point));
    UiFactory.Place(_growMark.rectTransform, at.x - 6, at.y - 6, 12, 12);
    _growMark.transform.SetAsLastSibling();
  }

  /// <summary>The mod's instance goes; its drawing is cleared.</summary>
  public void TearDown()
  {
    Detach();
    _instance = null;
  }
}
