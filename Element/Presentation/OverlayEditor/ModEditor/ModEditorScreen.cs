using System;
using System.Collections.Generic;
using Element.Application.Input;
using Element.Application.Layout;
using Element.Application.Mods;
using Element.Configuration.Overlay;
using Element.Domain.Layout;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Mods;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Grow;
using Element.Presentation.OverlayEditor.Parts.Property;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Popovers;
using Element.Presentation.Ui.Theme;
using ElementKit;
using ElementUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;

namespace Element.Presentation.OverlayEditor.ModEditor;

/// <summary>
/// The editing screen for an element another mod draws. The mod lays out
/// the whole screen (<see cref="OverlayElement{TSettings}.Editor"/>) and
/// Element's parts go where it put them (<see cref="ModEditorParts"/>): the
/// live preview (<see cref="ModPreview"/>), property columns
/// (<see cref="ModEditorColumn"/>), the header, Grow from, undo. Element
/// keeps how editing works whatever the layout: the dim, Esc closing what is
/// open and then finishing, ⌘/Ctrl+Enter, ⌘/Ctrl+Z, each edit an undo step,
/// Cancel asking before it throws an edit away, Done saving, and a notice when
/// the mod fails. The preview keeps clear of a tool reaching over it.
/// </summary>
internal sealed class ModEditorScreen : IContentEditor, IModEditorSurface
{
  private const string Name = "Mod element editor";

  /// <summary>How many previews of other settings one screen draws (vm.Preview).</summary>
  private const int MostVariants = 8;

  /// <summary>A preview of other settings: its place, what makes its settings, and its own instance.</summary>
  private sealed class Variant
  {
    public RectTransform Place;
    public System.Func<string> Settings;
    public ModPreview Preview;
    public Rect Room;
    public string Data;
  }

  private readonly Transform _parent;
  private readonly TMP_FontAsset _font;
  private readonly Func<bool> _reduceMotion;
  private readonly Func<OverlayFonts> _fonts;
  private readonly ModFailureGuard _guard;
  private readonly ModPreview _preview;
  private readonly UndoStack<string> _history = new(100);
  private readonly PopoverStack _popovers = new();
  private readonly UnityEngine.Event _event = new();
  private readonly EditorGlide _space = new();
  private readonly Dictionary<RectTransform, ModEditorColumn> _columns = new();
  private readonly List<KeyValuePair<RectTransform, View>> _waitingColumns = new();
  private readonly List<Variant> _variants = new();
  private IEditorPolls _screenPolls;
  private EditorFramePanel _frame;
  private ScreenPanel _screen;
  private ScreenPanel _notice;
  private PropertyButtonViewModel _growButton;
  private GrowPopoverPanel _grow;
  private ModPickerContext _pickers;
  private ModHistoryViewModel _commands;
  private State<bool> _headerShown;
  private int _headers;
  private RectTransform _previewPlace;
  private bool _previewWaiting;
  private Rect _previewRoom;
  private ModOverlayElement _element;
  private ElementClass _type;
  private Action<bool> _closed;
  private string _opening;
  private string _working;
  private OverlayGrowth _growth;
  private OverlayGrowth _openingGrowth;
  private object _drag;

  /// <param name="report">Logs a mod's failure once per kind; see <see cref="ModElements.Failed"/>.</param>
  public ModEditorScreen(
    Transform parent,
    TMP_FontAsset font,
    Func<bool> reduceMotion,
    Func<OverlayFonts> fonts,
    Action<ElementClass, string, Exception> report
  )
  {
    _parent = parent;
    _font = font;
    _reduceMotion = reduceMotion;
    _fonts = fonts;
    _guard = new ModFailureGuard(report);
    _preview = new ModPreview(_guard);
  }

  public bool IsOpen => _frame != null;

  public void Raise() => _frame?.Root.transform.SetAsLastSibling();

  /// <summary>The screen the mod laid out, Element's parts in it; for checks.</summary>
  internal ScreenPanel Screen => _screen;

  /// <summary>The property columns the screen shows, in no set order; for checks.</summary>
  internal IEnumerable<ModEditorColumn> Columns => _columns.Values;

  /// <summary>The first property column the screen shows; null without one.</summary>
  internal ModEditorColumn Column
  {
    get
    {
      foreach (ModEditorColumn column in _columns.Values)
        return column;
      return null;
    }
  }

  bool IContentEditor.Open(IOverlayLayoutTarget target, Action<bool> closed) =>
    target is ModOverlayElement element && Open(element, closed);

