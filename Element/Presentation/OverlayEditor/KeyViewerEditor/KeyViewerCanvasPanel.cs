using System;
using System.Collections.Generic;
using Element.Application.Input;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Images;
using Element.Presentation.Overlay.KeyViewer;
using Element.Presentation.OverlayEditor.Canvas;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>
/// The key viewer editor's canvas, as ElementNote's: the viewer drawn as it
/// plays, on a dot grid that zooms and pans. Boxes are picked by clicking
/// (Cmd/Ctrl or Shift adds), by dragging an area over empty space, moved by
/// dragging and resized from their outline's handles, several at once; they
/// snap to the grid and to other boxes, Shift keeping the axis or the shape,
/// Alt letting go of snapping. The arrows nudge, copy and paste land 20 px
/// further each time, Delete removes, [ and ] step through the drawing order.
/// Keys pressed while it is open light up and drop notes.
/// </summary>
internal sealed class KeyViewerCanvasPanel : IKeyViewerCanvas, IOverlayKeySubscriber
{
  public const float MinZoom = .3f;
  public const float MaxZoom = 4f;

  // A press becomes a drag past this many screen pixels; guides catch boxes within this many.
  private const float DragDistance = 5;
  private const float SnapDistance = 5;
  private const float HandleReach = 7;
  private const float Padding = 30;

  /// <summary>The undo key the arrows share: presses within half a second are one step.</summary>
  public const string NudgeStep = "key viewer nudge";
  private const float BarHeight = 28;

  // Copied boxes stay for the next paste, in this viewer or another.
  private static KeyViewerClipboard s_clipboard;

  private readonly OverlayFonts _fonts;
  private readonly OverlayImages _images;
  private readonly OverlayKeyPump _pump;
  private readonly KeyViewerPreviewLive _live = new();
  private readonly List<LayoutBounds> _starts = new();
  private readonly List<LayoutBounds> _others = new();
  private readonly List<int> _keys = new(),
    _stats = new(),
    _base = new(),
    _scratch = new(),
    _scratchStats = new();
  private readonly List<CanvasOutlineGraphic> _outlines = new();

  private RectTransform _area,
    _viewport,
    _world,
    _marks,
    _bar;
  private IKeyViewerEditorContext _context;
  private IKeyViewerEditorActions _actions;
  private KeyViewerGridGraphic _grid;
  private KeyViewerDrawing _drawing;
  private CanvasOutlineGraphic _groupOutline,
    _marqueeOutline;
  private Image _marqueeFill,
    _guideX,
    _guideY;
  private CanvasSpacingGraphic _spacing;
  private CanvasCursors _cursors;
  private TextMeshProUGUI _zoomLabel;
  private Button _gridButton;
  private string _playShape;

  private Vector2 _pan;
  private float _zoom = 1;
  private bool _fitted;
  private bool _dirty = true;

  private Mode _mode;
  private LayoutHandle _handle;
  private Vector2 _pressMouse,
    _panStart;
  private LayoutBounds _from;
  private bool _changed;
  private int _collapseKey = -1,
    _collapseStat = -1;
  private float _guideAtX = float.NaN,
    _guideAtY = float.NaN;
  private LayoutSpacingGuide _spacingX,
    _spacingY;

  public KeyViewerCanvasPanel(OverlayFonts fonts, OverlayImages images, OverlayKeyPump keys, Func<double> clock)
  {
    _fonts = fonts;
    _images = images;
    _pump = keys;
    Clock = clock ?? (() => Time.unscaledTimeAsDouble);
  }

  private enum Mode
  {
    None,
    Pending,
    Move,
    Resize,
    Marquee,
    Pan,
  }

  /// <summary>The time keys are pressed at and the viewer plays to.</summary>
  public Func<double> Clock { get; set; }

  /// <summary>The viewer's play: keys pressed while the editor is open.</summary>
  public KeyViewerPlay Play => _live.Play;

  /// <summary>The drawn viewer.</summary>
  public KeyViewerDrawing Drawing => _drawing;

  /// <summary>Snapping to the grid; on as in ElementNote.</summary>
  public bool GridOn { get; private set; } = true;

