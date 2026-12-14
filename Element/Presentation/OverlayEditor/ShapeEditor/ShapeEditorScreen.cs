using System;
using System.Collections.Generic;
using Element.Application.Input;
using Element.Application.Layout;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Shape;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Images;
using Element.Presentation.Overlay.Shape;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.ColorPicker;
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

namespace Element.Presentation.OverlayEditor.ShapeEditor;

/// <summary>
/// Shape editing over a dimmed screen, like the text editor. The shape sits in
/// the middle at its in-game size with W under it and H beside it, and an arc
/// outside each corner for its rounding. Fill, border and where the shape
/// grows from float above. Clicking a number types it in the input dock along
/// the bottom, which is always there.
/// </summary>
/// <remarks>
/// The editor puts its parts together and runs them: <see cref="ShapePreview"/>,
/// <see cref="ShapeMeasures"/>, <see cref="ShapeNumbers"/>, <see cref="ShapeColors"/>,
/// <see cref="ShapeGradient"/> and <see cref="ShapeInput"/>,
/// with the bar, the grow point and undo it shares with the text editor. It
/// tells the input dock what is edited on every render, and everything done
/// in the dock comes back here, through <see cref="IInputDockActions"/>.
/// </remarks>
internal sealed class ShapeEditorScreen : IContentEditor, IShapeEditorContext, IShapeEditorActions, IInputDockActions
{
  private readonly Transform _parent;
  private readonly TMP_FontAsset _font;
  private readonly Func<bool> _reduceMotion;
  private readonly OverlayValues _values;
  private readonly OverlayImages _images;
  private readonly EditorLiveValues _live;
  private readonly EditorPreviewSpace _space = new();
  private readonly PreviewZoom _zoom = new();
  private readonly EditorHistory<OverlayShapeSettings> _history;
  private readonly ShapePreview _preview;
  private readonly ShapeMeasures _measures = new();
  private readonly ShapeNumbers _numbers;
  private readonly ShapeColors _colors;
  private readonly ShapeGradient _gradient;
  private readonly ShapeImage _image;
  private readonly GrowFrom _grow;
  private readonly ElementPlace _place = new();
  private readonly ElementStorages _storages = new();
  private StoragePanel _storagePanel;
  private int _imagesSeen = -1;

  // The grow-from point; Esc and a press elsewhere close it.
  private readonly PopoverStack _popovers = new();
  private readonly ShapeInput _input;
  private EditorFramePanel _frame;
  private InspectorPanel _inspector;
  private InputDockViewModel _dock;
  private InputDockPanel _dockPanel;
  private ShapeOverlayElement _element;
  private Action<bool> _closed;
  private OverlayShapeSettings _shape;
  private OverlayShapeSettings _opening;
  private float _elementScale = 1;

  public ShapeEditorScreen(
    Transform parent,
    TMP_FontAsset font,
    Func<bool> reduceMotion,
    OverlayValues values,
    OverlayImages images
  )
  {
    _images = images;
    _parent = parent;
    _font = font;
    _reduceMotion = reduceMotion;
    _values = values;
    _live = new EditorLiveValues(values);
    _history = new EditorHistory<OverlayShapeSettings>(() => _shape.Clone(), Restore);
    _preview = new ShapePreview(values, images);
    // Each part gets this screen twice: as what it reads (the context) and as
    // what it asks of it (the actions).
    _numbers = new ShapeNumbers(this, this, values, _history);
    _colors = new ShapeColors(this, this, _numbers, _history, font, reduceMotion);
    _gradient = new ShapeGradient(this, values, _colors, _preview, _history, StopSelected);
    _grow = new GrowFrom();
    _image = new ShapeImage(this, this, _numbers.Editing, images, _history, _colors);
    _colors.UsePicture(() => _preview.Picture);
    _numbers.Use(_gradient, _grow, _image);
    _numbers.UsePlace(_place);
    _numbers.UseStorages(_storages);
    ShapeFieldList fields = new(_measures, _colors, _gradient);
    _input = new ShapeInput(this, this, _numbers, _colors, _gradient, _measures, fields, _history);
  }

  public bool IsOpen => _frame != null;

  public void Raise() => _frame?.Root.transform.SetAsLastSibling();

  // ---- What the parts read: where things are and what is edited ----

  EditorFramePanel IEditorContext.Frame => _frame;

  InputDockViewModel IEditorContext.Dock => _dock;

  InputDockPanel IEditorContext.DockPanel => _dockPanel;

  InspectorPanel IEditorContext.Inspector => _inspector;

  OverlayShapeSettings IShapeEditorContext.Shape => _shape;

