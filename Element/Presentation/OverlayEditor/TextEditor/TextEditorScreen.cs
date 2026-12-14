using System;
using System.Collections.Generic;
using Element.Application.Input;
using Element.Application.Layout;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Text;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Text;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.OverlayEditor.Parts.Grow;
using Element.Presentation.OverlayEditor.Parts.Inspector;
using Element.Presentation.OverlayEditor.Parts.Place;
using Element.Presentation.OverlayEditor.Parts.Property;
using Element.Presentation.OverlayEditor.Parts.Storage;
using Element.Presentation.Ui.ColorPicker;
using Element.Presentation.Ui.Popovers;
using ElementUI.Ugui;
using TMPro;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.TextEditor;

/// <summary>
/// Text editing over a dimmed screen. Nothing sits on a card: the text floats
/// at the size it has in the game, left of a property column (font, size,
/// color, animation, grow point) that stands above the keypad; what a row
/// opens (the color picker, the font list, the points) opens in that column.
/// The input dock along the bottom is always there: clicking one of its
/// values adds it at the caret, and clicking a value in the text or a number
/// in the column types its formula there.
/// </summary>
/// <remarks>
/// The editor puts its parts together and runs them: the text being edited
/// (<see cref="TextDocumentEditing"/>), how it is drawn (<see cref="TextPreview"/>,
/// <see cref="TextLayoutMap"/>, <see cref="TextMarks"/>), what the dock types
/// (<see cref="TextFormulas"/>), the bar's <see cref="TextFonts"/>,
/// <see cref="TextSize"/>, <see cref="TextColor"/> with <see cref="TextGradient"/>
/// and the input (<see cref="TextPointerInput"/>,
/// <see cref="TextKeyboardInput"/>), with the bar, the
/// grow point and undo it shares with the shape editor. It tells the input
/// dock what is edited on every render (<see cref="TextFormulas.Refresh"/>),
/// and everything done in the dock comes back here, through
/// <see cref="IInputDockActions"/>.
/// </remarks>
internal sealed class TextEditorScreen : IContentEditor, ITextEditorContext, ITextEditorActions, IInputDockActions
{
  private readonly Transform _parent;
  private readonly TMP_FontAsset _uiFont;
  private readonly Func<bool> _reduceMotion;
  private readonly OverlayValues _values;
  private readonly EditorLiveValues _live;
  private readonly EditorPreviewSpace _space = new();
  private readonly PreviewZoom _zoom = new();
  private readonly TextDocumentEditing _text;
  private readonly TextPreview _preview;
  private readonly TextLayoutMap _map;
  private readonly TextMarks _marks;
  private readonly TextUnderlines _underlines;
  private readonly TextFormulas _formulas;
  private readonly TextSize _size;
  private readonly TextGradient _gradient;
  private readonly TextColor _color;
  private readonly TextFonts _fonts;
  private readonly TextShadow _shadow;
  private PropertyButtonViewModel[] _shadowRows;
  private readonly GrowFrom _grow;
  private readonly ElementPlace _place = new();
  private readonly ElementStorages _storages = new();
  private StoragePanel _storagePanel;

  // The grow-from point and the font list; Esc and a press elsewhere close them.
  private readonly PopoverStack _popovers = new();
  private readonly TextPointerInput _pointer;
  private readonly TextKeyboardInput _keyboard;

  // The values the text, its sizes and opacities, and the dock's formula use.
  private OverlayValueMask _liveMask;
  private EditorFramePanel _frame;
  private InspectorPanel _inspector;
  private InputDockViewModel _dock;
  private InputDockPanel _dockPanel;
  private TextOverlayElement _element;
  private Action<bool> _closed;
  private float _elementScale = 1;
  private float _bottomTop;
  private float _blinkStart;
  private bool _dockTyping;

  // What the column's tool acts on, as last drawn: the selection's ends, or -1 for the whole text.
  private int _toolStart = -1,
    _toolEnd = -1;

