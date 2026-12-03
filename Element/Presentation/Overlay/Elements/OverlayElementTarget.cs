using System;
using Element.Application.Layout;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Ui.Widgets;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Element.Presentation.Overlay.Elements;

/// <summary>
/// Placement shared by text and shape elements: anchored offsets and a uniform
/// scale, staged while the pointer edits and saved only on commit. Content
/// bounds, not the edit rectangle, carry the anchor, so a value growing wider
/// keeps the chosen edge in place.
/// </summary>
internal abstract class OverlayElementTarget : IOverlayLayoutTarget, IOverlayCover, IDisposable
{
  private readonly Vector3[] _corners = new Vector3[4];
  private readonly OverlayLayoutSettings _stagedSettings = new();
  private UnityEngine.Canvas _canvas;
  private bool _staged;
  private Rect _stageOrigin;
  private bool _applying;

  // Counts up whenever the element may have moved, changed size or shown or
  // hidden; each kind adds what changes its drawing (IOverlayCover).
  private int _placementVersion;

  protected OverlayElementTarget(Transform parent, string name)
  {
    GameObject root = new(name, typeof(RectTransform));
    Rect = root.GetComponent<RectTransform>();
    Rect.SetParent(parent, false);
  }

  protected internal RectTransform Rect { get; private set; }
  public OverlayLayoutSettings Settings { get; private set; }
  public string Id => Settings?.Id ?? string.Empty;
  public string TemplateId => Settings?.TemplateId ?? string.Empty;
  public abstract string Label { get; }
  public bool Available => Rect != null;
  public bool Enabled => Settings == null || Settings.Enabled;
  public float EffectiveScale => Rect != null ? Rect.localScale.x : 1f;

  /// <summary>Pending placement fits run on their first layout; the host fits these.</summary>
  public bool PendingFit => !string.IsNullOrEmpty(Settings?.PendingGroup);

  // Physical pixels, origin at the top left.
  public virtual Rect Bounds => BoundsFollowContent ? AnchorBounds : RectBounds;
  public virtual Rect SelectionBounds => Enabled ? Bounds : default;

  /// <summary>Whether <see cref="Bounds"/> measures the drawn content instead of the layout rectangle.</summary>
  protected virtual bool BoundsFollowContent => false;

  // The layer this element sits in fills the canvas, so its rect is the viewport
  // in canvas units: the game window, or OrbitRender's video while it renders.
  private Rect Viewport => Rect.parent is RectTransform layer ? layer.rect : default;

  /// <summary>Canvas pixels per canvas unit: the window's, or the video's while OrbitRender renders.</summary>
  protected float CanvasScale
  {
    get
    {
      if (_canvas == null)
        _canvas = Rect.GetComponentInParent<UnityEngine.Canvas>()?.rootCanvas;
      return _canvas != null && _canvas.scaleFactor > 0 ? _canvas.scaleFactor : 1f;
    }
  }

  // Bounds, the layout rectangle and the content in canvas units, origin at the
  // viewport's top left. Unlike the pixel bounds above, these hold whatever
  // camera draws the canvas.
  private Rect CanvasBounds => BoundsFollowContent ? CanvasAnchorBounds : CanvasRectBounds;

  protected Rect CanvasRectBounds => Rect == null ? default : InCanvas(Rect.rect);

  private Rect CanvasAnchorBounds => TryGetLocalContent(out Rect local) ? InCanvas(local) : CanvasRectBounds;

  private Rect InCanvas(Rect local)
  {
    Rect viewport = Viewport;
    Matrix4x4 toLayer = Matrix4x4.TRS(Rect.localPosition, Rect.localRotation, Rect.localScale);
    Vector2 minimum = new(float.PositiveInfinity, float.PositiveInfinity);
    Vector2 maximum = new(float.NegativeInfinity, float.NegativeInfinity);
    for (int i = 0; i < 4; i++)
    {
      Vector3 point = toLayer.MultiplyPoint3x4(
        new Vector3((i & 1) == 0 ? local.xMin : local.xMax, i < 2 ? local.yMin : local.yMax, 0)
      );
      Vector2 canvas = new(point.x - viewport.xMin, viewport.yMax - point.y);
      minimum = Vector2.Min(minimum, canvas);
      maximum = Vector2.Max(maximum, canvas);
    }
    return UnityEngine.Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
  }