  public float Zoom => _zoom;

  /// <summary>Where the canvas's origin sits in the area, from its top left, y down.</summary>
  public Vector2 Pan => _pan;

  /// <summary>
  /// A mouse position (area units, from the top left, y down) for the checks,
  /// which have no mouse; null follows the real one.
  /// </summary>
  public Vector2? MouseOverride { get; set; }

  /// <summary>Buttons and modifiers for the checks; null reads the real ones.</summary>
  public Func<int, bool> ButtonOverride { get; set; }

  public bool ShiftOverride { get; set; }

  public void Build(RectTransform area, IKeyViewerEditorContext context, IKeyViewerEditorActions actions)
  {
    _area = area;
    _context = context;
    _actions = actions;
    UiFactory ui = context.Frame.Ui;
    _viewport = ui.Rect("Viewer canvas view", area, 0, 0, area.rect.width, area.rect.height);
    UiFactory.Stretch(_viewport, 0, 0, 0, 0);
    _viewport.gameObject.AddComponent<RectMask2D>();
    _grid = ui.Rect("Grid", _viewport, 0, 0, 10, 10).gameObject.AddComponent<KeyViewerGridGraphic>();
    _grid.raycastTarget = false;
    UiFactory.Stretch(_grid.rectTransform, 0, 0, 0, 0);
    _grid.color = new Color(1, 1, 1, .08f);
    _world = ui.Rect("World", _viewport, 0, 0, 0, 0);
    _drawing = new KeyViewerDrawing(_world, _fonts, _images);
    _marks = ui.Rect("Marks", _world, 0, 0, 0, 0);
    _guideX = ui.Panel("Vertical guide", _marks, 0, 0, 1, 1, UiPalette.SoftAccent, false);
    _guideY = ui.Panel("Horizontal guide", _marks, 0, 0, 1, 1, UiPalette.SoftAccent, false);
    _spacing = ui.Rect("Equal spacing", _marks, 0, 0, 0, 0).gameObject.AddComponent<CanvasSpacingGraphic>();
    _spacing.raycastTarget = false;
    _groupOutline = Outline("Selection");
    _marqueeFill = ui.Panel("Selection area", _marks, 0, 0, 1, 1, Color.white, false);
    _marqueeOutline = Outline("Selection area outline");
    _marqueeOutline.transform.SetParent(_marqueeFill.transform, false);
    UiFactory.Stretch(_marqueeOutline.rectTransform, 0, 0, 0, 0);
    _marqueeOutline.SetHandles(false);
    _marqueeFill.gameObject.SetActive(false);
    _cursors = new CanvasCursors();
    BuildBar(ui);
    _pump?.Subscribe(this);
    Refresh(true);
  }

  // −, the zoom, +, and the grid's switch at the bottom left, as in mock-up A.
  private void BuildBar(UiFactory ui)
  {
    _bar = ui.Rect("Zoom", _area, 8, _area.rect.height - BarHeight - 8, 34 + 4 + 88 + 4 + 34 + 4 + 76, BarHeight);
    _bar.anchorMin = _bar.anchorMax = _bar.pivot = Vector2.zero;
    _bar.anchoredPosition = new Vector2(8, 8);
    ui.Button("−", _bar, 0, 0, 34, BarHeight, () => ZoomAt(Center(), _zoom / 1.25f));
    Button percent = ui.Button("100%", _bar, 38, 0, 88, BarHeight, () => ZoomAt(Center(), 1));
    _zoomLabel = percent.GetComponentInChildren<TextMeshProUGUI>();
    ui.Button("+", _bar, 130, 0, 34, BarHeight, () => ZoomAt(Center(), _zoom * 1.25f));
    _gridButton = ui.Button(L("격자", "Grid"), _bar, 168, 0, 76, BarHeight, ToggleGrid);
    UpdateBar();
  }

  private void ToggleGrid()
  {
    GridOn = !GridOn;
    UpdateBar();
  }