  /// <summary>Opens <paramref name="element"/>; false when its mod can't draw it now or has no editing screen.</summary>
  public bool Open(ModOverlayElement element, Action<bool> closed)
  {
    Close(false, false);
    if (element?.Class == null || !element.Drawn || element.Settings == null || !element.Class.HasEditor)
      return false;
    _element = element;
    _type = element.Class;
    _guard.Type = _type;
    _closed = closed;
    _preview.ElementScale = Mathf.Max(.01f, element.EffectiveScale);
    _opening = element.Settings.Mod?.Data ?? string.Empty;
    _working = _opening;
    _growth = element.Settings.GrowFrom;
    _openingGrowth = _growth;
    _history.Clear();
    _guard.Clear();
    Build();
    return true;
  }

  private string TypeName => L(_type.Info.KoreanName, _type.Info.EnglishName);

  // ---- What Element's parts on the screen reach (IModEditorSurface) ----

  EditorFrameViewModel IModEditorSurface.Header => _frame.ViewModel;
  ModHistoryViewModel IModEditorSurface.Commands => _commands;
  PropertyButtonViewModel IModEditorSurface.Grow => _growButton;
  ModPickerContext IModEditorSurface.Pickers => _pickers;
  float IModEditorSurface.Width => _frame.Width;
  float IModEditorSurface.Height => _frame.Height;
  float IModEditorSurface.ContentLeft => _frame.ContentLeft;
  float IModEditorSurface.ContentWidth => _frame.ContentWidth;

  void IModEditorSurface.HeaderShown(bool shown)
  {
    _headers = Mathf.Max(0, _headers + (shown ? 1 : -1));
    _headerShown.Value = _headers > 0;
  }

  // The body is drawn once layout is done, outside the screen's own mounting.
  void IModEditorSurface.PreviewShown(RectTransform place)
  {
    if (_previewPlace != null && _previewPlace != place)
    {
      _guard.Failed("laying out its editing screen", new InvalidOperationException("A screen shows one Preview()."));
      return;
    }
    _previewPlace = place;
    _previewWaiting = true;
  }

  void IModEditorSurface.PreviewResized(RectTransform place, float width, float height)
  {
    if (place == _previewPlace)
      _previewRoom = new Rect(0, 0, width, height);
  }

  void IModEditorSurface.PreviewGone(RectTransform place)
  {
    if (place != _previewPlace)
      return;
    _preview.Detach();
    _previewPlace = null;
    _previewWaiting = false;
  }

  void IModEditorSurface.VariantShown(RectTransform place, System.Func<string> settings)
  {
    if (_variants.Count >= MostVariants)
    {
      _guard.Failed(
        "laying out its editing screen",
        new InvalidOperationException("A screen shows at most " + MostVariants + " vm.Preview(...) previews.")
      );
      return;
    }
    _variants.Add(new Variant { Place = place, Settings = settings });
  }

  void IModEditorSurface.VariantResized(RectTransform place, float width, float height)
  {
    foreach (Variant variant in _variants)
      if (variant.Place == place)
        variant.Room = new Rect(0, 0, width, height);
  }

  void IModEditorSurface.VariantGone(RectTransform place)
  {
    for (int i = _variants.Count - 1; i >= 0; i--)
      if (_variants[i].Place == place)
      {
        _variants[i].Preview?.TearDown();
        _variants.RemoveAt(i);
      }
  }

  void IModEditorSurface.InspectorShown(RectTransform place, View rows) =>
    _waitingColumns.Add(new KeyValuePair<RectTransform, View>(place, rows));

  void IModEditorSurface.InspectorResized(RectTransform place, float height)
  {
    if (_columns.TryGetValue(place, out ModEditorColumn column))
      column.Resize(height);
  }

  void IModEditorSurface.InspectorGone(RectTransform place)
  {
    _waitingColumns.RemoveAll(waiting => waiting.Key == place);
    if (!_columns.TryGetValue(place, out ModEditorColumn column))
      return;
    _columns.Remove(place);
    column.Dispose();
  }

  // ---- Building the screen ----