  public TextEditorScreen(Transform parent, TMP_FontAsset uiFont, Func<bool> reduceMotion, OverlayValues values)
  {
    _parent = parent;
    _uiFont = uiFont;
    _reduceMotion = reduceMotion;
    _values = values;
    _live = new EditorLiveValues(values);
    _text = new TextDocumentEditing(values, Render, Restored);
    _preview = new TextPreview(_text, values);
    _map = new TextLayoutMap(_text, _preview);
    _marks = new TextMarks(_text, _preview, _map);
    _underlines = new TextUnderlines(_text, _preview, _map);
    // Each part gets this screen twice: as what it reads (the context) and as
    // what it asks of it (the actions).
    _formulas = new TextFormulas(this, this, _text, values);
    _size = new TextSize(this, _text, _formulas);
    _gradient = new TextGradient(this, this, _text, _formulas, _preview, values);
    _color = new TextColor(this, this, _text, _formulas, _gradient, values, uiFont, reduceMotion);
    _grow = new GrowFrom();
    _fonts = new TextFonts(this, this, _text, _color, _formulas);
    _formulas.Use(_size, _fonts, _color, _gradient, _grow);
    // A value open in the dock that isn't whole yet shows empty in the preview while it is filled.
    _preview.Unfinished = _formulas.Unfinished;
    _formulas.UsePlace(_place);
    _formulas.UseStorages(_storages);
    _shadow = new TextShadow(_text, _formulas, values);
    _formulas.UseShadow(_shadow);
    _preview.UseShadow(_shadow);
    _pointer = new TextPointerInput(this, this, _text, _formulas, _map, _color, _fonts, _gradient);
    _keyboard = new TextKeyboardInput(this, this, _text, _formulas, _map, _preview);
  }

  public bool IsOpen => _frame != null;

  /// <summary>Keeps the editor above the layout toolbar and handles, which raise themselves.</summary>
  public void Raise() => _frame?.Root.transform.SetAsLastSibling();

  // ---- What the parts read: where things are and what is edited ----

  EditorFramePanel IEditorContext.Frame => _frame;

  InputDockViewModel IEditorContext.Dock => _dock;

  InputDockPanel IEditorContext.DockPanel => _dockPanel;

  InspectorPanel IEditorContext.Inspector => _inspector;

  TextOverlayElement ITextEditorContext.Element => _element;

  float IEditorContext.ElementScale => _elementScale;

  bool IEditorContext.AnyOpen => AnyOpen;

  bool ITextEditorContext.InTextArea(Vector2 screen) => InTextArea(screen);

  // ---- What the parts ask for: a change made, they ask for the screen to be drawn again ----

  void IEditorActions.Render() => Render();

  void IEditorActions.CloseOpen() => CloseOpen();

  void ITextEditorActions.CloseTyping() => CloseTyping();

  // "No" is shown, not said: the dock shakes, and what is in the way is outlined on the next draw.
  void IEditorActions.Refuse()
  {
    _dock?.Alarm();
    Render();
  }

  // ---- What the dock asks for: everything done in the dock lands here ----

  void IInputDockActions.Press(char key) => _formulas.KeypadPress(key);

  void IInputDockActions.SelectAt(IReadOnlyList<FormulaStep> route, int index) =>
    Edit(editing => editing.SelectAt(route, index));

  void IInputDockActions.Words(string words) => Edit(editing => editing.SetText(words));

  void IInputDockActions.Switch(bool value) => Edit(editing => editing.SetBool(value));

  void IInputDockActions.Point(OverlayGrowth point) => Edit(editing => editing.SetPoint(point));

  void IInputDockActions.Key(string name) => Edit(editing => editing.SetKey(name));

  void IInputDockActions.PickStorage(OverlayValueDefinition storage) =>
    Edit(editing => editing.ReplacePicked(OverlayPiece.ValuePiece(storage.Id)));

  void IInputDockActions.SetSlot(int slot, double number) => Edit(editing => editing.SetSlot(slot, number));

  void IInputDockActions.Enter(int slot) => _formulas.EnterSlot(slot);

  void IInputDockActions.Hop(int slot) => _formulas.HopSlot(slot);

  void IInputDockActions.Leave() => _formulas.LeaveFolded();

  void IInputDockActions.HopInside(int slot) => _formulas.HopInside(slot);

  void IInputDockActions.LeaveInside() => _formulas.LeaveInside();

  void IInputDockActions.EnterInner(int slot, int inner) => _formulas.EnterInnerSlot(slot, inner);

  void IInputDockActions.SetFunction(string key) => Edit(editing => editing.SetFunction(key));

  void IInputDockActions.Grow() => Edit(editing => editing.Grow());