  private void UpdateBar()
  {
    if (_zoomLabel != null)
      _zoomLabel.text = Mathf.RoundToInt(_zoom * 100) + "%";
    if (_grid != null)
      _grid.gameObject.SetActive(GridOn);
    if (_gridButton != null)
      _gridButton.GetComponentInChildren<TextMeshProUGUI>().color = GridOn ? UiPalette.SoftAccent : UiPalette.Muted;
  }

  public void Refresh(bool restored)
  {
    KeyViewerTab tab = _context?.Tab;
    if (tab == null || _drawing == null)
      return;
    if (restored)
      CancelGesture();
    _drawing.Show(tab, _context.Notes, Padding);
    string shape = Shape(tab);
    if (restored || _playShape != shape)
    {
      // Keys, ghosts or bindings changed: the viewer plays again from nothing.
      _playShape = shape;
      _live.Play = new KeyViewerPlay(tab, _context.Notes);
      _live.ClearShown();
    }
    if (!_fitted || restored)
      Fit();
    _dirty = true;
  }

  // What a play depends on: the keys, their bindings and ghosts, the stats.
  private static string Shape(KeyViewerTab tab)
  {
    System.Text.StringBuilder shape = new();
    foreach (KeyViewerKey key in tab.Keys)
      shape
        .Append(key.Binding)
        .Append('/')
        .Append(key.Ghost.IsActiveFor(key.Binding) ? key.Ghost.Binding : "")
        .Append('/')
        .Append(key.Note.Enabled)
        .Append(';');
    foreach (KeyViewerStat stat in tab.Stats)
      shape.Append(stat.Kind).Append(';');
    return shape.ToString();
  }

  public void Tick()
  {
    if (_context?.Tab == null || _drawing == null)
      return;
    _live.Play?.Advance(Clock());
    Pointer();
    _drawing.Tick(_live);
    if (_dirty)
      Draw();
  }

  public void OnKey(in OverlayKeyEvent key)
  {
    if (_live.Play == null)
      return;
    if (key.Down)
      _live.Play.Press(key.Binding, key.Time);
    else
      _live.Play.Release(key.Binding, key.Time);
  }

  public void ShowPressed(int key, bool pressed) => _live.Show(key, pressed);

  // ---- Keys ----

  public void Key(Event key)
  {
    KeyViewerTab tab = _context?.Tab;
    if (tab == null || _mode is Mode.Move or Mode.Resize)
      return;
    bool command = EditorKeys.Command(key, EditorKeys.Mac);
    float step = key.shift ? KeyViewerSnap.Grid : 1;
    switch (key.keyCode)
    {
      case KeyCode.LeftArrow:
        Nudge(-step, 0);
        return;
      case KeyCode.RightArrow:
        Nudge(step, 0);
        return;
      case KeyCode.UpArrow:
        Nudge(0, -step);
        return;
      case KeyCode.DownArrow:
        Nudge(0, step);
        return;
      case KeyCode.Delete:
      case KeyCode.Backspace:
        if (!Selected)
          return;
        KeyViewerLayoutEdit.Delete(tab, _context.Keys, _context.Stats);
        _actions.Select();
        _actions.Edited(null);
        return;
      case KeyCode.LeftBracket:
      case KeyCode.RightBracket:
        Order(key.keyCode == KeyCode.RightBracket);
        return;
      case KeyCode.C when command:
        if (Selected)
          s_clipboard = KeyViewerLayoutEdit.Copy(tab, _context.Keys, _context.Stats);
        return;
      case KeyCode.V when command:
        if (s_clipboard == null || s_clipboard.Empty)
          return;
        KeyViewerLayoutEdit.Paste(tab, s_clipboard, _keys, _stats);
        _actions.Select(_keys.Count > 0 ? _keys : null, _keys.Count > 0 ? null : _stats);
        _actions.Edited(null);
        return;
      case KeyCode.A when command:
        _keys.Clear();
        for (int i = 0; i < tab.Keys.Count; i++)
          _keys.Add(i);
        _actions.Select(_keys);
        return;
    }
  }

  // Arrow presses within half a second of each other are one undo step.
  private void Nudge(float dx, float dy)
  {
    if (!Selected)
      return;
    KeyViewerLayoutEdit.Nudge(_context.Tab, _context.Keys, _context.Stats, dx, dy);
    _actions.Edited(NudgeStep);
  }