  private void Build()
  {
    TearDown();
    _frame = new EditorFramePanel(
      Name,
      _parent,
      _font,
      _reduceMotion,
      L(TypeName + " 편집", "Edit " + TypeName),
      () => Close(false, true),
      () => Close(true, true),
      noticesInDock: false,
      () => _working != _opening || _growth != _openingGrowth,
      header: false
    );
    _guard.Screen = _frame;
    _pickers = new ModPickerContext(_fonts, _reduceMotion()) { Edits = ViewEdited };
    _commands = new ModHistoryViewModel(Undo, Redo);
    _headerShown = new State<bool>(false);
    _headers = 0;
    _growButton = new PropertyButtonViewModel(
      "Grow from",
      L("기준점", "Grow from"),
      ToggleGrow,
      value: true,
      icon: UiIconKind.GrowFrom,
      under: UiPalette.Bar
    );
    // Element draws the parts of this screen.
    EditorParts.Host = new ModEditorParts(this);
    _space.Snap();
    _grow = new GrowPopoverPanel(_frame, PickGrowth);
    _popovers.Clear();
    _popovers.Add(_grow);
    _notice = MakeNotice();
    bool made = _preview.Create(_type, _working);
    // What the mod says from its screen shows in the header, or at the top without one.
    if (_preview.Instance != null)
      _preview.Instance.Noticed = (message, warning) => _frame?.ViewModel.Notice(message, warning);
    MountScreen(made);
    FitPreview();
  }

  /// <summary>
  /// The mod's screen, filling the editor; Element's own when the mod wrote
  /// none, failed laying it out, or couldn't be made, so the player can still
  /// leave as they came.
  /// </summary>
  private void MountScreen(bool fromMod)
  {
    View view = null;
    ViewModel model = null;
    if (fromMod)
      _guard.Run("laying out its editing screen", () => view = _preview.Instance.RunEditor(Korean, out model));
    if (view != null && Mount(view, model))
      return;
    Mount(EditorParts.StandardEditor(), null);
  }

  // A new panel each time: a screen that failed to mount leaves nothing behind. It goes with the model.
  private bool Mount(View view, ViewModel model)
  {
    ForgetPlaces();
    _screen?.Dispose();
    _screen = new ScreenPanel("Mod screen", _frame.Frame, Color.clear, keyboard: false);
    bool mounted = _guard.Run(
      "laying out its editing screen",
      () =>
        _screen.Mount(
          _frame.NewBackend(),
          view.Frame(width: _frame.Width, height: _frame.Height),
          model,
          _frame.Width
        )
    );
    if (!mounted || _screen.Host?.Root == null)
    {
      ForgetPlaces();
      return false;
    }
    _screenPolls = model as IEditorPolls;
    _screen.Host.Root.Edited += ViewEdited;
    _screen.Host.Root.Editing += dragging => _drag = dragging ? new object() : null;
    TakePlaces();
    return true;
  }

  // Columns and the previews laid out by a screen that is being replaced.
  private void ForgetPlaces()
  {
    _screenPolls = null;
    foreach (Variant variant in _variants)
      variant.Preview?.TearDown();
    _variants.Clear();
    foreach (ModEditorColumn column in _columns.Values)
      column.Dispose();
    _columns.Clear();
    _waitingColumns.Clear();
    _preview.Detach();
    _previewPlace = null;
    _previewWaiting = false;
  }

  /// <summary>Draws what parts laid out since the last frame: the preview's body, a column's rows.</summary>
  private void TakePlaces()
  {
    if (_previewWaiting && _previewPlace != null)
    {
      _previewWaiting = false;
      _preview.Attach(_previewPlace, _frame.Ui, _fonts?.Invoke());
    }
    foreach (Variant variant in _variants)
    {
      if (variant.Preview != null || variant.Place == null)
        continue;
      variant.Preview = new ModPreview(_guard) { ElementScale = Mathf.Max(.01f, _element.EffectiveScale) };
      variant.Data = VariantData(variant);
      if (variant.Preview.Create(_type, variant.Data))
        variant.Preview.Attach(variant.Place, _frame.Ui, _fonts?.Invoke());
    }
    FitVariants();
    for (int i = 0; i < _waitingColumns.Count; i++)
    {
      RectTransform place = _waitingColumns[i].Key;
      if (place == null)
        continue;
      Rect room = place.rect;
      ModEditorColumn column = new(
        place,
        new Rect(0, 0, ModEditorColumn.Width, Mathf.Max(1, room.height)),
        _frame.NewBackend,
        ViewEdited,
        dragging => _drag = dragging ? new object() : null
      );
      if (_guard.Run(
          "laying out its editing screen",
          () => column.Mount(_waitingColumns[i].Value, new ModColumnStyle(column, MeasureRowText), null)
        ))
        _columns[place] = column;
      else
        column.Dispose();
    }
    _waitingColumns.Clear();
    _grow.Root.SetAsLastSibling();
    _notice.Root.SetAsLastSibling();
  }

