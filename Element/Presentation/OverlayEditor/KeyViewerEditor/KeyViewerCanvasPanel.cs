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
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>
/// The key viewer editor's canvas: the viewer drawn as it
/// plays, on a square grid that zooms and pans. Boxes are picked by clicking
/// (Cmd/Ctrl or Shift adds), by dragging an area over empty space, moved by
/// dragging and resized from the eight handles of the pick's one frame, several
/// at once; they snap to the grid and to other boxes, Shift keeping the axis or
/// the shape, Alt letting go of snapping. The arrows nudge, copy and paste land
/// 20 px further each time, Delete removes, [ and ] step through the drawing
/// order. The navigation card at the bottom left fits, zooms, switches the grid
/// and holds a small overview to click and drag. Keys pressed while it is open
/// light up and drop notes.
/// </summary>
internal sealed class KeyViewerCanvasPanel : IKeyViewerCanvas, IOverlayKeySubscriber, IOverlayKeyBindings
{
  public const float MinZoom = .3f;
  public const float MaxZoom = 4f;

  // A press becomes a drag past this many screen pixels; guides catch boxes within this many.
  private const float DragDistance = 5;
  private const float SnapDistance = 5;
  private const float Padding = 30;

  // Fit keeps this much clear around the viewer, and above the navigation card where it would run under it.
  private const float FitMargin = 24;
  private const float OverviewPadding = 6;

  /// <summary>The undo key the arrows share: presses within half a second are one step.</summary>
  public const string NudgeStep = "key viewer nudge";

  // Copied boxes stay for the next paste, in this viewer or another.
  private static KeyViewerClipboard s_clipboard;

  private readonly OverlayFonts _fonts;
  private readonly OverlayImages _images;
  private readonly OverlayKeyPump _pump;
  private readonly KeyViewerPreviewLive _live = new();
  private readonly List<LayoutBounds> _starts = new();
  private readonly List<LayoutBounds> _others = new();
  private readonly List<KeyViewerBox> _members = new();
  private readonly List<KeyViewerOverviewBox> _boxes = new();
  private readonly List<KeyViewerLayer> _order = new();
  private readonly List<int> _keys = new(),
    _stats = new(),
    _baseKeys = new(),
    _baseStats = new(),
    _scratch = new(),
    _scratchStats = new();

  private RectTransform _area,
    _viewport,
    _world,
    _marks,
    _overlay;
  private IKeyViewerEditorContext _context;
  private IKeyViewerEditorActions _actions;
  private KeyViewerGridGraphic _grid;
  private KeyViewerDrawing _drawing;
  private KeyViewerSelectionGraphic _selection;
  private KeyViewerNavigation _nav;
  private CanvasOutlineGraphic _marqueeOutline;
  private Image _marqueeFill,
    _guideX,
    _guideY;
  private CanvasSpacingGraphic _spacing;
  private CanvasCursors _cursors;
  private string _playShape;
  private KeyViewerNoteSettings _playNotes;
  private bool _testing;

  private Vector2 _pan;
  private float _zoom = 1;
  private bool _fitted;
  private int _keyCount,
    _statCount;
  private bool _dirty = true;