  void IInputDockActions.Shrink(int slot) => Edit(editing => editing.Shrink(slot));

  // A change the dock asked for, made to what it has open, then drawn.
  private void Edit(System.Action<FormulaEditing> change)
  {
    if (_frame == null || !_formulas.Editing.Active)
      return;
    change(_formulas.Editing);
    Render();
  }

  void IInputDockActions.Remove() => Edit(editing => editing.Remove());

  // The clicked value joins the formula being typed, or goes in at the caret.
  void IInputDockActions.Pick(OverlayValueDefinition value) => _formulas.PickValue(value);

  // ---- Opening, running and closing ----

  bool IContentEditor.Open(IOverlayLayoutTarget target, Action<bool> closed)
  {
    if (target is not TextOverlayElement text)
      return false;
    Open(text, closed);
    return true;
  }

  public void Open(TextOverlayElement element, Action<bool> closed)
  {
    Close(false, false);
    _element = element;
    _closed = closed;
    _elementScale = Mathf.Max(.01f, element.EffectiveScale);
    _text.Open(element.Settings?.Text);
    _formulas.Reset();
    _grow.Open(element);
    _place.Open(element);
    _storages.Open(element, _values.Storages);
    _formulas.Editing.ElementId = element.Id;
    _toolStart = _toolEnd = -1;
    Build();
    Input.imeCompositionMode = IMECompositionMode.On;
    Render();
  }

  private void Build()
  {
    _color.DisposePicker();
    _frame?.Dispose();
    _space.Snap();
    _zoom.Snap();
    _frame = new EditorFramePanel(
      "Text editor",
      _parent,
      _uiFont,
      _reduceMotion,
      L("텍스트 편집", "Edit text"),
      () => Close(false, true),
      () => Close(true, true),
      noticesInDock: true,
      () => _text.Edited || _grow.Changed || _place.Changed || _storages.Changed
    );
    _preview.Build(_frame, _element);
    _zoom.Build(_frame.Ui, _frame.Frame);
    _underlines.Build(_frame.Ui);
    _marks.BuildCarets(_frame.Ui);
    _gradient.BuildHandles(_frame, _reduceMotion());
    _bottomTop = _frame.Height - 40;
    _marks.BuildHint(_frame.Ui, _frame.Frame);
    _color.BuildPicker(_frame);
    _gradient.BuildPicker(_frame.Ui, _color.Picker, _reduceMotion());
    // With nothing open, the dock lists what can go in at the caret.
    _dock = new InputDockViewModel(_values, _formulas.Editing, this, _reduceMotion(), caret: true);
    _dockPanel = new InputDockPanel(_frame, _dock, _reduceMotion());
    _color.LayOutAbove(_dockPanel);
    BuildInspector();
    _storagePanel = new StoragePanel(_frame, _dockPanel, _storages, StorageCards());
    _fonts.Build(_frame, _element.Fonts, _reduceMotion());
    _grow.Build(_frame);
    _popovers.Clear();
    _popovers.Add(_fonts.Popover);
  }

  // A field per property in the column above the keypad, in two groups: the
  // look (size, color, opacity, font, growing on change), which acts on the
  // selected letters or the whole text, the whole text's shadow, and the
  // element (where it grows from).
  private void BuildInspector()
  {
    PropertyButtonViewModel[] shadow = _shadowRows = _shadow.BuildButtons(_color.OpenShadow);
    _inspector = new InspectorPanel(
      _frame,
      _dockPanel,
      "Format",
      null,
      CloseTool,
      _size.BuildButton(),
      _color.BuildButton(),
      _color.BuildOpacityButton(),
      _fonts.BuildButton(),
      shadow[0],
      shadow[1],
      shadow[2],
      shadow[3],
      shadow[4],
      _grow.BuildButton(() => _formulas.Activate(GrowFrom.Key)),
      _place.BuildMoveButton(
        () => _formulas.Activate(ElementPlace.MoveXKey),
        () => _formulas.Activate(ElementPlace.MoveYKey)
      ),
      _place.BuildVisibleButton(() => _formulas.Activate(ElementPlace.VisibleKey))
    );
    _grow.Button.Section.Value = L("요소", "Element");
  }

  // The storage panel's cards; made again as storages and conditions come, go and move.
  private System.Collections.Generic.IReadOnlyList<StorageCardViewModel> StorageCards() =>
    _storages.BuildCards(key => _formulas.Activate(key), StoragesReshaped);