  float IEditorContext.ElementScale => _elementScale;

  bool IEditorContext.AnyOpen => AnyOpen;

  // ---- What the parts ask for: a change made, they ask for the screen to be drawn again ----

  void IEditorActions.Render() => Render();

  void IEditorActions.CloseOpen() => CloseOpen();

  // "No" is shown, not said: the dock shakes, and what is in the way is outlined on the next draw.
  void IEditorActions.Refuse()
  {
    _dock?.Alarm();
    Render();
  }

  void IShapeEditorActions.Activate(string key) => Activate(key);

  // ---- What the dock asks for: everything done in the dock lands here ----

  void IInputDockActions.Press(char key) => _numbers.KeypadPress(key);

  void IInputDockActions.SelectAt(IReadOnlyList<FormulaStep> route, int index) =>
    Edit(editing => editing.SelectAt(route, index));

  void IInputDockActions.Words(string words) => Edit(editing => editing.SetText(words));

  void IInputDockActions.Switch(bool value) => Edit(editing => editing.SetBool(value));

  void IInputDockActions.Point(OverlayGrowth point) => Edit(editing => editing.SetPoint(point));

  void IInputDockActions.Key(string name) => Edit(editing => editing.SetKey(name));

  void IInputDockActions.PickStorage(OverlayValueDefinition storage) =>
    Edit(editing => editing.ReplacePicked(OverlayPiece.ValuePiece(storage.Id)));

  void IInputDockActions.SetSlot(int slot, double number) => Edit(editing => editing.SetSlot(slot, number));

  void IInputDockActions.Enter(int slot) => _numbers.EnterSlot(slot);

  void IInputDockActions.Hop(int slot) => _numbers.HopSlot(slot);

  void IInputDockActions.Leave() => _numbers.LeaveFolded();

  void IInputDockActions.HopInside(int slot) => _numbers.HopInside(slot);

  void IInputDockActions.LeaveInside() => _numbers.LeaveInside();

  void IInputDockActions.EnterInner(int slot, int inner) => _numbers.EnterInnerSlot(slot, inner);

  void IInputDockActions.SetFunction(string key) => Edit(editing => editing.SetFunction(key));

  void IInputDockActions.Grow() => Edit(editing => editing.Grow());

  void IInputDockActions.Shrink(int slot) => Edit(editing => editing.Shrink(slot));

  // A change the dock asked for, made to what it has open, then drawn.
  private void Edit(Action<FormulaEditing> change)
  {
    if (_frame == null || !_numbers.Editing.Active)
      return;
    change(_numbers.Editing);
    Render();
  }

  void IInputDockActions.Remove() => Edit(_ => _numbers.Remove());

  // Enter: on a color it puts the picker away; on a number it finishes it, refused while it doesn't fit.
  public void Finish()
  {
    // One of the image's switches, done: back to the image, unless it can't be finished yet.
    if (ShapeImage.Owns(_numbers.Field))
    {
      if (_numbers.Editing.Active && _numbers.Editing.Problem != null)
      {
        _numbers.FinishEditing();
        return;
      }
      BackToImage();
      return;
    }
    if (_numbers.Field == null && _colors.Picker.Visible && _numbers.Editing.Problem == null)
    {
      // The tint was opened from the image: done with it, the image's input method comes back.
      if (_colors.ForTint)
        _colors.OpenFill();
      else
        _colors.Picker.Hide();
      Render();
      return;
    }
    _numbers.FinishEditing();
  }

  // A color always goes to the open picker's color, whatever number the dock types.
  void IInputDockActions.Pick(OverlayValueDefinition value)
  {
    // 그라데이션 makes the open color a gradient; its stops are then picked in the picker.
    if (value.Id == OverlayValueId.MakeGradient)
    {
      if (_colors.CasesOpen)
        _colors.Picker.Gradient.MakeGradient();
      Render();
      return;
    }
    if (value.IsColor && _colors.CasesOpen && _numbers.Editing.Slot?.Key != ColorCases.Key)
    {
      _numbers.Finish();
      FormulaEditing editing = _numbers.Editing;
      if (editing.Drop(_colors.Cases.Slot, value) == FormulaDropResult.Refused)
        _numbers.Refuse(value);
      Render();
      return;
    }
    _numbers.PickValue(value);
  }

  // ---- Opening, running and closing ----

  bool IContentEditor.Open(IOverlayLayoutTarget target, Action<bool> closed)
  {
    if (target is not ShapeOverlayElement shape)
      return false;
    Open(shape, closed);
    return true;
  }