  protected Rect RectBounds
  {
    get
    {
      if (Rect == null)
        return default;
      Rect.GetWorldCorners(_corners);
      Vector2 topLeft = RectTransformUtility.WorldToScreenPoint(null, _corners[1]);
      Vector2 bottomRight = RectTransformUtility.WorldToScreenPoint(null, _corners[3]);
      return new Rect(topLeft.x, Screen.height - topLeft.y, bottomRight.x - topLeft.x, topLeft.y - bottomRight.y);
    }
  }

  // The content in the element's local space; false until it has been laid out.
  protected abstract bool TryGetLocalContent(out Rect local);

  internal Rect AnchorBounds
  {
    get
    {
      if (Rect == null || !TryGetLocalContent(out Rect local))
        return RectBounds;
      Vector2 minimum = new(float.PositiveInfinity, float.PositiveInfinity);
      Vector2 maximum = new(float.NegativeInfinity, float.NegativeInfinity);
      for (int i = 0; i < 4; i++)
      {
        Vector3 point = new((i & 1) == 0 ? local.xMin : local.xMax, i < 2 ? local.yMin : local.yMax, 0);
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, Rect.TransformPoint(point));
        screen.y = Screen.height - screen.y;
        minimum = Vector2.Min(minimum, screen);
        maximum = Vector2.Max(maximum, screen);
      }
      return UnityEngine.Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
    }
  }

  public bool HasContent => Rect != null && TryGetLocalContent(out _);

  /// <inheritdoc/>
  public virtual int CoverVersion => _placementVersion;

  /// <summary>On, and on screen: its canvas shows, nothing hides it and 보이기 says to draw it.</summary>
  protected bool OnScreen =>
    Rect != null && Settings != null && Enabled && _shown && Rect.gameObject.activeInHierarchy;

  /// <summary>Its rectangle on screen while it shows; kinds whose drawing reaches further say so.</summary>
  public virtual bool TryGetCoverBounds(out LayoutBounds screenTopLeft)
  {
    screenTopLeft = default;
    if (!OnScreen)
      return false;
    Rect bounds = Bounds;
    screenTopLeft = new LayoutBounds(bounds.x, bounds.y, bounds.width, bounds.height);
    return bounds.width > 0 && bounds.height > 0;
  }

  /// <inheritdoc/>
  public abstract void Rasterize(ViewerCoverRuns runs);

  /// <summary>Something its kind draws changed where the base can't see it.</summary>
  protected void CoverChanged() => _placementVersion++;

  /// <summary>
  /// A point of this element's rect, in screen pixels from the top left, via
  /// <paramref name="toWorld"/> (its <see cref="Transform.localToWorldMatrix"/>,
  /// read once per drawing). An overlay canvas's world space is the screen's.
  /// </summary>
  protected static NVector2 ToScreen(in Matrix4x4 toWorld, Vector3 local, float screenHeight)
  {
    Vector3 world = toWorld.MultiplyPoint3x4(local);
    return new NVector2(world.x, screenHeight - world.y);
  }

  public void Configure(OverlayLayoutSettings settings)
  {
    Settings = settings;
    Apply();
  }

  /// <summary>Re-reads content and placement, dropping any staged gesture.</summary>
  public void Apply()
  {
    if (Rect == null || Settings == null)
      return;
    _staged = false;
    ReadGrowth();
    ReadFields();
    ApplyContent();
    ApplyPosition();
  }

  public void RefreshLayout() => Apply();

  /// <summary>
  /// Puts the element at <paramref name="index"/> among the layer's elements,
  /// counted from the back; false when it has no object to place.
  /// </summary>
  public bool DrawAt(int index)
  {
    if (Rect == null)
      return false;
    if (Rect.GetSiblingIndex() != index)
      Rect.SetSiblingIndex(index);
    return true;
  }

  // Text runs or shape geometry changed in Settings.
  protected abstract void ApplyContent();

  // Anchors, pivot, size and scale of the unplaced element: a converted
  // built-in's original place, or the center of the screen.
  protected abstract void ResetPose();

  /// <summary>
  /// Drawn in the overlay editor (<paramref name="preview"/>): values without
  /// data read their examples, and an element 보이기 hides is drawn faint, to
  /// be found and picked. Kinds that draw differently there say more.
  /// </summary>
  public virtual void SetPreview(bool preview)
  {
    if (_faintWhenHidden == preview)
      return;
    _faintWhenHidden = preview;
    WorkOutFields();
    ApplyShown();
  }

  /// <summary>
  /// Once a frame while the overlay is shown: redraws when one of
  /// <paramref name="changes"/> affects it. While <paramref name="settle"/>
  /// (a level starting or restarting), values take their new look at once.
  /// </summary>
  public abstract void Refresh(OverlayValueMask changes, bool settle);

  public void SetEnabled(bool enabled)
  {
    if (Settings == null)
      return;
    Settings.Enabled = enabled;
    ApplyVisibility();
    _placementVersion++;
  }

  public void ResetLayout()
  {
    if (Settings == null)
      return;
    Domain.Overlay.Defaults.OverlayElementDefaults.ResetPlacement(Settings);
    Apply();
  }

  protected void ApplyPosition()
  {
    if (Rect == null || Settings == null || _applying)
      return;
    _applying = true;
    try
    {
      ApplyVisibility();
      ResetPose();
      _appliedMove = Vector2.zero;
      OverlayLayoutSettings settings = _staged ? _stagedSettings : Settings;
      // Fitting a converted combo needs the built-in arrangement first.
      if (!settings.Customized || PendingFit)
        return;
      bool anchored = OverlayLayoutPosition.IsAnchored(settings);
      float scale = ValidScale(settings.Scale, anchored);
      Rect.localScale = new Vector3(scale, scale, 1);
      // Canvas units, not screen pixels: while OrbitRender renders, the canvas
      // is its video, drawn by its own camera at the video's size and aspect.
      Rect viewport = Viewport;
      FitVisibleSize(CanvasBounds, viewport.width, viewport.height);
      // Legacy centers refer to the edit rectangle; anchors refer to content.
      Rect positioned = anchored ? CanvasAnchorBounds : CanvasRectBounds;
      LayoutBounds resolved = OverlayLayoutPosition.ResolveInCanvas(
        settings,
        positioned.width,
        positioned.height,
        viewport.width,
        viewport.height
      );
      Rect bounds = CanvasBounds;
      LayoutBounds visible = OverlayLayoutGeometry.KeepVisible(
        new LayoutBounds(
          bounds.x + resolved.X - positioned.x,
          bounds.y + resolved.Y - positioned.y,
          bounds.width,
          bounds.height
        ),
        viewport.width,
        viewport.height
      );
      Rect.anchoredPosition += new Vector2(visible.X - bounds.x, bounds.y - visible.Y);
      // Kept at its distance from the anchor, the element stays in place when
      // the canvas changes size before the next layout, as the built-ins do.
      (float x, float y) = OverlayLayoutPosition.AnchorPoint(settings);
      PinTo(new Vector2(x, 1 - y));
    }
    finally
    {
      // 이동 goes on top of the place, after it was kept on screen: the place stays inside, the move doesn't.
      ApplyMove();
      _applying = false;
      _placementVersion++;
    }
  }

  // Off means deleted: the object goes. 보이기 only fades it, so its text keeps its meshes.
  private void ApplyVisibility()
  {
    bool enabled = Enabled;
    if (Rect.gameObject.activeSelf != enabled)
      Rect.gameObject.SetActive(enabled);
    ApplyShown();
  }

  public void SetBounds(Rect bounds)
  {
    if (Rect == null || Settings == null || bounds.width <= 0f || bounds.height <= 0f)
      return;
    Rect current = Bounds;
    if (
      current.width <= 0f
      || !OverlayLayoutGeometry.Finite(bounds.center.x)
      || !OverlayLayoutGeometry.Finite(bounds.center.y)
    )
      return;
    if (Same(current, bounds))
      return;
    BeginStage();
    float scale = ValidScale(Rect.localScale.x * bounds.width / current.width, true);
    Rect.localScale = new Vector3(scale, scale, 1);
    _placementVersion++;
    FitVisibleSize(Bounds, Screen.width, Screen.height);
    StageCenter(bounds.center);
  }

  /// <summary>Remembers where a gesture started, once per gesture.</summary>
  protected void BeginStage()
  {
    if (!_staged)
      _stageOrigin = Bounds;
  }

  /// <summary>Moves the element so its bounds center on <paramref name="center"/>, staged.</summary>
  protected void StageCenter(Vector2 center)
  {
    // The gesture moves what is drawn; the place is that less 이동, and only the place is kept on screen.
    Vector2 shift = MoveOnScreen();
    Rect fitted = Bounds;
    LayoutBounds visible = OverlayLayoutGeometry.KeepVisible(
      new LayoutBounds(
        center.x - shift.x - fitted.width * .5f,
        center.y - shift.y - fitted.height * .5f,
        fitted.width,
        fitted.height
      ),
      Screen.width,
      Screen.height
    );
    MoveCenter(new Vector2(visible.X + visible.Width * .5f + shift.x, visible.Y + visible.Height * .5f + shift.y));
    if (Same(Bounds, _stageOrigin) && !ContentChangedWhileStaged)
    {
      _staged = false;
      return;
    }
    Rect content = Unmoved(AnchorBounds);
    OverlayLayoutSettings previous = _staged ? _stagedSettings : Settings;
    AnchoredLayoutPosition position = OverlayLayoutPosition.Capture(
      new LayoutBounds(content.x, content.y, content.width, content.height),
      Screen.width,
      Screen.height,
      OverlayLayoutPosition.IsAnchored(previous) ? previous.Anchor : null,
      Settings.GrowFrom
    );
    if (!position.IsValid)
      return;
    StorePosition(_stagedSettings, position);
    _stagedSettings.GrowFrom = Settings.GrowFrom;
    _stagedSettings.Scale = EffectiveScale;
    _staged = true;
  }

  // Shapes resize their box in place; the staged placement must still commit.
  protected virtual bool ContentChangedWhileStaged => false;

  public void CommitLayout(bool reselectAnchor, bool initialize = false)
  {
    if ((!_staged && !initialize) || Settings == null || Rect == null)
      return;
    Commit(
      !reselectAnchor && OverlayLayoutPosition.IsAnchored(Settings) ? Settings.Anchor : null,
      reselectAnchor && !initialize
    );
  }

  public void CommitLayout(Anchor9 anchor)
  {
    if (Settings == null || Rect == null)
      return;
    Commit(anchor, true);
  }

  // Saves the placement against anchor, or the nearest screen point for null.
  private void Commit(Anchor9? anchor, bool keepScale)
  {
    // What is saved is the place: what is drawn less 이동.
    Rect content = Unmoved(AnchorBounds);
    AnchoredLayoutPosition position = OverlayLayoutPosition.Capture(
      new LayoutBounds(content.x, content.y, content.width, content.height),
      Screen.width,
      Screen.height,
      anchor,
      Settings.GrowFrom
    );
    if (!position.IsValid)
      return;
    bool preserveScale =
      keepScale
      && OverlayLayoutPosition.IsAnchored(Settings)
      && OverlayLayoutGeometry.Finite(Settings.Scale)
      && Settings.Scale > 0;
    float scale = preserveScale ? Settings.Scale : EffectiveScale;
    StorePosition(Settings, position);
    Vector2 center = Unmoved(Bounds).center;
    Settings.CenterX = center.x / Mathf.Max(1, Screen.width);
    Settings.CenterY = center.y / Mathf.Max(1, Screen.height);
    Settings.Scale = scale;
    Settings.PendingGroup = string.Empty;
    _staged = false;
  }

  /// <summary>
  /// The point the element grows from when its size changes: its own choice,
  /// or with Auto the anchor picked from where it sits.
  /// </summary>
  public Anchor9 GrowPoint
  {
    get
    {
      if (Settings == null)
        return Anchor9.Center;
      if (OverlayLayoutPosition.ValidGrowth(Settings.GrowFrom))
        return (Anchor9)(int)Settings.GrowFrom;
      if (OverlayLayoutPosition.IsAnchored(Settings))
        return Settings.Anchor;
      // Unplaced elements sit centered until their first edit.
      if (!Settings.Customized)
        return Anchor9.Center;
      Rect content = Unmoved(AnchorBounds);
      return OverlayLayoutPosition.SelectAnchor(
        new LayoutBounds(content.x, content.y, content.width, content.height),
        Screen.width,
        Screen.height
      );
    }
  }

  // Where it grows from while that is worked out from values; null for a plain point.
  private OverlayVariable _growth;
  private OverlayValueMask _growthMask;

  /// <summary>
  /// The grow point as the element keeps it: the variable it is worked out
  /// from, or one piece holding its plain point.
  /// </summary>
  public OverlayVariable GrowFromVariable =>
    _growth != null
      ? _growth.Clone()
      : new OverlayVariable(OverlayPiece.PointPiece(Settings?.GrowFrom ?? OverlayGrowth.Auto));

  /// <summary>
  /// Where it grows from is <paramref name="variable"/> from now on: a plain
  /// point is kept as such; anything else is worked out with
  /// <paramref name="values"/> now and each time one of its values changes.
  /// </summary>
  public void SetGrowFrom(OverlayVariable variable, IOverlayNumberSource values)
  {
    if (Settings == null)
      return;
    bool plain =
      variable == null || variable.IsEmpty || (variable.Count == 1 && variable[0].Kind == OverlayPieceKind.Point);
    Settings.GrowFromFormula = plain ? string.Empty : variable.Serialize();
    ReadGrowth();
    if (plain)
      SetGrowFrom(variable == null || variable.IsEmpty ? OverlayGrowth.Auto : variable[0].Point);
    else
      FollowGrowth(_growthMask, values);
  }

  // The saved grow point's variable, read when the settings arrive.
  private void ReadGrowth()
  {
    string formula = Settings?.GrowFromFormula;
    _growth = string.IsNullOrEmpty(formula) ? null : OverlayVariable.Parse(formula);
    if (_growth != null && _growth.IsEmpty)
      _growth = null;
    _growthMask = _growth == null ? OverlayValueMask.None : _growth.Mask;
  }

  /// <summary>
  /// A grow point worked out from values follows them: when one of
  /// <paramref name="changes"/> is its, the point is worked out again, and
  /// the element stays where it is. A mask test while it is a plain point.
  /// </summary>
  protected void FollowGrowth(OverlayValueMask changes, IOverlayNumberSource values)
  {
    if (_growth == null || !changes.Overlaps(_growthMask))
      return;
    if (_growth.TryPoint(values, out OverlayGrowth point))
      SetGrowFrom(point);
  }

  /// <summary>Changes the point the element grows from, leaving it where it is now.</summary>
  public void SetGrowFrom(OverlayGrowth growth)
  {
    if (Settings == null || Rect == null || Settings.GrowFrom == growth)
      return;
    Settings.GrowFrom = growth;
    _staged = false;
    // Saved again from where it is, measured to the new point. A converted
    // combo half waits for its first fit, which measures with the new point.
    if (!PendingFit)
      CommitLayout(false, initialize: true);
    ApplyPosition();
  }

  // ---- 이동 and 보이기 ----

  private readonly OverlayElementFields _fields = new();
  private bool _shown = true;

  // The move applied to the pose now, in canvas units (y up); the pose is placed again without it.
  private Vector2 _appliedMove;

  // Drawn in the overlay editor: an element 보이기 hides is faint there, not gone.
  private bool _faintWhenHidden;
  private CanvasGroup _fade;

  // A moving element tells the key viewer covers at most this often: they redraw and resend what it covers.
  private const float MoveCoverSeconds = .1f;
  private float _moveCoverAt = float.NegativeInfinity;
  private bool _moveCoverPending;

  /// <summary>How far 이동 moves it now, in 1080p pixels right and down.</summary>
  public Vector2 Move => new(_fields.MoveX, _fields.MoveY);

  /// <summary>Whether 보이기 draws it now; the overlay editor draws it faint otherwise.</summary>
  public bool Shown => _shown;

  /// <summary>What the values the element is worked out from read now: live, or examples in the overlay editor.</summary>
  protected virtual IOverlayNumberSource FieldValues => null;

  /// <summary>이동 → as the element keeps it: its variable, or one number.</summary>
  public OverlayVariable MoveXVariable => _fields.MoveXVariable;

  /// <summary>이동 ↓ as the element keeps it: its variable, or one number.</summary>
  public OverlayVariable MoveYVariable => _fields.MoveYVariable;

  /// <summary>보이기 as the element keeps it: its variable, or one true or false.</summary>
  public OverlayVariable VisibleVariable => _fields.VisibleVariable;

  /// <summary>잔상 as the element keeps it: its variable, or one number of seconds.</summary>
  public OverlayVariable AfterimageVariable => _fields.AfterimageVariable;

  /// <summary>잔상 is this from now on (seconds): a plain number is kept as such, anything else worked out with the values.</summary>
  public void SetAfterimage(OverlayVariable afterimage)
  {
    if (Settings == null)
      return;
    OverlayElementFields.StoreAfterimage(Settings, afterimage);
    ReadFields();
    FollowAfterimage();
  }

  // ---- 잔상 ----

  private OverlayAfterimage _afterimage;
  private UnityEngine.Canvas.WillRenderCanvases _drawAfterimage;
  private bool _afterimageHooked;

  /// <summary>What the element drew this frame, for its 잔상: its mesh, and what draws it. Null while it draws nothing.</summary>
  protected virtual Mesh DrawnMesh => null;

  protected virtual Material DrawnMaterial => null;

  protected virtual Texture DrawnTexture => null;

  // Copies are taken after the canvas is rebuilt, so the mesh and the place are this frame's.
  private void FollowAfterimage()
  {
    bool wanted = _fields.Afterimage > 0 || (_afterimage != null && _afterimage.Alive);
    if (wanted == _afterimageHooked || Rect == null)
      return;
    _drawAfterimage ??= DrawAfterimage;
    if (wanted)
      UnityEngine.Canvas.willRenderCanvases += _drawAfterimage;
    else
      UnityEngine.Canvas.willRenderCanvases -= _drawAfterimage;
    _afterimageHooked = wanted;
  }

  private void DrawAfterimage()
  {
    if (Rect == null)
    {
      FollowAfterimage();
      return;
    }
    if (_afterimage == null)
    {
      GameObject trail = new("Afterimage", typeof(RectTransform), typeof(CanvasRenderer));
      trail.layer = Rect.gameObject.layer;
      RectTransform rect = (RectTransform)trail.transform;
      rect.SetParent(Rect, false);
      rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
      rect.anchoredPosition = Vector2.zero;
      rect.sizeDelta = Vector2.zero;
      _afterimage = trail.AddComponent<OverlayAfterimage>();
    }
    double now = FieldValues != null && FieldValues.TryGetNumber(OverlayValueId.Clock, out double clock) ? clock : 0;
    float seconds = _fields.Afterimage;
    if (seconds > 0 && _shown && Rect.gameObject.activeInHierarchy)
      _afterimage.Take(DrawnMesh, Rect, now);
    _afterimage.Draw(now, seconds, DrawnMaterial, DrawnTexture);
    if (seconds <= 0 && !_afterimage.Alive)
      FollowAfterimage();
  }

  /// <summary>
  /// 이동 → and ↓ and 보이기 are these from now on: a plain number or true or
  /// false is kept as such; anything else is worked out now and each time
  /// one of its values changes.
  /// </summary>
  public void SetFields(OverlayVariable moveX, OverlayVariable moveY, OverlayVariable visible)
  {
    if (Settings == null)
      return;
    OverlayElementFields.Store(Settings, moveX, moveY, visible);
    ReadFields();
    ApplyMove();
    ApplyShown();
    _placementVersion++;
  }

  // The saved fields, read when the settings arrive, and what they give now.
  private void ReadFields()
  {
    _fields.Read(Settings, FieldValues);
    _shown = _fields.Shown;
    FollowAfterimage();
  }

  // What the fields give with the values read now; true when that differs from before.
  private bool WorkOutFields()
  {
    bool changed = _fields.WorkOut(FieldValues);
    _shown = _fields.Shown;
    FollowAfterimage();
    return changed;
  }

  /// <summary>
  /// Once a frame from the kind's refresh: when one of <paramref name="changes"/>
  /// is a value 이동 or 보이기 reads, they are worked out again and the element
  /// moves or shows or hides. A mask test while they are plain.
  /// </summary>
  protected void FollowFields(OverlayValueMask changes)
  {
    if (changes.Overlaps(_fields.Mask))
    {
      bool wasShown = _shown;
      Vector2 wasMove = Move;
      if (WorkOutFields())
      {
        if (wasMove != Move)
          ShiftMove();
        if (wasShown != _shown)
        {
          ApplyShown();
          _placementVersion++;
        }
      }
    }
    // A move the covers didn't hear of yet, once its time has come.
    if (_moveCoverPending && Time.unscaledTime - _moveCoverAt >= MoveCoverSeconds)
      TellCovers();
  }

  // The move in canvas units, y up: 1080p pixels scaled to the canvas the element is drawn on, as places are.
  private Vector2 MoveInCanvas()
  {
    if (Rect == null || (_fields.MoveX == 0 && _fields.MoveY == 0))
      return Vector2.zero;
    Rect viewport = Viewport;
    (float x, float y) = OverlayElementFields.InViewport(_fields.MoveX, _fields.MoveY, viewport.width, viewport.height);
    return new Vector2(x, y);
  }

  // The move applied now, in screen pixels from the top left.
  private Vector2 MoveOnScreen()
  {
    float scale = CanvasScale;
    return new Vector2(_appliedMove.x * scale, -_appliedMove.y * scale);
  }

  // <paramref name="drawn"/> (screen pixels from the top left) where it would be without 이동.
  private Rect Unmoved(Rect drawn)
  {
    Vector2 shift = MoveOnScreen();
    return new Rect(drawn.x - shift.x, drawn.y - shift.y, drawn.width, drawn.height);
  }

  // Puts the move on the pose just placed.
  private void ApplyMove()
  {
    if (Rect == null)
      return;
    Vector2 move = MoveInCanvas();
    Rect.anchoredPosition += move - _appliedMove;
    _appliedMove = move;
  }

  // A moved element slides by the difference only; the covers hear of it at most every so often.
  private void ShiftMove()
  {
    if (Rect == null || _applying)
      return;
    ApplyMove();
    if (Time.unscaledTime - _moveCoverAt >= MoveCoverSeconds)
      TellCovers();
    else
      _moveCoverPending = true;
  }

  private void TellCovers()
  {
    _moveCoverPending = false;
    _moveCoverAt = Time.unscaledTime;
    _placementVersion++;
  }

  // Shown, faint (hidden, in the overlay editor) or not drawn at all (hidden, in the game).
  private void ApplyShown()
  {
    if (Rect == null)
      return;
    float alpha = _shown ? 1 : _faintWhenHidden ? HiddenFaint : 0;
    if (_fade == null)
    {
      if (alpha >= 1)
        return;
      // Unity's missing component isn't null to ??: asked plainly.
      _fade = Rect.gameObject.GetComponent<CanvasGroup>();
      if (_fade == null)
        _fade = Rect.gameObject.AddComponent<CanvasGroup>();
    }
    if (!Mathf.Approximately(_fade.alpha, alpha))
      _fade.alpha = alpha;
  }

  /// <summary>How faint the overlay editor draws an element 보이기 hides.</summary>
  public const float HiddenFaint = .3f;

  /// <summary>Scales about the pose's pivot, then moves the content to <paramref name="content"/>.</summary>
  internal void PlaceContent(Rect content, float scale)
  {
    Rect.localScale = new Vector3(scale, scale, 1);
    Rect current = AnchorBounds;
    Rect.position += new Vector3(content.center.x - current.center.x, current.center.y - content.center.y, 0);
    _placementVersion++;
  }

  private static void StorePosition(OverlayLayoutSettings settings, AnchoredLayoutPosition position)
  {
    settings.Customized = true;
    settings.LayoutVersion = OverlayLayoutPosition.CurrentVersion;
    settings.Anchor = position.Anchor;
    settings.OffsetX = position.OffsetX;
    settings.OffsetY = position.OffsetY;
  }

  protected void MoveCenter(Vector2 center)
  {
    Rect bounds = Bounds;
    Rect.position += new Vector3(center.x - bounds.center.x, bounds.center.y - center.y, 0f);
    _placementVersion++;
  }

  // Shrinks an element too large to keep a tenth of it inside the viewport.
  private void FitVisibleSize(Rect bounds, float viewportWidth, float viewportHeight)
  {
    if (bounds.width <= 0 || bounds.height <= 0 || viewportWidth <= 0 || viewportHeight <= 0)
      return;
    float visible = OverlayLayoutGeometry.MinimumVisibleFraction;
    float fit = Mathf.Min(
      1,
      Mathf.Min(viewportWidth / (bounds.width * visible), viewportHeight / (bounds.height * visible))
    );
    Rect.localScale *= fit;
  }

  // Moves the anchor to a point of the viewport, origin at the bottom left as
  // Unity's anchors are, without moving the element. Poses use point anchors.
  private void PinTo(Vector2 anchor)
  {
    if (Rect.anchorMin != Rect.anchorMax || Rect.anchorMin == anchor)
      return;
    Vector2 position = Rect.anchoredPosition + Vector2.Scale(Rect.anchorMin - anchor, Viewport.size);
    Rect.anchorMin = anchor;
    Rect.anchorMax = anchor;
    Rect.anchoredPosition = position;
  }

  private static float ValidScale(float scale, bool anchored) =>
    OverlayLayoutGeometry.Finite(scale) && scale > 0 ? (anchored ? scale : Mathf.Clamp(scale, 0.2f, 5f)) : 1f;

  // New content geometry follows an anchored element, except while a gesture
  // owns its placement.
  protected void ContentSizeChanged()
  {
    if (!_applying && !_staged && Settings != null && OverlayLayoutPosition.IsAnchored(Settings) && !PendingFit)
      ApplyPosition();
    _placementVersion++;
    ContentChanged?.Invoke(this);
  }

  internal event Action<OverlayElementTarget> ContentChanged;

  protected static void SetPose(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
  {
    if (rect.anchorMin != anchor)
      rect.anchorMin = anchor;
    if (rect.anchorMax != anchor)
      rect.anchorMax = anchor;
    if (rect.pivot != pivot)
      rect.pivot = pivot;
    if (rect.sizeDelta != size)
      rect.sizeDelta = size;
    if (rect.anchoredPosition != position)
      rect.anchoredPosition = position;
  }

  private static bool Same(Rect a, Rect b) =>
    Mathf.Abs(a.x - b.x) < .001f
    && Mathf.Abs(a.y - b.y) < .001f
    && Mathf.Abs(a.width - b.width) < .001f
    && Mathf.Abs(a.height - b.height) < .001f;

  /// <summary>
  /// A still copy of what the element draws now, under <paramref name="parent"/>,
  /// for a picture of it such as a layer card: only what draws is kept, and
  /// nothing in it takes the pointer. Null when it draws nothing.
  /// <paramref name="screen"/> is where the element is drawn, in screen pixels
  /// from the bottom left.
  /// </summary>
  public RectTransform Snapshot(Transform parent, out Rect screen)
  {
    screen = default;
    if (Rect == null || !Rect.gameObject.activeInHierarchy || !Enabled)
      return null;
    Rect.GetWorldCorners(_corners);
    screen = UnityEngine.Rect.MinMaxRect(_corners[0].x, _corners[0].y, _corners[2].x, _corners[2].y);
    if (screen.width <= 0 || screen.height <= 0)
      return null;
    GameObject copy = UnityEngine.Object.Instantiate(Rect.gameObject, parent, false);
    copy.name = "Snapshot: " + Id;
    CopyDrawing(Rect.gameObject, copy);
    foreach (MonoBehaviour behaviour in copy.GetComponentsInChildren<MonoBehaviour>(true))
    {
      if (behaviour is UnityEngine.UI.Graphic graphic)
        graphic.raycastTarget = false;
      else if (behaviour is not UnityEngine.UI.RectMask2D and not UnityEngine.UI.Mask)
        UiFactory.Destroy(behaviour);
    }
    return (RectTransform)copy.transform;
  }

  // A copied object keeps what its graphics hold themselves, as text does,
  // but not the shapes given to shape graphics in code: those are handed over.
  private static void CopyDrawing(GameObject original, GameObject copy)
  {
    Shape.ShapeGraphic[] from = original.GetComponentsInChildren<Shape.ShapeGraphic>(true),
      to = copy.GetComponentsInChildren<Shape.ShapeGraphic>(true);
    for (int i = 0; i < from.Length && i < to.Length; i++)
      to[i].CopyFrom(from[i]);
  }

  public virtual void Dispose()
  {
    if (_afterimageHooked && _drawAfterimage != null)
      UnityEngine.Canvas.willRenderCanvases -= _drawAfterimage;
    _afterimageHooked = false;
    if (Rect != null)
      UiFactory.Destroy(Rect.gameObject);
    Rect = null;
    _placementVersion++;
  }
}