  // With no header on the screen, a notice shows at its top, over everything.
  private ScreenPanel MakeNotice()
  {
    EditorFrameViewModel header = _frame.ViewModel;
    State<bool> shown = _headerShown;
    ScreenPanel panel = _frame.Panel("Mod screen notice", Color.clear);
    panel.Mount(
      _frame.NewBackend(),
      If(
          () => header.Noticing.Value && !shown.Value,
          () =>
            UI.Text(() => header.Line.Value)
              .Font(ElementUI.Font.Caption.Sized(13))
              .Foreground(() => header.Ink.Value)
              .LineLimit(1)
              .Padding(new Insets(8, 14, 8, 14))
              .Background(UiPalette.Popover, 8)
        )
        .AllowsHitTesting(false)
        .Frame(width: _frame.Width, alignment: Alignment.Top)
        .Padding(new Insets(16, 0, 0, 0)),
      null,
      _frame.Width
    );
    return panel;
  }

  // How wide words are in the column's rows.
  private float MeasureRowText(string text)
  {
    TMPro.TextMeshProUGUI measure = _frame.Measure;
    float size = measure.fontSize;
    measure.fontSize = 13;
    float width = Mathf.Ceil(measure.GetPreferredValues(text ?? "").x);
    measure.fontSize = size;
    return width;
  }

  // ---- Editing ----

  /// <summary>Whether the keyboard is the screen's: a field has it, or a shortcut is being recorded.</summary>
  internal bool Typing
  {
    get
    {
      if (_pickers != null && _pickers.Recording)
        return true;
      if (_screen != null && ModKeyboard.FocusedField(_screen.Root) != null)
        return true;
      foreach (ModEditorColumn column in _columns.Values)
        if (column.Typing)
          return true;
      return false;
    }
  }

  // An edit on the mod's screen: a drag, or typing in one field, is one step.
  private void ViewEdited()
  {
    if (_preview.Instance == null)
      return;
    // Typing in a field on the screen, of a column or of its open tool (a HEX, the font search) is one step.
    object key = _drag ?? FocusedField();
    Record(_working, key, key != null);
  }

  private object FocusedField()
  {
    object field = _screen != null ? ModKeyboard.FocusedField(_screen.Root) : null;
    if (field != null)
      return field;
    foreach (ModEditorColumn column in _columns.Values)
    {
      field = ModKeyboard.FocusedField(column.Root) ?? ModKeyboard.FocusedField(column.ToolRoot);
      if (field != null)
        return field;
    }
    return null;
  }

  /// <summary>Saves what the edit changed as one undo step, and shows it.</summary>
  private void Record(string before, object key, bool held)
  {
    string after = Save();
    bool merge = _history.Continues(key, Time.unscaledTime, held);
    if (after != before)
    {
      _history.Record(before, merge);
      _history.DropRedo();
      _working = after;
    }
    _guard.Run("showing a setting", _preview.Instance.RunSettingsChanged);
    SyncCommands();
    FollowVariants();
    FitPreview();
  }

  private string Save()
  {
    string data = _working;
    _guard.Run("saving its settings", () => data = _preview.Instance.RunSave());
    return data ?? string.Empty;
  }

  private void SyncCommands()
  {
    if (_commands == null)
      return;
    _commands.CanUndo.Value = _history.CanUndo;
    _commands.CanRedo.Value = _history.CanRedo;
  }

  // One popover is open at a time: a click elsewhere closes what is open first.
  private void ClosePopovers()
  {
    _popovers.CloseAll();
    foreach (ModEditorColumn column in ColumnsNow())
      column.CloseTopPopover();
    while (ScreenHasOverlay && _screen.Host.HandleEscape()) { }
  }

  // A list or popover a control on the mod's screen opened.
  private bool ScreenHasOverlay => _screen?.Host?.Root != null && _screen.Host.Root.HasOverlay;

  // The columns as they are now: closing what is open may lay the screen out again.
  private ModEditorColumn[] ColumnsNow()
  {
    ModEditorColumn[] columns = new ModEditorColumn[_columns.Count];
    _columns.Values.CopyTo(columns, 0);
    return columns;
  }