  public void Open(ShapeOverlayElement element, Action<bool> closed)
  {
    Close(false, false);
    _element = element;
    _closed = closed;
    _elementScale = Mathf.Max(.01f, element.EffectiveScale);
    _shape = (element.Shape ?? OverlayShapeGeometry.Create()).Clone();
    OverlayShapeGeometry.Normalize(_shape);
    _opening = _shape.Clone();
    _grow.Open(element);
    _place.Open(element);
    _storages.Open(element, _values.Storages);
    _numbers.Editing.ElementId = element.Id;
    _history.Clear();
    _numbers.Field = null;
    _numbers.Editing.Deactivate();
    Build();
    Render();
  }

  private void Build()
  {
    _colors.DisposePicker();
    _frame?.Dispose();
    _space.Snap();
    _zoom.Snap();
    _frame = new EditorFramePanel(
      "Shape editor",
      _parent,
      _font,
      _reduceMotion,
      _image.Holds ? L("이미지 편집", "Edit image") : L("도형 편집", "Edit shape"),
      () => Close(false, true),
      () => Close(true, true),
      noticesInDock: true,
      () => !_shape.SameAs(_opening) || _grow.Changed || _place.Changed || _storages.Changed
    );
    _preview.Build(_frame);
    _zoom.Build(_frame.Ui, _frame.Frame);
    _measures.Build(_frame, _shape.Kind, Activate, _reduceMotion());
    _gradient.BuildHandles(_frame, _reduceMotion());
    _dock = new InputDockViewModel(_values, _numbers.Editing, this, _reduceMotion());
    _dock.UseImages(_images, _image, _image.BuildFields());
    _dockPanel = new InputDockPanel(_frame, _dock, _reduceMotion());
    BuildInspector();
    _storagePanel = new StoragePanel(_frame, _dockPanel, _storages, StorageCards());
    _colors.BuildPicker(_frame, _dockPanel);
    _gradient.BuildPicker(_frame.Ui, _reduceMotion());
    _grow.Build(_frame);
    _popovers.Clear();
  }

  // A field per property in the column above the keypad, in groups: the
  // fill (a color, a gradient or an image, then opacity), the border
  // (color, width, opacity), the shadow (color, opacity, offset, thickness,
  // blur) and the element (grow point). What shapes the
  // box stays on the shape: width, height, rounding, rotation and flips.
  private void BuildInspector() =>
    _inspector = new InspectorPanel(
      _frame,
      _dockPanel,
      "Shape bar",
      null,
      CloseTool,
      _colors.BuildFill(),
      _colors.BuildFillOpacity(),
      _colors.BuildStroke(),
      _numbers.BuildStrokeWidth(),
      _colors.BuildStrokeOpacity(),
      _colors.BuildShadow(),
      _colors.BuildShadowOpacity(),
      _numbers.BuildShadowPlace(),
      _numbers.BuildShadowSize(),
      _numbers.BuildShadowBlur(),
      ElementRow(_grow.BuildButton(() => Activate(GrowFrom.Key))),
      _place.BuildMoveButton(() => Activate(ElementPlace.MoveXKey), () => Activate(ElementPlace.MoveYKey)),
      _place.BuildVisibleButton(() => Activate(ElementPlace.VisibleKey))
    );

  // The storage panel's cards; made again as storages and conditions come, go and move.
  private System.Collections.Generic.IReadOnlyList<StorageCardViewModel> StorageCards() =>
    _storages.BuildCards(Activate, StoragesReshaped);

  // A storage's field open in the dock reads its condition by place: the places changed, so it closes.
  private void StoragesReshaped()
  {
    if (ElementStorages.Owns(_numbers.Field))
      CloseOpen();
    _storagePanel?.Show(StorageCards());
    Render();
  }

  // The element's own group: where it grows from, 이동 and 보이기.
  private static PropertyButtonViewModel ElementRow(PropertyButtonViewModel row)
  {
    row.Section.Value = L("요소", "Element");
    return row;
  }

  // The column's back row: the rows come back.
  private void CloseTool()
  {
    if (_colors.Picker.Visible)
      _colors.Picker.Hide();
    CloseOpen();
    Render();
  }