  // A storage's field open in the dock reads its condition by place: the places changed, so it closes.
  private void StoragesReshaped()
  {
    if (ElementStorages.Owns(_formulas.Field))
      CloseOpen();
    _storagePanel?.Show(StorageCards());
    Render();
  }

  // The column's back row: the rows come back, with whatever the tool had open.
  private void CloseTool()
  {
    UiColorPicker picker = _color.Picker;
    if (picker.Visible)
      picker.Hide();
    CloseOpen();
    Render();
  }

  // Where the open tool is drawn; its back row lines up with it. Only a
  // gradient's tool opens in the column: a solid color's picker, the font
  // list and the nine points are input methods, in the keypad's place.
  private RectTransform OpenToolRoot() =>
    _color.Picker.Visible && !_color.Picker.InCompactPlace ? _color.Picker.Root : null;

  // What the column has open, as its back row names it; null while it shows the rows.
  private string OpenTool() => _color.Picker.Visible && !_color.Picker.InCompactPlace ? _color.Title : null;

  // A look field is open: letters selected show as the 글자 value they become once the look changes.
  private bool LookOpen => _color.Picker.Visible || _fonts.Visible || _formulas.Field != null;

  public void Tick()
  {
    if (_frame == null)
      return;
    if (_frame.ViewChanged)
    {
      CloseOpen();
      Build();
      Render();
    }
    _frame.Tick();
    _dockPanel.Tick();
    // While it asks whether to throw the edit away, the keys and clicks are the question's.
    if (_frame.Asking)
      return;
    // What each storage holds now, as the preview runs.
    _storages.FollowNow(_values);
    _storagePanel?.Tick();
    // A key open takes the next key pressed on the keyboard.
    if (_formulas.Editing.TakesKey && KeyCapture.TryPressed(out string pressed))
      ((IInputDockActions)this).Key(pressed);
    UiColorPicker picker = _color.Picker;
    if (picker.Visible && picker.IsTyping)
    {
      if (Input.GetKeyDown(KeyCode.Escape))
        picker.Hide();
      return;
    }
    _fonts.Tick();
    // The font search takes the keyboard; Esc closes the list.
    if (_fonts.IsTyping)
    {
      if (Input.GetKeyDown(KeyCode.Escape))
      {
        _fonts.Hide();
        Render();
      }
      FollowLiveValues();
      return;
    }
    _pointer.HandleMouse();
    bool searching = DockTyping();
    if (!searching)
      _keyboard.HandleKeys();
    if (_frame == null)
      return;
    _pointer.UpdateHover(Input.mousePosition);
    _underlines.Hover(_pointer.HoveredValue);
    if (!searching)
      _keyboard.FollowComposition();
    bool blink = _reduceMotion() || (Time.unscaledTime - _blinkStart) % 1.06f < .53f;
    // The text's caret rests while a formula or the value search has the input.
    _marks.Blink(!searching && !_text.HasSelection && !_formulas.Editing.Active && blink);
    if (!searching)
      _keyboard.UpdateImePosition();
    FollowLiveValues();
    if (_space.Moving || _zoom.Moving)
      RenderKeepingBlink();
  }

  // A field (the dock's value search, mostly) has the keys and the input
  // method while it is focused; the text takes both back once it lets go.
  private bool DockTyping()
  {
    bool typing = Keyboard.IsTaken;
    if (_dockTyping && !typing)
      Input.imeCompositionMode = IMECompositionMode.On;
    _dockTyping = typing;
    return typing;
  }

  // A level playing behind the editor moves the values it shows.
  private void FollowLiveValues()
  {
    // A font that finished loading (installed fonts are listed in the background) redraws too.
    bool fonts = _element != null && _preview.FontChanged;
    if (!_live.Changed(_liveMask) && !fonts)
      return;
    if (fonts)
      _preview.ApplyFont();
    RenderKeepingBlink();
  }

  // A level playing behind, or the text gliding aside: drawn again, the carets keep blinking as they were.
  private void RenderKeepingBlink() => Draw(restartBlink: false);