  private void Order(bool forward)
  {
    KeyViewerTab tab = _context.Tab;
    bool moved =
      _context.Keys.Count > 0
        ? KeyViewerLayoutEdit.Order(tab.Keys, _context.Keys, forward, _keys)
        : KeyViewerLayoutEdit.Order(tab.Stats, _context.Stats, forward, _stats);
    if (!moved)
      return;
    if (_context.Keys.Count > 0)
      _actions.Select(_keys);
    else
      _actions.Select(null, _stats);
    _actions.Edited(null);
  }

  public bool Escape()
  {
    if (_mode != Mode.None)
    {
      CancelGesture();
      return true;
    }
    if (!Selected)
      return false;
    _actions.Select();
    return true;
  }

  private bool Selected => _context.Keys.Count > 0 || _context.Stats.Count > 0;

  // ---- The pointer ----

  private void Pointer()
  {
    Vector2 mouse = Mouse();
    Rect view = new(0, 0, _area.rect.width, _area.rect.height);
    bool inside = view.Contains(mouse) && !OverBar(mouse);
    switch (_mode)
    {
      case Mode.None:
        Idle(mouse, inside);
        break;
      case Mode.Pan:
        if (!Button(0) && !Button(2))
          _mode = Mode.None;
        else
          SetPan(_panStart + (mouse - _pressMouse));
        break;
      case Mode.Pending:
        if (!Button(0))
        {
          Click();
          _mode = Mode.None;
        }
        else if ((mouse - _pressMouse).magnitude * PixelsPerUnit >= DragDistance)
          StartMove();
        break;
      case Mode.Move:
      case Mode.Resize:
        if (!Button(0))
          EndGesture();
        else
          Follow(mouse);
        break;
      case Mode.Marquee:
        if (!Button(0))
          EndMarquee(mouse);
        else
          Marquee(mouse);
        break;
    }
  }

  private void Idle(Vector2 mouse, bool inside)
  {
    if (!inside)
    {
      _cursors.Set(LayoutHandle.None);
      return;
    }
    Vector2 world = ToWorld(mouse);
    float scroll = MouseOverride.HasValue ? 0 : Input.mouseScrollDelta.y;
    if (scroll != 0)
    {
      if (EditorKeys.CommandHeld)
        ZoomAt(mouse, _zoom * Mathf.Exp(scroll * .1f));
      else
        SetPan(_pan + new Vector2(MouseOverride.HasValue ? 0 : Input.mouseScrollDelta.x, scroll) * 24);
    }
    LayoutHandle handle = HandleAt(world);
    _cursors.Set(
      handle is LayoutHandle.None or LayoutHandle.Move
        ? (Hit(world, out _, out _) ? LayoutHandle.Move : LayoutHandle.None)
        : handle
    );
    if (Button(2, true) || (Button(0, true) && ButtonOverride == null && Input.GetKey(KeyCode.Space)))
    {
      _mode = Mode.Pan;
      _pressMouse = mouse;
      _panStart = _pan;
      return;
    }
    if (!Button(0, true))
      return;
    _pressMouse = mouse;
    _changed = false;
    _collapseKey = _collapseStat = -1;
    if (handle is not LayoutHandle.None and not LayoutHandle.Move)
    {
      _handle = handle;
      BeginDrag(Mode.Resize);
      return;
    }
    bool adds = Adds;
    if (Hit(world, out int key, out int stat))
    {
      bool selected = key >= 0 ? Contains(_context.Keys, key) : Contains(_context.Stats, stat);
      if (adds)
      {
        Toggle(key, stat);
        return;
      }
      if (!selected)
        SelectOne(key, stat);
      else if (_context.Keys.Count + _context.Stats.Count > 1)
      {
        // A press that doesn't move picks it alone.
        _collapseKey = key;
        _collapseStat = stat;
      }
      _handle = LayoutHandle.Move;
      _mode = Mode.Pending;
      return;
    }
    // Empty space: an area selection, adding to what is picked with a modifier.
    _base.Clear();
    if (adds)
      _base.AddRange(_context.Keys.Count > 0 ? _context.Keys : _context.Stats);
    _mode = Mode.Marquee;
  }

