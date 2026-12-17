using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.ColorPicker;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.OverlayEditor.Parts.Storage;
using Element.Presentation.Ui.ColorPicker;
using Element.Presentation.Ui.Theme;
using ElementUI.Ugui;
using TMPro;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.Canvas.Storage;

/// <summary>One field of a shared storage. Done commits a single history step, Cancel leaves the live rules alone.</summary>
internal sealed class StorageFormulaEditor : IInputDockActions
{
  private readonly CanvasSession _session;
  private readonly StorageEntries _entries;
  private readonly FormulaEditing _editing = new();
  private readonly Event _event = new();
  private EditorFramePanel _frame;
  private InputDockViewModel _dock;
  private InputDockPanel _dockPanel;
  private UiColorPicker _picker;
  private TextMeshProUGUI _preview;
  private FormulaSlot _slot;
  private string _name;
  private float _nextPreview;

  public StorageFormulaEditor(CanvasSession session, StorageEntries entries)
  {
    _session = session;
    _entries = entries;
  }

  public bool IsOpen => _frame != null;

  public void Raise() => _frame?.Root.transform.SetAsLastSibling();

  public void Open(string key)
  {
    _slot = _entries.Slot(key);
    if (_slot == null)
      return;
    _name = _entries.Name(key);
    _editing.Activate(new FormulaSlot(key, () => _slot.Type, _slot.Read, _ => { }, gradients: () => false));
    Build();
  }

  private void Build()
  {
    _picker?.Dispose();
    _frame?.Dispose();
    _frame = new EditorFramePanel(
      "Storage editor",
      _session.Root.transform,
      _session.Font,
      _session.ReduceMotion,
      _name,
      () => Close(false),
      () => Close(true),
      false,
      () => _editing.Typed
    );
    _dock = new InputDockViewModel(_session.Host.Values, _editing, this, _session.ReduceMotion());
    _dockPanel = new InputDockPanel(_frame, _dock, _session.ReduceMotion());
    float middle = (EditorFramePanel.TopBar + _dockPanel.Top) / 2;
    _preview = _frame.Ui.Text(
      "",
      _frame.Frame,
      _frame.ContentLeft,
      middle - 52,
      _frame.ContentWidth,
      104,
      40,
      UiPalette.SoftAccent
    );
    _preview.alignment = TextAlignmentOptions.Center;
    _picker = new UiColorPicker(_frame.Frame, _session.Font, _session.ReduceMotion);
    _picker.Model.SourceInDock = true;
    _picker.LayOutAsColumn(KeypadView.Width);
    Render();
  }

  public void Tick()
  {
    if (_frame.ViewChanged)
      Build();
    _frame.Tick();
    _dockPanel.Tick();
    if (_frame.Asking)
      return;
    if (Time.unscaledTime >= _nextPreview)
      Preview();
    if (Keyboard.IsTaken || _picker.IsTyping)
      return;
    string pressed = null;
    bool captured = _editing.TakesKey && KeyCapture.TryPressed(out pressed);
    if (captured)
      Key(pressed);
    while (IsOpen && EditorKeys.NextKeyDown(_event))
    {
      if (_event.keyCode == KeyCode.Escape)
      {
        if (_editing.Leave())
          Render();
        else
          _frame.Cancel();
      }
      else if (
        !captured
        && (EditorKeys.Command(_event, EditorKeys.Mac) || !_editing.TakesKey)
        && EditorKeys.IsEnter(_event.keyCode)
      )
        Close(true);
      else if (!captured && !_editing.TakesKey && KeypadViewModel.TryKeyboard(_event, _editing, out char key))
        Press(key);
    }
  }

  public void Close(bool save)
  {
    if (!IsOpen)
      return;
    if (save && (!_picker.Commit() || _editing.Problem != null))
    {
      _editing.FaceProblem();
      Render();
      _dock.Alarm();
      _frame.ViewModel.Notice(L("표시된 칸의 값을 확인해 주세요.", "Check the highlighted input."));
      return;
    }
    if (save && _editing.Typed)
      _slot.Write(_editing.Root.Clone());
    _editing.Deactivate();
    _picker.Dispose();
    _picker = null;
    _frame.Dispose();
    _frame = null;
    _dockPanel = null;
    _dock = null;
    _slot = null;
    _preview = null;
  }

  private void Preview()
  {
    string result = _editing.Problem == null ? _entries.Result(_slot.Key, _editing.Root, _session.Host.Values) : "";
    _preview.text = string.IsNullOrEmpty(result) ? "—" : result;
    _nextPreview = Time.unscaledTime + .15f;
  }

  private void Render()
  {
    if (!IsOpen)
      return;
    Preview();
    _dock.Show(_slot.Key, _name, null);
    if (_dock.Method.Value != DockMethod.Color)
    {
      if (_picker.Visible)
        _picker.Hide();
      return;
    }
    Rect area = _dockPanel.MethodArea;
    _picker.UseCompact(area.width, area.height);
    OverlayPiece picked = _editing.SelectedPiece;
    OverlayColorSettings color = picked is { Kind: OverlayPieceKind.Value, Value: OverlayValueId.HighlightColor }
      ? OverlayColorSettings.HighlightColor()
      : OverlayColorSettings.Custom(picked?.Text ?? "#FFFFFF");
    _picker.ShowSource(
      _name,
      color,
      choice =>
      {
        _editing.SetColor(
          choice.Highlight
            ? OverlayPiece.ValuePiece(OverlayValueId.HighlightColor)
            : OverlayPiece.ColorPiece(choice.Hex)
        );
        Preview();
        _dock.Show(_slot.Key, _name, null);
      },
      gradient: false
    );
    ColorPickerPlacement.PlaceOnKeypad(_picker, _dockPanel);
  }

  public void Press(char key)
  {
    if (key == '\b')
      _editing.Erase();
    else
      _editing.Press(key);
    Render();
  }

  public void Pick(OverlayValueDefinition value)
  {
    if (_editing.Drop(_editing.Slot, value) == FormulaDropResult.Refused)
      _dock.Alarm();
    Render();
  }

  private void Edit(System.Action change)
  {
    if (!IsOpen)
      return;
    change();
    Render();
  }

  public void SelectAt(IReadOnlyList<FormulaStep> route, int index) => Edit(() => _editing.SelectAt(route, index));

  public void Words(string words) => Edit(() => _editing.SetText(words));

  public void Switch(bool value) => Edit(() => _editing.SetBool(value));

  public void Point(OverlayGrowth point) => Edit(() => _editing.SetPoint(point));

  public void Key(string name) => Edit(() => _editing.SetKey(name));

  public void SetSlot(int slot, double number) => Edit(() => _editing.SetSlot(slot, number));

  public void Enter(int slot) => Edit(() => _editing.Enter(slot));

  public void EnterInner(int slot, int inner) => Edit(() => _editing.Enter(slot, inner));

  public void Hop(int slot) => Edit(() => _editing.Hop(slot));

  public void Leave() => Edit(() => _editing.LeaveFolded());

  public void HopInside(int slot) => Edit(() => _editing.HopInside(slot));

  public void LeaveInside() => Edit(() => _editing.LeaveInside());

  public void SetFunction(string key) => Edit(() => _editing.SetFunction(key));

  public void Grow() => Edit(_editing.Grow);

  public void Shrink(int slot) => Edit(() => _editing.Shrink(slot));

  public void Remove() => Edit(() => _editing.Remove());
}