  // What the column has open, as its back row names it; null while it shows the rows.
  // Only a gradient's tool opens there: a solid color's picker and the nine
  // points are input methods, in the keypad's place.
  private string OpenTool() => _colors.Picker.Visible && !_colors.Picker.InCompactPlace ? _colors.Title : null;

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
    if (_numbers.Editing.TakesKey && KeyCapture.TryPressed(out string pressed))
      ((IInputDockActions)this).Key(pressed);
    UiColorPicker picker = _colors.Picker;
    if (picker.Visible && picker.IsTyping)
    {
      if (Input.GetKeyDown(KeyCode.Escape))
        picker.Hide();
      return;
    }
    _input.HandleMouse();
    // The dock's value search has the keys while it is focused.
    if (!Keyboard.IsTaken)
      _input.HandleKeys();
    if (_frame == null)
      return;
    FollowLiveValues();
    // A picture read in the background shows on the shape and in the list as soon as it is ready.
    if (_images != null && _images.Version != _imagesSeen)
    {
      _imagesSeen = _images.Version;
      RenderKeepingBlink();
    }
    // The shape glides aside as the picker opens, and back as it closes.
    if (_space.Moving || _zoom.Moving)
      RenderKeepingBlink();
  }

  // A level playing behind, or the shape gliding aside: drawn again, the caret keeps blinking as it was.
  private void RenderKeepingBlink() => Draw(restartBlink: false);

  // A level playing behind the editor moves the shape and its numbers.
  private void FollowLiveValues()
  {
    FormulaEditing editing = _numbers.Editing;
    if (!_live.Changed(_preview.Mask | (editing.Active ? editing.Working.Mask : OverlayValueMask.None)))
      return;
    RenderKeepingBlink();
  }

  // Draws everything again after the player did something: the dock's caret shows at once.
  private void Render() => Draw(restartBlink: true);

  private void Draw(bool restartBlink)
  {
    if (_frame == null)
      return;
    if (restartBlink)
      // With no number open, the open picker's color is what the dock types.
      _numbers.Sync(_colors.CasesOpen ? _colors.Cases.Slot : null);
    _colors.Follow();
    // The shape centers in the space left of the property column, or of an open picker.
    _space.Measure(
      _frame,
      _colors.Picker,
      _dockPanel,
      _inspector,
      _reduceMotion(),
      out float left,
      out float right,
      StoragePanel.RightEdge + 24
    );
    _preview.Draw(
      _shape,
      _elementScale,
      _frame,
      _dockPanel,
      EditorFramePanel.TopBar + 48 + ShapeMeasures.TurnRoom,
      left,
      right,
      _zoom,
      _colors.Picker.Visible,
      _reduceMotion()
    );
    _zoom.Say(_preview.Shown, (left + right) * .5f, EditorFramePanel.TopBar + 8);
    LayOutInspector();
    if (_gradient.Show())
      _gradient.ShowNumbers(_numbers);
    _measures.LayOut(
      _preview,
      _numbers,
      OverlayShapeGeometry.HasCorners(_shape.Kind),
      _gradient.Handles.Visible,
      _reduceMotion()
    );
    _colors.ShowOpacity(_gradient.PickedStop);
    PlaceGrowMark();
    // The dock shows the field open in it; nothing with none.
    string field = _numbers.Field;
    bool cases = field == null && _colors.CasesOpen;
    _dock.Show(
      field ?? (cases ? ColorCases.Key : null),
      field != null ? _numbers.Name(field)
        : cases ? _colors.OwnTitle
        : "",
      field != null ? _numbers.ResultText(field)
        : cases ? CasesResult()
        : null,
      // The image's style fields: the line says they are the image's.
      (cases && _colors.ForTint) || ShapeImage.Owns(field)
        ? ShapeImage.Whose
        : null
    );
    _image.ShowLook(_dock, field);
  }

  // What the open color gives: its color, or for a fill the picture it shows by name (nothing before one is picked).
  private string CasesResult()
  {
    string picture = _colors.ForStroke || _colors.ForTint ? null : _preview.Picture;
    if (picture == null)
      return _colors.Cases.Result(_values.WithSamples);
    return picture.Length > 0 ? picture : null;
  }

  // The column's rows show the fill, the border, its width and the grow
  // point; a gradient's tool takes the column while it is open.
  private void LayOutInspector()
  {
    _colors.ShowButtons(_preview);
    _numbers.ShowStrokeWidth();
    _numbers.ShowShadow();
    ShowShadowRows();
    bool growing = _numbers.Field == GrowFrom.Key;
    _grow.ShowButton(growing, growing && _numbers.Editing.Active ? _numbers.Editing.Root : null, _values.WithSamples);
    string placed = ElementPlace.Owns(_numbers.Field) ? _numbers.Field : null;
    _place.ShowButtons(
      placed,
      placed != null && _numbers.Editing.Active ? _numbers.Editing.Root : null,
      _values.WithSamples
    );
    string stored = ElementStorages.Owns(_numbers.Field) ? _numbers.Field : null;
    _storages.ShowFields(stored, stored != null && _numbers.Editing.Active ? _numbers.Editing.Root : null, _values);
    _colors.PlacePicker(_dockPanel, _inspector.ToolTop);
    _inspector.Show(OpenTool(), _colors.Picker.Visible && !_colors.Picker.InCompactPlace ? _colors.Picker.Root : null);
  }

  // An image fill takes the texture its shadow would draw with: the shadow's rows go while it has one.
  private void ShowShadowRows()
  {
    bool shadows = !ShapeOverlayElement.HoldsImages(_shape.Fill);
    foreach (PropertyButtonViewModel row in _colors.ShadowRows)
      if (row != null)
        row.Shown.Value = shadows;
    foreach (PropertyButtonViewModel row in _numbers.ShadowRows)
      if (row != null)
        row.Shown.Value = shadows;
  }

  // While the grow point's field is open, a dot marks the point that stays put.
  private void PlaceGrowMark()
  {
    if (_numbers.Field != GrowFrom.Key)
    {
      _grow.HideMark();
      return;
    }
    OverlayShapeSettings resolved = _preview.Resolved;
    _grow.PlaceMark(
      _preview.TopLeft.x,
      _preview.TopLeft.y,
      resolved.Width * _preview.UnitsToFrame,
      resolved.Height * _preview.UnitsToFrame,
      _grow.Growth(_values.WithSamples, _numbers.Editing.Active ? _numbers.Editing.Root : null)
    );
  }

  // Clicking a number edits it in the dock; another number switches the dock
  // to it, and the same one again closes it.
  private void Activate(string key)
  {
    if (key == null)
      return;
    bool open = _numbers.Field == key;
    CloseOpen();
    // A gradient's own numbers keep its picker open; a solid color's picker
    // stands where the keypad is, so any number puts it away.
    UiColorPicker picker = _colors.Picker;
    if (picker.Visible && (!ShapeGradient.PickerKey(key) || picker.InCompactPlace))
      picker.Hide();
    if (!open)
      _numbers.Field = key;
    Render();
  }

  // The dock was typing the previous color's number.
  private void StopSelected()
  {
    string field = _numbers.Field;
    if (
      field != null
      && (ShapeNumbers.Kind(field, out _).EndsWith("position") || ShapeNumbers.Kind(field, out _).EndsWith("opacity"))
    )
      CloseOpen();
    Render();
  }

  private bool AnyOpen => _numbers.Field != null || _popovers.AnyOpen;

  private void CloseOpen()
  {
    _numbers.Finish();
    _popovers.CloseAll();
  }

  // An image's style field closed: the image's input method comes back where it was.
  private void BackToImage()
  {
    CloseOpen();
    _colors.OpenFill();
    Render();
  }

  /// <summary>
  /// Esc steps back out of a condition's slot first, then closes what is
  /// open; with nothing open it finishes like Done. Only Cancel leaves without saving.
  /// </summary>
  public void Escape()
  {
    UiColorPicker picker = _colors.Picker;
    // Out of a condition's slot first, one step.
    if (_numbers.LeaveSlot())
      return;
    // Out of one of the image's switches, or its tint, back to the image.
    if (ShapeImage.Owns(_numbers.Field))
    {
      BackToImage();
      return;
    }
    if (picker.Visible && _colors.ForTint)
      _colors.OpenFill();
    else if (picker.Visible)
      picker.Hide();
    else if (AnyOpen)
      CloseOpen();
    else
    {
      Close(true, true);
      return;
    }
    Render();
  }

  // Undo puts a copy back; the dock reads the restored number afresh, and an
  // open picker shows the restored color.
  private void Restore(OverlayShapeSettings shape)
  {
    _shape = shape;
    _history.Break();
    _numbers.Editing.Deactivate();
    _colors.Restored();
    Render();
  }

  /// <summary>Done writes the shape and where it grows from to the element; cancel leaves it as it was.</summary>
  public void Close(bool commit, bool notify)
  {
    if (_frame == null)
      return;
    if (commit && _colors.Picker.Visible && !_colors.Picker.Commit())
      return;
    CloseOpen();
    ShapeOverlayElement element = _element;
    Action<bool> closed = _closed;
    if (commit && element?.Settings != null)
    {
      if (!_shape.SameAs(_opening))
      {
        element.Settings.Shape = _shape.Clone();
        element.Apply();
      }
      _grow.Save(element, _values);
      _place.Save(element);
      _storages.Save(element);
    }
    else
      _storages.Close();
    _colors.DisposePicker();
    _frame.Dispose();
    _frame = null;
    _numbers.Editing.Deactivate();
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