  private void Click()
  {
    if (_collapseKey >= 0 || _collapseStat >= 0)
      SelectOne(_collapseKey, _collapseStat);
  }

  private void StartMove() => BeginDrag(Mode.Move);

  private void BeginDrag(Mode mode)
  {
    KeyViewerTab tab = _context.Tab;
    if (!KeyViewerLayoutEdit.BoundsOf(tab, _context.Keys, _context.Stats, out _from))
    {
      _mode = Mode.None;
      return;
    }
    KeyViewerLayoutEdit.Starts(tab, _context.Keys, _context.Stats, _starts);
    _others.Clear();
    for (int i = 0; i < tab.Keys.Count; i++)
      if (!tab.Keys[i].Hidden && !Contains(_context.Keys, i))
        _others.Add(KeyViewerLayoutEdit.BoundsOf(tab.Keys[i]));
    for (int i = 0; i < tab.Stats.Count; i++)
      if (!tab.Stats[i].Hidden && !Contains(_context.Stats, i))
        _others.Add(KeyViewerLayoutEdit.BoundsOf(tab.Stats[i]));
    _mode = mode;
  }

  private void Follow(Vector2 mouse)
  {
    Vector2 delta = (mouse - _pressMouse) / _zoom;
    bool free = Alt;
    float tolerance = free ? -1 : SnapDistance / (_zoom * PixelsPerUnit);
    float grid = GridOn && !free ? KeyViewerSnap.Grid : 0;
    LayoutBounds to;
    _spacingX = _spacingY = default;
    if (_mode == Mode.Move)
    {
      // Shift keeps the axis the drag went furthest along.
      if (Shift)
      {
        if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
          delta.y = 0;
        else
          delta.x = 0;
      }
      to = KeyViewerSnap.Move(
        new LayoutBounds(_from.X + delta.x, _from.Y + delta.y, _from.Width, _from.Height),
        _others,
        tolerance,
        grid,
        out _guideAtX,
        out _guideAtY,
        out _spacingX,
        out _spacingY
      );
    }
    else
      to = KeyViewerSnap.Resize(
        _from,
        _handle,
        delta.x,
        delta.y,
        Shift,
        _others,
        tolerance,
        grid,
        out _guideAtX,
        out _guideAtY,
        out _,
        out _
      );
    KeyViewerLayoutEdit.Place(_context.Tab, _context.Keys, _context.Stats, _starts, _from, to);
    _changed |= to.X != _from.X || to.Y != _from.Y || to.Width != _from.Width || to.Height != _from.Height;
    _drawing.Show(_context.Tab, _context.Notes, Padding);
    _dirty = true;
  }

  private void EndGesture()
  {
    _mode = Mode.None;
    _guideAtX = _guideAtY = float.NaN;
    _spacingX = _spacingY = default;
    _dirty = true;
    if (_changed)
      _actions.Edited(null);
  }

  // Esc or an undo in the middle of a drag puts the boxes back.
  private void CancelGesture()
  {
    if (_mode is Mode.Move or Mode.Resize && _context?.Tab != null && _starts.Count > 0)
    {
      KeyViewerLayoutEdit.Place(_context.Tab, _context.Keys, _context.Stats, _starts, _from, _from);
      _drawing.Show(_context.Tab, _context.Notes, Padding);
    }
    _mode = Mode.None;
    _guideAtX = _guideAtY = float.NaN;
    _spacingX = _spacingY = default;
    if (_marqueeFill != null)
      _marqueeFill.gameObject.SetActive(false);
    _dirty = true;
  }

  // ---- Area selection ----

  private void Marquee(Vector2 mouse)
  {
    if ((mouse - _pressMouse).magnitude * PixelsPerUnit < DragDistance && !_marqueeFill.gameObject.activeSelf)
      return;
    Rect area = Area(ToWorld(_pressMouse), ToWorld(mouse));
    Collect(area);
    Color accent = UiPalette.SoftAccent;
    _marqueeFill.color = new Color(accent.r, accent.g, accent.b, .06f);
    _marqueeOutline.color = accent;
    _marqueeOutline.SetScale(.6f / _zoom);
    SetRect((RectTransform)_marqueeFill.transform, area);
    _marqueeFill.gameObject.SetActive(true);
    Select(_keys, _stats);
  }