  private OverlayValueMask LiveMask()
  {
    FormulaEditing editing = _formulas.Editing;
    OverlayValueMask mask = editing.Active ? editing.Working.Mask : OverlayValueMask.None;
    OverlayTextDocument document = _text.Document;
    for (int i = 0; i < document.Count; i++)
    {
      OverlayTextItem item = document[i];
      if (item.IsValue)
        mask |= OverlayTextComposer.Mask(OverlayFormulaText.Compile(item.Value));
      mask |= OverlayTextComposer.Mask(OverlayFormulaText.Compile(item.SizeFormula));
      mask |= OverlayTextComposer.Mask(OverlayFormulaText.Compile(item.Color.AlphaFormula));
      mask |= OverlayTextComposer.Mask(OverlayTextComposer.Cases(item.Color));
    }
    return mask | _preview.GradientMask;
  }

  // Rebuilds the text at its game size and everything placed around it, after
  // the player did something: the carets show at once and blink from there.
  private void Render() => Draw(restartBlink: true);

  private void Draw(bool restartBlink)
  {
    if (_frame == null)
      return;
    if (restartBlink)
    {
      _blinkStart = Time.unscaledTime;
    }
    FollowSelection();
    _formulas.Sync();
    // The picker edits a case's color while the formula ends in one.
    _color.Follow();
    // The text stays above the dock.
    _bottomTop = _dockPanel.Top;
    // The text keeps to the space left of the property column, or of an open
    // picker; it glides aside as the picker opens, and back as it closes.
    _space.Measure(
      _frame,
      _color.Picker,
      _dockPanel,
      _inspector,
      _reduceMotion(),
      out float left,
      out float right,
      StoragePanel.RightEdge + 24
    );
    _preview.Draw(
      left,
      right,
      EditorFramePanel.TopBar + 32,
      _bottomTop - 40,
      _frame.Scale,
      _elementScale,
      _zoom,
      _color.Picker.Visible,
      _reduceMotion()
    );
    _zoom.Say(_preview.Shown, (left + right) * .5f, EditorFramePanel.TopBar + 8);
    _map.Map();
    _marks.PlaceCaret();
    _marks.Place();
    // Letters selected while a look is open are shown as the 글자 value they become.
    _underlines.Place(_formulas.EditedValue, LookOpen);
    ShowFields();
    _color.ShowSwatch();
    _color.Place(_dockPanel, _inspector);
    _gradient.Show(_color.ForShadow);
    _inspector.Show(OpenTool(), OpenToolRoot());
    _formulas.Refresh(_dock);
    // The font list stands in the input method's place while a font is what the dock has picked.
    _fonts.Follow(_dock.Method.Value == DockMethod.Fonts);
    _fonts.Place(_dockPanel);
    PlaceGrowMark();
    _marks.PlaceEmptyHint(_preview.Center, _preview.Empty, _frame.Scale);
    _liveMask = LiveMask();
  }

  // Whose look the fields show: a value picked in the text, the letters
  // selected (named, so it is plain which), or the whole text.
  private string LookHeading()
  {
    if (!_text.HasSelection)
      return L("글 전체의 모습", "The whole text");
    _text.Range(out int start, out int end);
    if (_formulas.EditedValue >= 0 || (end - start == 1 && _text.Document[start].IsValue))
      return L("고른 값의 모습 · ", "The picked value · ") + _formulas.LookOwner();
    string letters = _text.Document.PlainText(start, end, _ => "");
    if (letters.Length > 12)
      letters = letters.Substring(0, 11) + "…";
    return L("고른 글자의 모습 · “" + letters + "”", "The picked letters · “" + letters + "”");
  }

  // The column's fields show the range's look and the grow point; the look's
  // heading says whether it is the selected letters' or the whole text's.
  private void ShowFields()
  {
    _size.Button.Section.Value = LookHeading();
    _size.Show();
    _color.ShowButton();
    _color.ShowOpacityButton();
    _fonts.ShowButton();
    _grow.ShowButton(_formulas.Edits(GrowFrom.Key, out OverlayVariable point), point, _values.WithSamples);
    string placed = ElementPlace.Owns(_formulas.Field) ? _formulas.Field : null;
    OverlayVariable placedTyped = null;
    if (placed != null)
      _formulas.Edits(placed, out placedTyped);
    _place.ShowButtons(placed, placedTyped, _values.WithSamples);
    string stored = ElementStorages.Owns(_formulas.Field) ? _formulas.Field : null;
    OverlayVariable storedTyped = null;
    if (stored != null)
      _formulas.Edits(stored, out storedTyped);
    _storages.ShowFields(stored, storedTyped, _values);
    _shadow.ShowButtons(_color.Picker.Visible && _color.ForShadow);
    _color.ShowOpacity();
  }