  public void Tick()
  {
    if (_frame == null)
      return;
    if (_frame.ViewChanged)
    {
      Build();
      if (_frame == null)
        return;
    }
    // Who had the keyboard as the frame began: Esc that ends recording a shortcut doesn't also finish.
    bool typing = Typing;
    _frame.Tick();
    // While it asks whether to throw the edit away, the keys and clicks are the question's.
    if (_frame.Asking)
      return;
    ApplyPending();
    _pickers.Tick();
    if (_screenPolls != null && !_guard.HasFailed("reading its mod for its screen"))
      _guard.Run("reading its mod for its screen", _screenPolls.RunPolls);
    if (_preview.Instance != null)
    {
      _preview.Tick(_frame.Scale);
      FitPreview();
    }
    foreach (Variant variant in _variants)
      variant.Preview?.Tick(_frame.Scale);
    FitVariants();
    // Typing goes to the field; Esc there only ends the typing.
    if (typing || Typing)
      return;
    if (Input.GetMouseButtonDown(0))
      _popovers.PressOutside(Input.mousePosition);
    HandleKeys();
  }

  /// <summary>What changed since the last frame shows: a tool closed, the rows laid out again, a part laid out anew.</summary>
  private void ApplyPending()
  {
    _screen?.Sync();
    foreach (ModEditorColumn column in _columns.Values)
      column.Tick();
    if (_previewWaiting || _waitingColumns.Count > 0 || WaitingVariant)
      TakePlaces();
  }

  // The preview in its part's room, kept clear of a tool reaching over it; the Grow from point on it.
  private void FitPreview()
  {
    _growButton?.Set(GrowPickerViewModel.ShortName(_growth), false, _grow != null && _grow.Visible);
    RectTransform place = _preview.Place;
    if (place == null)
      return;
    Rect room = _previewRoom;
    float clear = room.xMax;
    // A tool wider than its column (a gradient, the font list) moves the preview aside while it is open.
    Rect placed = _frame.FrameRect(place);
    foreach (ModEditorColumn column in _columns.Values)
    {
      if (column.ToolRoot == null)
        continue;
      Rect tool = _frame.FrameRect(column.ToolRoot);
      if (tool.yMax <= placed.yMin || tool.yMin >= placed.yMax || tool.xMin <= placed.xMin)
        continue;
      clear = Mathf.Min(clear, tool.xMin - placed.xMin - 24);
    }
    float right = _space.Toward(Mathf.Max(room.xMin + 80, clear), _reduceMotion());
    _preview.Area = Rect.MinMaxRect(room.xMin, room.yMin, Mathf.Min(room.xMax, right), room.yMax);
    if (!_preview.Fit(_frame.Scale, out Vector2 box))
      return;
    bool grow = _grow != null && _grow.Visible;
    _preview.PlaceGrowMark(box, grow, grow ? GrowPointNow() : default);
  }

  // Each preview of other settings at its in-game size, made smaller to fit its place.
  private void FitVariants()
  {
    foreach (Variant variant in _variants)
    {
      if (variant.Preview?.Instance == null)
        continue;
      variant.Preview.Area = variant.Room;
      variant.Preview.Fit(_frame.Scale, out _);
    }
  }

  private bool WaitingVariant
  {
    get
    {
      foreach (Variant variant in _variants)
        if (variant.Preview == null)
          return true;
      return false;
    }
  }

  // The settings a preview of other settings draws, made from the ones edited now.
  private string VariantData(Variant variant)
  {
    string data = variant.Data ?? _working;
    _guard.Run("laying out its editing screen", () => data = variant.Settings() ?? string.Empty);
    return data;
  }

  // An edit or undo: each preview of other settings draws what its settings are now.
  private void FollowVariants()
  {
    foreach (Variant variant in _variants)
    {
      if (variant.Preview?.Instance == null)
        continue;
      string data = VariantData(variant);
      if (data == variant.Data)
        continue;
      variant.Data = data;
      _guard.Run(
        "showing a setting",
        () =>
        {
          variant.Preview.Instance.RunLoad(data);
          variant.Preview.Instance.RunSettingsChanged();
        }
      );
    }
  }

  private void ToggleGrow()
  {
    if (_grow.Visible)
    {
      _grow.Hide();
      return;
    }
    ClosePopovers();
    RectTransform button = GrowButtonRect();
    if (button == null)
      return;
    _grow.Anchor = button;
    _grow.Show(_frame.FrameRect(button));
    _grow.Refresh(_growth, GrowPointNow());
    _grow.Root.SetAsLastSibling();
  }