  private void EndMarquee(Vector2 mouse)
  {
    bool dragged = _marqueeFill.gameObject.activeSelf;
    _marqueeFill.gameObject.SetActive(false);
    _mode = Mode.None;
    if (!dragged)
    {
      // A plain click on empty space lets go of everything.
      if (!Adds)
        _actions.Select();
      return;
    }
    Collect(Area(ToWorld(_pressMouse), ToWorld(mouse)));
    Select(_keys, _stats);
  }

  // What the area touches, with what was picked before when adding: keys
  // first, stats only when no key is in it.
  private void Collect(Rect area)
  {
    KeyViewerTab tab = _context.Tab;
    _keys.Clear();
    _stats.Clear();
    bool baseStats = _context.Stats.Count > 0 && _base.Count > 0;
    if (!baseStats)
      _keys.AddRange(_base);
    for (int i = 0; i < tab.Keys.Count; i++)
      if (!tab.Keys[i].Hidden && Touches(area, KeyViewerLayoutEdit.BoundsOf(tab.Keys[i])) && !_keys.Contains(i))
        _keys.Add(i);
    if (_keys.Count > 0)
      return;
    if (baseStats)
      _stats.AddRange(_base);
    for (int i = 0; i < tab.Stats.Count; i++)
      if (!tab.Stats[i].Hidden && Touches(area, KeyViewerLayoutEdit.BoundsOf(tab.Stats[i])) && !_stats.Contains(i))
        _stats.Add(i);
  }

  private void Select(List<int> keys, List<int> stats)
  {
    if (keys.Count > 0)
      _actions.Select(keys);
    else if (stats.Count > 0)
      _actions.Select(null, stats);
    else
      _actions.Select();
  }

  private void SelectOne(int key, int stat)
  {
    _scratch.Clear();
    _scratchStats.Clear();
    if (key >= 0)
    {
      _scratch.Add(key);
      _actions.Select(_scratch);
    }
    else
    {
      _scratchStats.Add(stat);
      _actions.Select(null, _scratchStats);
    }
  }

  // Cmd/Ctrl or Shift + click adds or takes away; a key and a stat can't be picked together.
  private void Toggle(int key, int stat)
  {
    bool isKey = key >= 0;
    List<int> list = isKey ? _scratch : _scratchStats;
    list.Clear();
    if (isKey ? _context.Stats.Count == 0 : _context.Keys.Count == 0)
      list.AddRange(isKey ? _context.Keys : _context.Stats);
    int index = isKey ? key : stat;
    if (!list.Remove(index))
      list.Add(index);
    if (list.Count == 0)
      _actions.Select();
    else if (isKey)
      _actions.Select(list);
    else
      _actions.Select(null, list);
  }

  // ---- Hits ----

  // The box under a point, front first: stats are drawn after keys.
  private bool Hit(Vector2 world, out int key, out int stat)
  {
    key = stat = -1;
    KeyViewerTab tab = _context.Tab;
    for (int i = tab.Stats.Count - 1; i >= 0; i--)
      if (!tab.Stats[i].Hidden && Contains(KeyViewerLayoutEdit.BoundsOf(tab.Stats[i]), world))
      {
        stat = i;
        return true;
      }
    for (int i = tab.Keys.Count - 1; i >= 0; i--)
      if (!tab.Keys[i].Hidden && Contains(KeyViewerLayoutEdit.BoundsOf(tab.Keys[i]), world))
      {
        key = i;
        return true;
      }
    return false;
  }

  // A resize handle of the selection's outline under the point.
  private LayoutHandle HandleAt(Vector2 world)
  {
    if (
      _context.Tab == null
      || !KeyViewerLayoutEdit.BoundsOf(_context.Tab, _context.Keys, _context.Stats, out LayoutBounds bounds)
    )
      return LayoutHandle.None;
    return OverlayLayoutGeometry.HitTest(bounds, world.x, world.y, HandleReach / (_zoom * PixelsPerUnit));
  }