  // While the grow point's field is open, a dot marks the point that stays put.
  private void PlaceGrowMark()
  {
    if (!_formulas.Edits(GrowFrom.Key, out OverlayVariable typed))
    {
      _grow.HideMark();
      return;
    }
    Rect text = _frame.FrameRect(_preview.Text.rectTransform);
    _grow.PlaceMark(text.x, text.y, text.width, text.height, _grow.Growth(_values.WithSamples, typed));
  }

  // The column's open tool goes on with a new selection, or with the whole
  // text once nothing is selected, however the selection changed (a click,
  // a drag, the keys, undo). First, before anything is drawn from it.
  private void FollowSelection()
  {
    _text.Range(out int start, out int end);
    if (!_text.HasSelection)
      start = end = -1;
    if (start == _toolStart && end == _toolEnd)
      return;
    _toolStart = start;
    _toolEnd = end;
    _color.Retarget();
    _fonts.Retarget();
  }

  private bool AnyOpen => _formulas.Open || _popovers.AnyOpen;

  // The dock has something open: a number, a value of the text, the font list or a color. The keyboard is its.
  bool ITextEditorContext.DockOpen => AnyOpen || _color.CasesOpen;

  private void CloseOpen()
  {
    CloseTyping();
    _popovers.CloseAll();
  }

  // The number or value being typed closes; the column's tool (the picker,
  // the font list, the grow points, Animate) stays.
  private void CloseTyping() => _formulas.Close();

  // The dimmed space around the text belongs to it; the header, the
  // property column, the popovers and the picker don't.
  private bool InTextArea(Vector2 screen)
  {
    if (
      _dockPanel.Contains(screen)
      || _popovers.Contains(screen)
      || _inspector.Contains(screen)
      || (_storagePanel != null && _storagePanel.Contains(screen))
      || PopoverPlacement.Contains(_color.Picker.Root, screen)
    )
      return false;
    Vector2 at = _frame.ToFrame(screen);
    return at.y >= EditorFramePanel.TopBar
      && at.y < _bottomTop - 18
      && at.x < _inspector.Left - 8
      && at.x > StoragePanel.RightEdge + 8;
  }

  // Undo or redo put an earlier text back; the keypad reads the restored formula afresh.
  private void Restored()
  {
    _formulas.Editing.Deactivate();
    Render();
  }

  /// <summary>
  /// Esc steps back out of a condition's slot first, then closes the picker,
  /// then finishes like Done; only Cancel leaves without saving.
  /// </summary>
  public void Escape()
  {
    UiColorPicker picker = _color.Picker;
    if (_formulas.LeaveSlot())
      return;
    if (picker.Visible)
      picker.Hide();
    else
      Close(true, true);
  }

  /// <summary>Done writes the runs to the element; cancel leaves it as it was.</summary>
  public void Close(bool commit, bool notify)
  {
    if (_frame == null)
      return;
    if (commit && _color.Picker.Visible && !_color.Picker.Commit())
      return;
    CloseOpen();
    TextOverlayElement element = _element;
    Action<bool> closed = _closed;
    if (commit && element?.Settings != null && _text.Edited)
    {
      element.Settings.Text ??= new OverlayTextSettings();
      element.Settings.Text.Runs = _text.Document.ToRuns();
      element.Settings.Text.Shadow = _text.Shadow.Clone();
      element.Apply();
    }
    // Where it grows from is part of its placement, saved with the text.
    if (commit && element?.Settings != null)
    {
      _grow.Save(element, _values);
      _place.Save(element);
      _storages.Save(element);
    }
    else
      _storages.Close();
    Input.imeCompositionMode = IMECompositionMode.Auto;
    _color.DisposePicker();
    _frame.Dispose();
    _frame = null;
    _formulas.Editing.Deactivate();
    _element = null;
    _closed = null;
    InputGate.SetTextEditing(false);
    if (notify)
      closed?.Invoke(commit);
  }

  // Torn down with the editor open (the mod turned off), the edit is kept;
  // a color that can't be read is the only thing that falls back.
  public void Dispose()
  {
    Close(true, false);
    Close(false, false);
  }
}