  private Mode _mode;
  private int _nativeFrame = -1;
  private LayoutHandle _handle;
  private Vector2 _pressMouse,
    _panStart;
  private LayoutBounds _from;
  private KeyViewerBox _dragBox;
  private Rect _lastMarquee;
  private Rect _content;
  private bool _hasContent;
  private KeyViewerOverviewMap _overviewMap;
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
    Overview,
  }

  /// <summary>The time keys are pressed at and the viewer plays to.</summary>
  public Func<double> Clock { get; set; }

  public Element.Application.KeyViewer.IKeyViewerAxes Axes { get; set; }
  public Shader RainShader { get; set; }

  /// <summary>The viewer's play: keys pressed while the editor is open.</summary>
  public KeyViewerPlay Play => _live.Play;

  /// <summary>The drawn viewer.</summary>
  public KeyViewerDrawing Drawing => _drawing;

  /// <summary>Snapping to the grid; on by default.</summary>
  public bool GridOn { get; private set; } = true;

  public float Zoom => _zoom;

  /// <summary>Whether the viewer is being tried out: keys play it, and nothing can be picked or edited.</summary>
  public bool Testing => _testing;

  internal bool WheelPlaysKnob { get; private set; }

  /// <summary>The navigation card: fit, zoom, grid and the overview.</summary>
  public KeyViewerNavigation Navigation => _nav;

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

  /// <summary>Cmd/Ctrl or Shift held for a click, for the checks.</summary>
  public bool AddOverride { get; set; }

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
    // ElementNote's faint line, at full strength; the fine lines fade from it.
    _grid.color = new Color(1, 1, 1, .06f);
    _world = ui.Rect("World", _viewport, 0, 0, 0, 0);
    _drawing = new KeyViewerDrawing(_world, _fonts, _images, RainShader) { PreviewGraphs = !_testing };
    _marks = ui.Rect("Marks", _world, 0, 0, 0, 0);
    _guideX = ui.Panel("Vertical guide", _marks, 0, 0, 1, 1, UiPalette.SoftAccent, false);
    _guideY = ui.Panel("Horizontal guide", _marks, 0, 0, 1, 1, UiPalette.SoftAccent, false);
    _spacing = ui.Rect("Equal spacing", _marks, 0, 0, 0, 0).gameObject.AddComponent<CanvasSpacingGraphic>();
    _spacing.raycastTarget = false;

    // What the pointer works with is drawn over the viewer, in the area's own units: the area drawn while
    // it is dragged, then the pick's frame and handles last of all, and the navigation card over those.
    _overlay = ui.Rect("Viewer canvas marks", area, 0, 0, area.rect.width, area.rect.height);
    UiFactory.Stretch(_overlay, 0, 0, 0, 0);
    _overlay.gameObject.AddComponent<RectMask2D>();
    _marqueeFill = ui.Panel("Selection area", _overlay, 0, 0, 1, 1, Color.white, false);
    _marqueeOutline = Outline("Selection area outline", _marqueeFill.transform);
    UiFactory.Stretch(_marqueeOutline.rectTransform, 0, 0, 0, 0);
    _marqueeOutline.SetHandles(false);
    _marqueeOutline.SetScale(.6f);
    _marqueeFill.gameObject.SetActive(false);
    RectTransform selection = ui.Rect("Selection", _overlay, 0, 0, 1, 1);
    UiFactory.Stretch(selection, 0, 0, 0, 0);
    _selection = selection.gameObject.AddComponent<KeyViewerSelectionGraphic>();
    _selection.raycastTarget = false;
    _cursors = new CanvasCursors();
    _nav = new KeyViewerNavigation();
    _nav.Build(
      ui,
      area,
      () => Fit(),
      () => ZoomAt(Center(), _zoom * 1.25f),
      () => ZoomAt(Center(), _zoom / 1.25f),
      () => ZoomAt(Center(), 1),
      ToggleGrid
    );
    UpdateNav();
    Refresh(true);
  }

  private void ToggleGrid()
  {
    GridOn = !GridOn;
    UpdateNav();
  }

  private void UpdateNav()
  {
    if (_grid != null)
      _grid.gameObject.SetActive(GridOn);
    _nav?.Show(_zoom, GridOn);
  }

  public void Refresh(bool restored)
  {
    KeyViewerTab tab = _context?.Tab;
    if (tab == null || _drawing == null)
      return;
    if (restored)
      CancelGesture();
    KeyViewerOrder.Read(tab, _order);
    _drawing.Show(tab, _context.Notes, Padding);
    string shape = Shape(tab);
    if (restored || _playShape != shape || NotesChanged(tab))
    {
      // Keys, ghosts, bindings or how notes rain changed: the viewer plays again from nothing.
      _playShape = shape;
      ResetPlay();
    }
    if (!_fitted || restored || AdditionClipped(tab))
      Fit();
    _keyCount = tab.Keys.Count;
    _statCount = tab.Stats.Count;
    _dirty = true;
  }

  /// <summary>
  /// Tries the viewer out or goes back to editing it. Either way what was being
  /// dragged is let go and the viewer plays again from nothing; while testing no
  /// frame, handle, guide or area is drawn, and the pointer picks and edits
  /// nothing (it still pans and zooms), so only the viewer plays.
  /// </summary>
  public void SetTesting(bool active)
  {
    if (_testing == active)
      return;
    CancelGesture();
    _pump?.SetTest(this, active, Clock());
    _testing = active;
    WheelPlaysKnob =
      active
      && Axes != null
      && _context.Tab.Stats.Exists(stat =>
        !stat.Hidden && stat.Visual?.Kind == KeyViewerVisualKind.Knob && stat.Visual.AxisId == KeyViewerVisual.Wheel
      );
    if (_drawing != null)
    {
      _drawing.Axes = active ? Axes : null;
      _drawing.PreviewGraphs = !active;
      _drawing.Show(_context.Tab, _context.Notes, Padding);
    }
    _cursors?.Set(LayoutHandle.None);
    ResetPlay();
    _dirty = true;
  }

  // A play of its own, with nothing counted and nothing falling: the editor's, never the game's.
  private void ResetPlay()
  {
    KeyViewerTab tab = _context?.Tab;
    if (tab == null)
      return;
    KeyViewerNoteSettings notes = tab.NotesOr(_context.Notes);
    _playNotes = notes?.Clone();
    _drawing?.ResetHistory();
    _live.Play = new KeyViewerPlay(tab, _context.Notes);
    _live.ClearShown();
    // While testing, the keys this plays are the ones the overlay listens for.
    if (_testing)
      _pump?.BindingsChanged();
  }

  public void CollectBindings(ISet<string> target) => _live.Play?.CollectBindings(target);

  // The rain's settings (speed, length, delays) shape the notes a play makes, so a change starts it again.
  private bool NotesChanged(KeyViewerTab tab)
  {
    KeyViewerNoteSettings notes = tab.NotesOr(_context.Notes);
    return notes == null ? _playNotes != null : !notes.SameAs(_playNotes);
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
        .Append('/')
        .Append(key.Ghost.Note.Enabled)
        .Append(';');
    foreach (KeyViewerStat stat in tab.Stats)
      shape.Append(stat.Kind).Append('/').Append(stat.Visual?.Kind ?? KeyViewerVisualKind.Statistic).Append(';');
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
    // Keys only play the viewer while it is being tried; typing in the editor never lights a key.
    if (!_testing || _live.Play == null)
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
    if (tab == null || _testing || _mode is Mode.Move or Mode.Resize)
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
        _actions.Select(_keys, _stats);
        _actions.Edited(null);
        return;
      case KeyCode.A when command:
        // Every box you can see, keys and stat boxes together.
        _keys.Clear();
        _stats.Clear();
        for (int i = 0; i < tab.Keys.Count; i++)
          if (!tab.Keys[i].Hidden)
            _keys.Add(i);
        for (int i = 0; i < tab.Stats.Count; i++)
          if (!tab.Stats[i].Hidden)
            _stats.Add(i);
        _actions.Select(_keys, _stats);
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
    if (!KeyViewerOrder.Move(_context.Tab, _context.Keys, _context.Stats, forward, _keys, _stats))
      return;
    _actions.Select(_keys, _stats);
    _actions.Edited(null);
  }

  public bool Escape()
  {
    if (_mode != Mode.None)
    {
      CancelGesture();
      return true;
    }
    if (_testing || !Selected)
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
    bool overCard = _nav.Contains(mouse, _area.rect.height);
    bool inside = view.Contains(mouse) && !overCard;
    switch (_mode)
    {
      case Mode.None:
        // A press on the card is the card's: the canvas behind it never hears it.
        if (!OnCard(mouse, overCard))
          Idle(mouse, inside);
        break;
      case Mode.Overview:
        if (!Button(0))
        {
          _mode = Mode.None;
          _dirty = true;
        }
        else
          FollowOverview(mouse);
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
        {
          BeginDrag(Mode.Move);
          if (_mode == Mode.Move)
            Follow(mouse);
        }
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
    // AppKit has already moved the canvas for precise scrolling, including momentum.
    if (!MouseOverride.HasValue && !WheelPlaysKnob && _nativeFrame != Time.frameCount)
    {
      Vector2 scroll = Input.mouseScrollDelta;
      if (EditorKeys.CommandHeld)
      {
        if (scroll.y != 0)
          ZoomAt(mouse, _zoom * Mathf.Exp(scroll.y * .1f));
      }
      else if (scroll != Vector2.zero)
        SetPan(_pan + scroll * 24);
    }
    Vector2 world = ToWorld(mouse);
    // While testing there is nothing to pick or grab: the view only pans and zooms.
    LayoutHandle handle = HandleAt(mouse, out float angle);
    _cursors.Set(
      handle != LayoutHandle.None ? KeyViewerHandles.Cursor(handle, angle)
      : !_testing && Hit(world, out _, out _) ? LayoutHandle.Move
      : LayoutHandle.None
    );
    if (Button(2, true) || (!_testing && Button(0, true) && ButtonOverride == null && Input.GetKey(KeyCode.Space)))
    {
      _mode = Mode.Pan;
      _pressMouse = mouse;
      _panStart = _pan;
      return;
    }
    if (_testing || !Button(0, true))
      return;
    _pressMouse = mouse;
    _changed = false;
    _collapseKey = _collapseStat = -1;
    if (handle != LayoutHandle.None)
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
    // Empty space: an area selection, adding to what is picked (keys and stat boxes both) with a modifier.
    _baseKeys.Clear();
    _baseStats.Clear();
    if (adds)
    {
      _baseKeys.AddRange(_context.Keys);
      _baseStats.AddRange(_context.Stats);
    }
    _mode = Mode.Marquee;
  }

  private void Click()
  {
    if (_collapseKey >= 0 || _collapseStat >= 0)
      SelectOne(_collapseKey, _collapseStat);
  }

  private void BeginDrag(Mode mode)
  {
    KeyViewerTab tab = _context.Tab;
    if (!SelectionBox(out _dragBox))
    {
      _mode = Mode.None;
      return;
    }
    _from = mode == Mode.Resize ? _dragBox.Local : _dragBox.Bounds;
    KeyViewerLayoutEdit.Starts(tab, _context.Keys, _context.Stats, _starts);
    _others.Clear();
    for (int i = 0; i < tab.Keys.Count; i++)
      if (!tab.Keys[i].Hidden && !Contains(_context.Keys, i))
        _others.Add(KeyViewerBox.Of(tab.Keys[i]).Bounds);
    for (int i = 0; i < tab.Stats.Count; i++)
      if (!tab.Stats[i].Hidden && !Contains(_context.Stats, i))
        _others.Add(KeyViewerBox.Of(tab.Stats[i]).Bounds);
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
    {
      if (_dragBox.Angle != 0)
      {
        // The handles follow the box. Axis-aligned guides cannot snap its tilted edges.
        delta = _dragBox.LocalDelta(delta);
        tolerance = -1;
        grid = 0;
      }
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
      to = _dragBox.Resized(to);
    }
    KeyViewerLayoutEdit.Place(_context.Tab, _context.Keys, _context.Stats, _starts, _from, to);
    _changed |= to.X != _from.X || to.Y != _from.Y || to.Width != _from.Width || to.Height != _from.Height;
    if (_mode == Mode.Move)
      _drawing.Reposition();
    else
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

  // The area is drawn in the area's own units, so its outline is as thin at any zoom.
  private void Marquee(Vector2 mouse)
  {
    bool shown = _marqueeFill.gameObject.activeSelf;
    if ((mouse - _pressMouse).magnitude * PixelsPerUnit < DragDistance && !shown)
      return;
    Rect drawn = Area(_pressMouse, mouse);
    if (shown && drawn == _lastMarquee)
      return;
    _lastMarquee = drawn;
    Collect(Area(ToWorld(_pressMouse), ToWorld(mouse)));
    Color accent = UiPalette.SoftAccent;
    _marqueeFill.color = new Color(accent.r, accent.g, accent.b, .06f);
    _marqueeOutline.color = accent;
    SetRect((RectTransform)_marqueeFill.transform, drawn);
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

  // What the area touches, with what was picked before when adding: keys and
  // stat boxes alike, the hidden ones never.
  private void Collect(Rect area)
  {
    KeyViewerTab tab = _context.Tab;
    _keys.Clear();
    _stats.Clear();
    _keys.AddRange(_baseKeys);
    _stats.AddRange(_baseStats);
    for (int i = 0; i < tab.Keys.Count; i++)
      if (!tab.Keys[i].Hidden && KeyViewerBox.Of(tab.Keys[i]).Touches(area) && !_keys.Contains(i))
        _keys.Add(i);
    for (int i = 0; i < tab.Stats.Count; i++)
      if (!tab.Stats[i].Hidden && KeyViewerBox.Of(tab.Stats[i]).Touches(area) && !_stats.Contains(i))
        _stats.Add(i);
  }

  private void Select(List<int> keys, List<int> stats) => _actions.Select(keys, stats);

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

  // Cmd/Ctrl or Shift + click adds or takes away, a key and a stat box in the same pick.
  private void Toggle(int key, int stat)
  {
    _scratch.Clear();
    _scratchStats.Clear();
    _scratch.AddRange(_context.Keys);
    _scratchStats.AddRange(_context.Stats);
    List<int> list = key >= 0 ? _scratch : _scratchStats;
    int index = key >= 0 ? key : stat;
    if (!list.Remove(index))
      list.Add(index);
    _actions.Select(_scratch, _scratchStats);
  }

  // ---- Hits ----

  // Test the same front-to-back order as the layer list, including rotated boxes.
  private bool Hit(Vector2 world, out int key, out int stat)
  {
    key = stat = -1;
    KeyViewerTab tab = _context.Tab;
    for (int at = _order.Count - 1; at >= 0; at--)
    {
      var layer = _order[at];
      int i = layer.Index;
      if (layer.Stat)
      {
        if (tab.Stats[i].Hidden || !KeyViewerBox.Of(tab.Stats[i]).Contains(world))
          continue;
        stat = i;
      }
      else
      {
        if (tab.Keys[i].Hidden || !KeyViewerBox.Of(tab.Keys[i]).Contains(world))
          continue;
        key = i;
      }
      return true;
    }
    return false;
  }

  // A resize handle of the pick's frame under the point (area units).
  private LayoutHandle HandleAt(Vector2 mouse, out float angle)
  {
    angle = 0;
    if (!SelectionBox(out var box))
      return LayoutHandle.None;
    angle = box.Angle;
    var area = box.Project(_pan, _zoom);
    return KeyViewerHandles.HitTest(KeyViewerHandles.Frame(area.Rect), area.LocalPoint(mouse));
  }

  // A single selection turns with the item. A mixed group encloses every
  // visible corner in a common frame aligned with the canvas.
  private bool SelectionBox(out KeyViewerBox box)
  {
    box = default;
    if (_testing || _context?.Tab == null)
      return false;
    var keys = _context.Keys;
    var stats = _context.Stats;
    KeyViewerTab tab = _context.Tab;
    if (keys.Count + stats.Count == 1)
    {
      box = keys.Count == 1 ? KeyViewerBox.Of(tab.Keys[keys[0]]) : KeyViewerBox.Of(tab.Stats[stats[0]]);
      return true;
    }
    if (!KeyViewerLayoutEdit.BoundsOf(tab, keys, stats, out var bounds, includeRotation: true))
      return false;
    box = new KeyViewerBox(bounds, 0);
    return true;
  }

  /// <summary>The frame in the selection's local axes, measured in area units.</summary>
  public bool SelectionFrame(out Rect frame)
  {
    frame = default;
    if (!SelectionBox(out var box))
      return false;
    frame = KeyViewerHandles.Frame(box.Project(_pan, _zoom).Rect);
    return true;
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
    UpdateNav();

    // Keep the actual fill untouched. Only selected members receive corner marks.
    _members.Clear();
    if (!_testing)
    {
      foreach (int key in _context.Keys)
        if (key >= 0 && key < tab.Keys.Count)
          _members.Add(KeyViewerBox.Of(tab.Keys[key]).Project(_pan, _zoom));
      foreach (int stat in _context.Stats)
        if (stat >= 0 && stat < tab.Stats.Count)
          _members.Add(KeyViewerBox.Of(tab.Stats[stat]).Project(_pan, _zoom));
    }
    _selection.color = UiPalette.SoftAccent;
    if (_members.Count > 0 && SelectionFrame(out Rect frame))
      _selection.Show(_members, frame);
    else
      _selection.Hide();

    // Guides across the whole view while a drag snaps.
    float scale = 1 / _zoom;
    bool guides = !_testing;
    Rect seen = Area(ToWorld(Vector2.zero), ToWorld(new Vector2(_area.rect.width, _area.rect.height)));
    Line(_guideX, guides && !float.IsNaN(_guideAtX), new Rect(_guideAtX - scale * .5f, seen.yMin, scale, seen.height));
    Line(_guideY, guides && !float.IsNaN(_guideAtY), new Rect(seen.xMin, _guideAtY - scale * .5f, seen.width, scale));
    _spacing.color = UiPalette.SoftAccent;
    _spacing.SetGuides(guides ? _spacingX : default, guides ? _spacingY : default, scale);

    GatherBoxes();
    KeyViewerOverviewMap map = _mode == Mode.Overview ? _overviewMap : OverviewMap();
    _nav.ShowOverview(map, _boxes, ViewWorld());
  }

  private static void Line(Image line, bool shown, Rect place)
  {
    if (line.gameObject.activeSelf != shown)
      line.gameObject.SetActive(shown);
    if (shown)
      SetRect(line.rectTransform, place);
  }

  private CanvasOutlineGraphic Outline(string name, Transform parent)
  {
    RectTransform rect = _context.Frame.Ui.Rect(name, parent, 0, 0, 1, 1);
    CanvasOutlineGraphic outline = rect.gameObject.AddComponent<CanvasOutlineGraphic>();
    outline.raycastTarget = false;
    return outline;
  }

  // ---- The overview ----

  // Every visible box in canvas units, picked ones marked, and the room they take together.
  private void GatherBoxes()
  {
    KeyViewerTab tab = _context.Tab;
    _boxes.Clear();
    _hasContent = false;
    foreach (var layer in _order)
    {
      int i = layer.Index;
      if (!layer.Stat && !tab.Keys[i].Hidden)
        AddBox(KeyViewerBox.Of(tab.Keys[i]).Bounds, !_testing && Contains(_context.Keys, i));
      else if (layer.Stat && !tab.Stats[i].Hidden)
        AddBox(KeyViewerBox.Of(tab.Stats[i]).Bounds, !_testing && Contains(_context.Stats, i));
    }
  }

  private void AddBox(LayoutBounds box, bool picked)
  {
    Rect rect = new(box.X, box.Y, box.Width, box.Height);
    _boxes.Add(new KeyViewerOverviewBox(rect, picked));
    _content = _hasContent
      ? Rect.MinMaxRect(
        Mathf.Min(_content.xMin, rect.xMin),
        Mathf.Min(_content.yMin, rect.yMin),
        Mathf.Max(_content.xMax, rect.xMax),
        Mathf.Max(_content.yMax, rect.yMax)
      )
      : rect;
    _hasContent = true;
  }

  private KeyViewerOverviewMap OverviewMap() =>
    KeyViewerOverviewMap.Fit(_content, _hasContent, ViewWorld(), _nav.OverviewSize, OverviewPadding);

  /// <summary>The part of the canvas the view shows now, in canvas units.</summary>
  public Rect ViewWorld() => Area(ToWorld(Vector2.zero), ToWorld(new Vector2(_area.rect.width, _area.rect.height)));

  // A press on the card: on the overview it takes the view (it centers where pressed, then follows the
  // hand); anywhere else on the card nothing reaches the canvas.
  private bool OnCard(Vector2 mouse, bool overCard)
  {
    if (!overCard)
      return false;
    float height = _area.rect.height;
    if (!_nav.OverviewContains(mouse, height))
    {
      _cursors.Set(LayoutHandle.None);
      return true;
    }
    _cursors.Grab();
    if (!Button(0, true))
      return true;
    GatherBoxes();
    _overviewMap = OverviewMap();
    if (!_overviewMap.Valid)
      return true;
    _mode = Mode.Overview;
    FollowOverview(mouse);
    return true;
  }

  // The view's center goes where the pointer is on the overview. The map is the one the press started
  // with, so the overview doesn't rescale under the hand.
  private void FollowOverview(Vector2 mouse)
  {
    Rect rect = _nav.OverviewRect(_area.rect.height);
    Vector2 local = mouse - rect.position;
    local = new Vector2(Mathf.Clamp(local.x, 0, rect.width), Mathf.Clamp(local.y, 0, rect.height));
    Vector2 center = _overviewMap.ToWorld(local);
    SetPan(Center() - center * _zoom);
  }

  // ---- The view ----

  public Vector2 PlaceNew(float width, float height)
  {
    Rect card = _nav.Card(_area.rect.height);
    Rect covered = Area(ToWorld(card.min), ToWorld(card.max));
    return KeyViewerPlacement.Find(_context.Tab, ViewWorld(), covered, width, height, GridOn ? KeyViewerSnap.Grid : 1);
  }

  // A paste can land outside the visible area. Previously panned-out boxes
  // should not reset the user's zoom when the new ones are already in view.
  private bool AdditionClipped(KeyViewerTab tab)
  {
    for (int i = _keyCount; i < tab.Keys.Count; i++)
      if (tab.Keys[i] is { Hidden: false } key && Clipped(KeyViewerBox.Of(key).Bounds))
        return true;
    for (int i = _statCount; i < tab.Stats.Count; i++)
      if (tab.Stats[i] is { Hidden: false } box && Clipped(KeyViewerBox.Of(box).Bounds))
        return true;
    return false;
  }

  private bool Clipped(LayoutBounds box)
  {
    Rect view = _area.rect;
    Rect shown = new(ToArea(new Vector2(box.X, box.Y)), new Vector2(box.Width, box.Height) * _zoom);
    return shown.xMin < 0
      || shown.yMin < 0
      || shown.xMax > view.width
      || shown.yMax > view.height
      || shown.Overlaps(_nav.Card(view.height));
  }

  private void Fit()
  {
    _fitted = true;
    Rect view = _area.rect;
    Vector2 size = _drawing.Size;
    Vector2 origin = _drawing.Tracks.Bounds.Origin;
    FitInto(new Rect(0, 0, view.width, view.height), origin, size);
    // A viewer wide enough to run under the navigation card stays above it instead.
    Rect card = _nav.Card(view.height);
    card = new Rect(card.x - FitMargin, card.y - FitMargin, card.width + FitMargin * 2, card.height + FitMargin * 2);
    Rect shown = new(_pan + origin * _zoom, size * _zoom);
    if (shown.Overlaps(card))
      FitInto(new Rect(0, 0, view.width, Mathf.Max(card.yMin, 64)), origin, size);
    _dirty = true;
  }

  private void FitInto(Rect room, Vector2 origin, Vector2 size)
  {
    float zoom = Mathf.Min(
      1,
      (room.width - FitMargin * 2) / Mathf.Max(1, size.x),
      (room.height - FitMargin * 2) / Mathf.Max(1, size.y)
    );
    _zoom = Mathf.Clamp(zoom, MinZoom, MaxZoom);
    _pan = room.center - (origin + size * .5f) * _zoom;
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

  // AppKit coordinates are relative to the whole window, with y pointing up.
  // The canvas sits below the header, to the right of the layer list, with y pointing down.
  private Vector2 GesturePoint(Vector2 p) =>
    new(
      p.x * _context.Frame.Width - _area.anchoredPosition.x,
      (1 - p.y) * _context.Frame.Height + _area.anchoredPosition.y
    );

  private bool CanNavigate => _mode == Mode.None && _context.CanNavigate;

  public bool Accepts(Vector2 normalizedPosition)
  {
    if (!CanNavigate)
      return false;
    Vector2 at = GesturePoint(normalizedPosition);
    Rect view = _area.rect;
    return new Rect(0, 0, view.width, view.height).Contains(at) && !_nav.Contains(at, view.height);
  }

  public void SuppressWheel() => _nativeFrame = Time.frameCount;

  public void Scroll(Vector2 normalizedDelta)
  {
    if (CanNavigate && !WheelPlaysKnob)
      SetPan(_pan + new Vector2(normalizedDelta.x * _context.Frame.Width, -normalizedDelta.y * _context.Frame.Height));
  }

  public void Magnify(float delta, Vector2 normalizedPosition)
  {
    if (CanNavigate && delta != 0 && delta > -1 && !float.IsInfinity(delta))
      ZoomAt(GesturePoint(normalizedPosition), _zoom * (1 + delta));
  }

  // A rotation gesture must never rotate the selected keys.
  void ITrackpadViewport.Rotate(float degrees) { }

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

  private bool Button(int button, bool down = false) =>
    ButtonOverride != null ? ButtonOverride(button + (down ? 10 : 0))
    : down ? Input.GetMouseButtonDown(button)
    : Input.GetMouseButton(button);

  private bool Shift => ShiftOverride || (ButtonOverride == null && EditorKeys.ShiftHeld);

  private bool Alt => ButtonOverride == null && EditorKeys.AltHeld;

  private bool Adds => AddOverride || (ButtonOverride == null && (EditorKeys.CommandHeld || EditorKeys.ShiftHeld));

  // ---- Small helpers ----

  private static void SetRect(RectTransform rect, Rect world)
  {
    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
    rect.anchoredPosition = new Vector2(world.x, -world.y);
    rect.sizeDelta = world.size;
  }

  private static Rect Area(Vector2 a, Vector2 b) =>
    Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));

  private static bool Contains(IReadOnlyList<int> list, int value)
  {
    for (int i = 0; i < list.Count; i++)
      if (list[i] == value)
        return true;
    return false;
  }

  public void Dispose()
  {
    if (_testing)
      _pump?.SetTest(this, false, Clock());
    _testing = false;
    _cursors?.Dispose();
    _drawing?.Dispose();
    if (_viewport != null)
      UiFactory.Destroy(_viewport.gameObject);
    if (_overlay != null)
      UiFactory.Destroy(_overlay.gameObject);
    _nav?.Dispose();
    _drawing = null;
    _viewport = null;
    _overlay = null;
    _nav = null;
  }
}