  // ---- Drawing the marks ----

  private void Draw()
  {
    _dirty = false;
    KeyViewerTab tab = _context.Tab;
    _world.anchoredPosition = new Vector2(_pan.x, -_pan.y);
    _world.localScale = new Vector3(_zoom, _zoom, 1);
    KeyViewerBounds bounds = _drawing.Tracks.Bounds;
    _drawing.Root.anchoredPosition = new Vector2(bounds.Origin.x, -bounds.Origin.y);
    _grid.SetView(_pan, _zoom, KeyViewerSnap.Grid);
    UpdateBar();

    // A dashed outline around each picked box; around several, one more with the handles.
    int count = _context.Keys.Count + _context.Stats.Count;
    while (_outlines.Count < count)
      _outlines.Add(Outline("Picked " + _outlines.Count));
    int used = 0;
    float scale = 1 / _zoom;
    foreach (int key in _context.Keys)
      Place(_outlines[used++], KeyViewerLayoutEdit.BoundsOf(tab.Keys[key]), count == 1, scale);
    foreach (int stat in _context.Stats)
      Place(_outlines[used++], KeyViewerLayoutEdit.BoundsOf(tab.Stats[stat]), count == 1, scale);
    for (int i = used; i < _outlines.Count; i++)
      _outlines[i].gameObject.SetActive(false);
    bool group = count > 1 && KeyViewerLayoutEdit.BoundsOf(tab, _context.Keys, _context.Stats, out LayoutBounds all);
    _groupOutline.gameObject.SetActive(group);
    if (group)
    {
      KeyViewerLayoutEdit.BoundsOf(tab, _context.Keys, _context.Stats, out all);
      Place(_groupOutline, all, true, scale);
      _groupOutline.color = UiPalette.SoftAccent;
    }

    // Guides across the whole view while a drag snaps.
    Rect seen = Area(ToWorld(Vector2.zero), ToWorld(new Vector2(_area.rect.width, _area.rect.height)));
    Line(_guideX, !float.IsNaN(_guideAtX), new Rect(_guideAtX - scale * .5f, seen.yMin, scale, seen.height));
    Line(_guideY, !float.IsNaN(_guideAtY), new Rect(seen.xMin, _guideAtY - scale * .5f, seen.width, scale));
    _spacing.color = UiPalette.SoftAccent;
    _spacing.SetGuides(_spacingX, _spacingY, scale);
  }

  private void Place(CanvasOutlineGraphic outline, LayoutBounds box, bool handles, float scale)
  {
    outline.gameObject.SetActive(true);
    outline.color = Color.white;
    outline.SetHandles(handles);
    outline.SetScale(scale);
    // The outline sits just outside the box, as the layout editor's does.
    float gap = 3 * scale;
    SetRect(outline.rectTransform, new Rect(box.X - gap, box.Y - gap, box.Width + gap * 2, box.Height + gap * 2));
  }

  private static void Line(Image line, bool shown, Rect place)
  {
    if (line.gameObject.activeSelf != shown)
      line.gameObject.SetActive(shown);
    if (shown)
      SetRect(line.rectTransform, place);
  }

  private CanvasOutlineGraphic Outline(string name)
  {
    RectTransform rect = _context.Frame.Ui.Rect(name, _marks, 0, 0, 1, 1);
    CanvasOutlineGraphic outline = rect.gameObject.AddComponent<CanvasOutlineGraphic>();
    outline.raycastTarget = false;
    outline.gameObject.SetActive(false);
    return outline;
  }

  // ---- The view ----

  private void Fit()
  {
    _fitted = true;
    Rect view = _area.rect;
    Vector2 size = _drawing.Size;
    float zoom = Mathf.Min(
      1,
      (view.width - 48) / Mathf.Max(1, size.x),
      (view.height - BarHeight - 48) / Mathf.Max(1, size.y)
    );
    _zoom = Mathf.Clamp(zoom, MinZoom, MaxZoom);
    Vector2 origin = _drawing.Tracks.Bounds.Origin;
    _pan = new Vector2(view.width, view.height - BarHeight) * .5f - (origin + size * .5f) * _zoom;
    _dirty = true;
  }