  // On the screen, or in a column where the mod put it.
  private RectTransform GrowButtonRect()
  {
    Selectable control = _screen?.Control<Selectable>(_growButton.Name);
    if (control != null)
      return (RectTransform)control.transform;
    foreach (ModEditorColumn column in _columns.Values)
      foreach (Selectable inColumn in column.Root.GetComponentsInChildren<Selectable>(false))
        if (inColumn.name == _growButton.Name)
          return (RectTransform)inColumn.transform;
    return null;
  }

  private void PickGrowth(OverlayGrowth growth)
  {
    _growth = growth;
    _grow.Refresh(_growth, GrowPointNow());
  }

  private Anchor9 GrowPointNow() =>
    OverlayLayoutPosition.ValidGrowth(_growth) ? (Anchor9)(int)_growth : _element.GrowPoint;

  // A popover of Element's, a column's tool or a list a control opened, or a popover on the mod's screen.
  private bool AnyOpen
  {
    get
    {
      if (_popovers.AnyOpen)
        return true;
      foreach (ModEditorColumn column in _columns.Values)
        if (column.HasPopover)
          return true;
      return ScreenHasOverlay;
    }
  }

  /// <summary>
  /// Esc closes what is open; with nothing open it finishes like Done. Only
  /// Cancel leaves without saving.
  /// </summary>
  public void Escape()
  {
    if (_popovers.AnyOpen)
    {
      _popovers.CloseAll();
      return;
    }
    foreach (ModEditorColumn column in ColumnsNow())
      if (column.CloseTopPopover())
        return;
    if (ScreenHasOverlay && _screen.Host.HandleEscape())
      return;
    Close(true, true);
  }

  private void HandleKeys()
  {
    bool mac = EditorKeys.Mac;
    while (_frame != null && EditorKeys.NextKeyDown(_event))
    {
      if (EditorKeys.Command(_event, mac))
      {
        if (EditorKeys.IsEnter(_event.keyCode))
        {
          Close(true, true);
          return;
        }
        if (_event.keyCode == KeyCode.Z)
        {
          if (_event.shift)
            Redo();
          else
            Undo();
        }
        else if (_event.keyCode == KeyCode.Y)
          Redo();
        continue;
      }
      if (_event.keyCode != KeyCode.Escape)
        continue;
      bool finishing = !AnyOpen;
      Escape();
      if (finishing)
        return;
    }
  }

  private void Undo()
  {
    if (_history.Undo(_working, out string data))
      Restore(data);
  }

  private void Redo()
  {
    if (_history.Redo(_working, out string data))
      Restore(data);
  }

  private void Restore(string data)
  {
    _working = data;
    _history.Break();
    ClosePopovers();
    _pickers.CancelRecording();
    _guard.Run(
      "loading its settings",
      () =>
      {
        _preview.Instance.RunLoad(data);
        _preview.Instance.RunSettingsChanged();
      }
    );
    SyncCommands();
    FollowVariants();
    FitPreview();
    // The mod's screen reads the settings again.
    Runtime.Probe();
    _pickers.Restored();
  }

  /// <summary>Done saves the settings and where the element grows from; Cancel leaves it as it was.</summary>
  public void Close(bool commit, bool notify)
  {
    if (_frame == null)
      return;
    ModOverlayElement element = _element;
    Action<bool> closed = _closed;
    if (commit && element?.Settings != null)
    {
      if (_preview.Instance != null)
        _working = Save();
      if (_working != _opening)
      {
        element.Settings.Mod.Data = _working;
        element.Apply();
      }
      element.SetGrowFrom(_growth);
    }
    TearDown();
    _element = null;
    _type = null;
    _guard.Type = null;
    _closed = null;
    InputGate.SetTextEditing(false);
    if (notify)
      closed?.Invoke(commit);
  }

  private void TearDown()
  {
    foreach (ModEditorColumn column in _columns.Values)
      column.Dispose();
    _columns.Clear();
    _waitingColumns.Clear();
    foreach (Variant variant in _variants)
      variant.Preview?.TearDown();
    _variants.Clear();
    _screenPolls = null;
    _previewPlace = null;
    _previewWaiting = false;
    _preview.TearDown();
    _popovers.Clear();
    _grow = null;
    _screen?.Dispose();
    _screen = null;
    _notice = null;
    _pickers?.Clear();
    _pickers = null;
    _commands?.Dispose();
    _commands = null;
    if (EditorParts.Host is ModEditorParts)
      EditorParts.Host = null;
    _drag = null;
    _frame?.Dispose();
    _frame = null;
    _guard.Screen = null;
  }

  // Torn down while open (the mod or Element turned off), the edit is kept.
  public void Dispose()
  {
    Close(true, false);
    Close(false, false);
  }
}