  /// <summary>Zooms to <paramref name="zoom"/> keeping the canvas point under <paramref name="at"/> where it is.</summary>
  public void ZoomAt(Vector2 at, float zoom)
  {
    zoom = Mathf.Clamp(zoom, MinZoom, MaxZoom);
    Vector2 world = ToWorld(at);
    _zoom = zoom;
    _pan = at - world * zoom;
    _dirty = true;
  }

  private void SetPan(Vector2 pan)
  {
    if (pan == _pan)
      return;
    _pan = pan;
    _dirty = true;
  }

  private Vector2 Center() => new(_area.rect.width * .5f, _area.rect.height * .5f);

  /// <summary>A point of the area (from its top left, y down) on the canvas.</summary>
  public Vector2 ToWorld(Vector2 area) => (area - _pan) / _zoom;

  /// <summary>A point of the canvas in the area (from its top left, y down).</summary>
  public Vector2 ToArea(Vector2 world) => _pan + world * _zoom;

  // Screen pixels per area unit, for distances the hand travels.
  private float PixelsPerUnit
  {
    get
    {
      UnityEngine.Canvas canvas = _area.GetComponentInParent<UnityEngine.Canvas>();
      UnityEngine.Canvas top = canvas != null ? canvas.rootCanvas : null;
      if (top == null)
        return 1;
      return Mathf.Max(.01f, _area.lossyScale.x / Mathf.Max(1e-6f, top.transform.lossyScale.x) * top.scaleFactor);
    }
  }

  private Vector2 Mouse()
  {
    if (MouseOverride.HasValue)
      return MouseOverride.Value;
    UnityEngine.Canvas canvas = _area.GetComponentInParent<UnityEngine.Canvas>();
    Camera camera =
      canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
        ? canvas.rootCanvas.worldCamera
        : null;
    RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, Input.mousePosition, camera, out Vector2 local);
    Rect rect = _area.rect;
    return new Vector2(local.x - rect.xMin, rect.yMax - local.y);
  }

  private bool OverBar(Vector2 mouse) =>
    _bar != null && mouse.x <= 8 + _bar.rect.width && mouse.y >= _area.rect.height - 8 - BarHeight;

  private bool Button(int button, bool down = false) =>
    ButtonOverride != null ? ButtonOverride(button + (down ? 10 : 0))
    : down ? Input.GetMouseButtonDown(button)
    : Input.GetMouseButton(button);

  private bool Shift => ShiftOverride || (ButtonOverride == null && EditorKeys.ShiftHeld);

  private bool Alt => ButtonOverride == null && EditorKeys.AltHeld;

  private bool Adds => ButtonOverride == null && (EditorKeys.CommandHeld || EditorKeys.ShiftHeld);

  // ---- Small helpers ----

  private static void SetRect(RectTransform rect, Rect world)
  {
    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
    rect.anchoredPosition = new Vector2(world.x, -world.y);
    rect.sizeDelta = world.size;
  }

  private static Rect Area(Vector2 a, Vector2 b) =>
    Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));

  private static bool Touches(Rect area, LayoutBounds box) =>
    box.X < area.xMax && box.Right > area.xMin && box.Y < area.yMax && box.Bottom > area.yMin;

  private static bool Contains(LayoutBounds box, Vector2 point) =>
    point.x >= box.X && point.x <= box.Right && point.y >= box.Y && point.y <= box.Bottom;

  private static bool Contains(IReadOnlyList<int> list, int value)
  {
    for (int i = 0; i < list.Count; i++)
      if (list[i] == value)
        return true;
    return false;
  }

  public void Dispose()
  {
    _pump?.Unsubscribe(this);
    _cursors?.Dispose();
    _drawing?.Dispose();
    if (_viewport != null)
      UiFactory.Destroy(_viewport.gameObject);
    if (_bar != null)
      UiFactory.Destroy(_bar.gameObject);
    _drawing = null;
    _viewport = null;
  }
}
