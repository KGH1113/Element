using System;
using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Shape;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.ColorPicker;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.OverlayEditor.Parts.Grow;
using Element.Presentation.OverlayEditor.Parts.Place;
using Element.Presentation.OverlayEditor.Parts.Property;
using Element.Presentation.OverlayEditor.Parts.Storage;
using Element.Presentation.Ui.Graphics;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;
using NVector2 = System.Numerics.Vector2;

namespace Element.Presentation.OverlayEditor.ShapeEditor;

/// <summary>
/// The numbers of the shape the input dock types: W, H, the border width,
/// each corner's rounding, the picked color's opacity and its gradient's
/// numbers. Knows which one is open and the formula being typed there,
/// reads and writes them by key, and says when a typed number had to be
/// brought into range.
/// </summary>
internal sealed class ShapeNumbers
{
  public const float MaximumSize = 10000,
    MaximumStroke = 100;

  public const string StrokeKey = "stroke";

  /// <summary>The shadow's numbers: its fall → and ↓, its thickness and its blur, in pixels as drawn.</summary>
  public const string ShadowXKey = "shadow-x",
    ShadowYKey = "shadow-y",
    ShadowSizeKey = "shadow-size",
    ShadowBlurKey = "shadow-blur";

  /// <summary>How far a shadow falls, grows or softens at most, in pixels as drawn.</summary>
  public const float MaximumShadow = 500;

  private readonly IShapeEditorActions _editor;
  private readonly IShapeEditorContext _context;
  private readonly OverlayValues _values;
  private readonly EditorHistory<OverlayShapeSettings> _history;
  private readonly FormulaEditing _editing = new();
  private ShapeGradient _gradient;
  private GrowFrom _grow;
  private ShapeImage _image;
  private PropertyButtonViewModel _strokeWidth;
  private PropertyButtonViewModel _shadowPlace,
    _shadowX,
    _shadowY,
    _shadowSize,
    _shadowBlur;
  private FormulaSlot _slot;

  public ShapeNumbers(
    IShapeEditorActions editor,
    IShapeEditorContext context,
    OverlayValues values,
    EditorHistory<OverlayShapeSettings> history
  )
  {
    _editor = editor;
    _context = context;
    _values = values;
    _history = history;
  }

  /// <summary>The key of the number open in the dock; null with none.</summary>
  public string Field { get; set; }

  public FormulaEditing Editing => _editing;

  /// <summary>The bar's Border width button; made by <see cref="BuildStrokeWidth"/>.</summary>
  public PropertyButtonViewModel StrokeWidth => _strokeWidth;

  /// <summary>The gradient reads and writes its own numbers; the grow point and the image's switches are fields of their own types.</summary>
  /// <summary>The element's 이동 and 보이기, which open in the dock like the column's other fields.</summary>
  public void UsePlace(ElementPlace place) => _place = place;

  /// <summary>The element's storages, whose fields open here too.</summary>
  public void UseStorages(ElementStorages storages) => _storages = storages;

  private ElementStorages _storages;

  private ElementPlace _place;

  public void Use(ShapeGradient gradient, GrowFrom grow, ShapeImage image)
  {
    _gradient = gradient;
    _grow = grow;
    _image = image;
  }

  public PropertyButtonViewModel BuildStrokeWidth() =>
    _strokeWidth = new PropertyButtonViewModel(
      "Border width",
      L("두께", "Width"),
      () => _editor.Activate(StrokeKey),
      field: OverlayValueType.Number
    );

  /// <summary>The shadow's 위치 row: → and ↓ side by side.</summary>
  public PropertyButtonViewModel BuildShadowPlace()
  {
    _shadowX = new PropertyButtonViewModel(
      "Shadow x",
      "→",
      () => _editor.Activate(ShadowXKey),
      field: OverlayValueType.Number
    );
    _shadowY = new PropertyButtonViewModel(
      "Shadow y",
      "↓",
      () => _editor.Activate(ShadowYKey),
      field: OverlayValueType.Number
    );
    return _shadowPlace = new PropertyButtonViewModel(
      "Shadow place",
      L("위치", "Offset"),
      () => _editor.Activate(ShadowXKey),
      field: OverlayValueType.Number,
      parts: new[] { _shadowX, _shadowY }
    );
  }

  public PropertyButtonViewModel BuildShadowSize() =>
    _shadowSize = new PropertyButtonViewModel(
      "Shadow size",
      L("두께", "Thickness"),
      () => _editor.Activate(ShadowSizeKey),
      field: OverlayValueType.Number
    );

  public PropertyButtonViewModel BuildShadowBlur() =>
    _shadowBlur = new PropertyButtonViewModel(
      "Shadow blur",
      L("흐림", "Blur"),
      () => _editor.Activate(ShadowBlurKey),
      field: OverlayValueType.Number
    );

  /// <summary>The shadow's number rows, like the border width's.</summary>
  public void ShowShadow()
  {
    ShowNumber(_shadowX, ShadowXKey);
    ShowNumber(_shadowY, ShadowYKey);
    ShowNumber(_shadowSize, ShadowSizeKey);
    ShowNumber(_shadowBlur, ShadowBlurKey);
  }

  /// <summary>The shadow's number rows, which go while an image fill draws no shadow.</summary>
  public PropertyButtonViewModel[] ShadowRows => new[] { _shadowPlace, _shadowSize, _shadowBlur };

  private void ShowNumber(PropertyButtonViewModel row, string key)
  {
    if (row == null)
      return;
    OverlayVariable shown = Shown(key);
    row.ShowField(
      shown,
      shown.IsEmpty ? "" : FormulaFieldView.Number(Result(shown, Plain(key))) + Unit(key),
      Field == key
    );
  }

  /// <summary>
  /// Points the keypad at the open number; with none, at <paramref name="otherwise"/>
  /// (the open picker's color) or lets it rest.
  /// </summary>
  public void Sync(FormulaSlot otherwise = null) => _editing.Activate(Field == null ? otherwise : Slot(Field));

  /// <summary>The keypad's way to read and write the number of <paramref name="key"/>.</summary>
  public FormulaSlot Slot(string key)
  {
    if (key == GrowFrom.Key)
      return _grow.Slot;
    if (_place?.Slot(key) is { } placed)
      return placed;
    if (_storages?.Slot(key) is { } stored)
      return stored;
    FormulaSlot image = _image?.Slot(key);
    if (image != null)
      return image;
    if (_slot == null || _slot.Key != key)
      _slot = new FormulaSlot(key, OverlayValueType.Number, () => Read(key), formula => Write(key, formula));
    return _slot;
  }

  /// <summary>
  /// The number of <paramref name="key"/> kept underneath its formula, as
  /// shown: what shows when none of its cases holds. NaN for a gradient's numbers.
  /// </summary>
  public double Plain(string key)
  {
    OverlayShapeSettings shape = _context.Shape;
    float scale = _context.ElementScale;
    return Kind(key, out int index) switch
    {
      ShapeMeasures.WidthKey => shape.Width * scale,
      ShapeMeasures.HeightKey => shape.Height * scale,
      StrokeKey => shape.StrokeWidth * scale,
      ShapeMeasures.RotationKey => shape.Rotation,
      "fill-opacity" => (shape.Fill?.Alpha ?? 1) * 100,
      "stroke-opacity" => (shape.Stroke?.Alpha ?? 1) * 100,
      ShapeColors.ShadowOpacity => ShapeColors.ShadowOf(shape).Color.Alpha * 100,
      ShadowXKey => ShapeColors.ShadowOf(shape).X * scale,
      ShadowYKey => ShapeColors.ShadowOf(shape).Y * scale,
      ShadowSizeKey => ShapeColors.ShadowOf(shape).Size * scale,
      ShadowBlurKey => ShapeColors.ShadowOf(shape).Blur * scale,
      "radius" when index >= 0 && index < shape.Points.Count => shape.Points[index].Radius * scale,
      _ => double.NaN,
    };
  }

  private static string Unit(string key)
  {
    string kind = Kind(key, out _);
    return kind.EndsWith("opacity") || kind.EndsWith("position") ? "%"
      : kind.EndsWith("angle") || kind == ShapeMeasures.RotationKey ? "°"
      : " px";
  }

  // ---- Reading and writing ----

  public OverlayVariable Read(string key)
  {
    OverlayVariable gradient = _gradient.Read(Kind(key, out _));
    if (gradient != null)
      return gradient;
    OverlayShapeSettings shape = _context.Shape;
    float scale = _context.ElementScale;
    switch (Kind(key, out int index))
    {
      case ShapeMeasures.WidthKey:
        return Number(shape.WidthFormula, shape.Width * scale);
      case ShapeMeasures.HeightKey:
        return Number(shape.HeightFormula, shape.Height * scale);
      case StrokeKey:
        return Number(shape.StrokeWidthFormula, shape.StrokeWidth * scale);
      case ShapeMeasures.RotationKey:
        return Number(shape.RotationFormula, shape.Rotation);
      case "fill-opacity":
        return OpacityFieldView.Read(shape.Fill);
      case "stroke-opacity":
        return OpacityFieldView.Read(shape.Stroke);
      case ShapeColors.ShadowOpacity:
        return OpacityFieldView.Read(ShapeColors.ShadowOf(shape).Color);
      case ShadowXKey:
        return Number(ShapeColors.ShadowOf(shape).XFormula, ShapeColors.ShadowOf(shape).X * scale);
      case ShadowYKey:
        return Number(ShapeColors.ShadowOf(shape).YFormula, ShapeColors.ShadowOf(shape).Y * scale);
      case ShadowSizeKey:
        return Number(ShapeColors.ShadowOf(shape).SizeFormula, ShapeColors.ShadowOf(shape).Size * scale);
      case ShadowBlurKey:
        return Number(ShapeColors.ShadowOf(shape).BlurFormula, ShapeColors.ShadowOf(shape).Blur * scale);
      case "radius" when index >= 0 && index < shape.Points.Count:
        return Number(shape.Points[index].RadiusFormula, shape.Points[index].Radius * scale);
      default:
        return new OverlayVariable();
    }
  }

  private static OverlayVariable Number(string formula, float shown) =>
    string.IsNullOrEmpty(formula)
      ? OverlayVariable.FromNumber(Mathf.Round(shown * 10) / 10)
      : OverlayVariable.Parse(formula);

  // A plain number replaces any formula; a formula keeps the number underneath.
  private void Write(string key, OverlayVariable formula)
  {
    _history.Remember(key);
    if (_gradient.Write(Kind(key, out _), formula))
      return;
    OverlayShapeSettings shape = _context.Shape;
    float scale = _context.ElementScale;
    bool plain = formula.IsPlainNumber(out double value);
    string text = plain ? "" : formula.Serialize();
    float number = (float)value;
    switch (Kind(key, out int index))
    {
      case ShapeMeasures.WidthKey:
        if (plain)
        {
          float ratio = Ratio(shape);
          shape.Width = Mathf.Clamp(number, 1, MaximumSize) / scale;
          // Kept in ratio, the height goes with it.
          if (shape.KeepRatio)
            shape.Height = Mathf.Max(1 / scale, shape.Width * ratio);
        }
        shape.WidthFormula = text;
        break;
      case ShapeMeasures.HeightKey:
        // Kept in ratio, a typed height sets the width that gives it; a height of its own lets go of the ratio.
        if (shape.KeepRatio && !plain)
          shape.KeepRatio = false;
        if (plain)
        {
          float ratio = Ratio(shape);
          shape.Height = Mathf.Clamp(number, 1, MaximumSize) / scale;
          if (shape.KeepRatio)
          {
            shape.Width = Mathf.Max(1 / scale, shape.Height / ratio);
            shape.WidthFormula = string.Empty;
          }
        }
        shape.HeightFormula = text;
        break;
      case StrokeKey:
        if (plain)
          shape.StrokeWidth = Mathf.Clamp(number, 0, MaximumStroke) / scale;
        shape.StrokeWidthFormula = text;
        break;
      case ShapeMeasures.RotationKey:
        if (plain)
          shape.Rotation = Mathf.Clamp(number, -3600, 3600);
        shape.RotationFormula = text;
        break;
      case "fill-opacity":
        shape.Fill = OpacityFieldView.Write(shape.Fill, formula);
        break;
      case "stroke-opacity":
        shape.Stroke = OpacityFieldView.Write(shape.Stroke, formula);
        break;
      case ShapeColors.ShadowOpacity:
        ShapeColors.ShadowOf(shape).Color = OpacityFieldView.Write(ShapeColors.ShadowOf(shape).Color, formula);
        break;
      case ShadowXKey:
        if (plain)
          ShapeColors.ShadowOf(shape).X = Mathf.Clamp(number, -MaximumShadow, MaximumShadow) / scale;
        ShapeColors.ShadowOf(shape).XFormula = text;
        break;
      case ShadowYKey:
        if (plain)
          ShapeColors.ShadowOf(shape).Y = Mathf.Clamp(number, -MaximumShadow, MaximumShadow) / scale;
        ShapeColors.ShadowOf(shape).YFormula = text;
        break;
      case ShadowSizeKey:
        if (plain)
          ShapeColors.ShadowOf(shape).Size = Mathf.Clamp(number, 0, MaximumShadow) / scale;
        ShapeColors.ShadowOf(shape).SizeFormula = text;
        break;
      case ShadowBlurKey:
        if (plain)
          ShapeColors.ShadowOf(shape).Blur = Mathf.Clamp(number, 0, MaximumShadow) / scale;
        ShapeColors.ShadowOf(shape).BlurFormula = text;
        break;
      case "radius" when index >= 0 && index < shape.Points.Count:
        if (plain)
        {
          List<NVector2> corners = new();
          OverlayShapeGeometry.Corners(shape, corners);
          shape.Points[index].Radius = OverlayShapeGeometry.ClampRadius(corners, index, number / scale);
        }
        shape.Points[index].RadiusFormula = text;
        break;
    }
  }

  // Height over width, as the plain numbers have it.
  private static float Ratio(OverlayShapeSettings shape) => shape.Width > 0 ? shape.Height / shape.Width : 1;

  /// <summary>What a key edits, before its colon; a corner's index after it.</summary>
  public static string Kind(string key, out int index)
  {
    index = -1;
    int colon = key?.IndexOf(':') ?? -1;
    if (colon < 0)
      return key;
    int.TryParse(key.Substring(colon + 1), out index);
    return key.Substring(0, colon);
  }

  // ---- The dock ----

  /// <summary>Leaves the open field; a number out of its range was already brought into it.</summary>
  public void Finish()
  {
    if (Field == null)
      return;
    Field = null;
    _editing.Deactivate();
  }

  public void KeypadPress(char key)
  {
    if (_context.Frame == null)
      return;
    // The keypad's backspace takes back one step, as the keyboard's does: a digit, a letter, an operator, a value.
    if (key == '\b')
      _editing.Erase();
    else
      _editing.Press(key);
    _editor.Render();
  }

  /// <summary>지우기: the picked piece is taken out, a step of its own to undo.</summary>
  public void Remove()
  {
    _history.Break();
    _editing.Remove();
    _history.Break();
  }

  /// <summary>Backspace on the keyboard: one step of what was put in is taken back.</summary>
  public void Erase()
  {
    if (_context.Frame == null)
      return;
    _editing.Erase();
    _editor.Render();
  }

  /// <summary>
  /// Enter: what is open is done, from however deep inside it, once it fits
  /// its field. Until then it is refused, and the dock goes out to where
  /// what is in the way shows.
  /// </summary>
  public void FinishEditing()
  {
    if (_editing.Active && _editing.Problem != null)
    {
      _editing.FaceProblem();
      _editor.Refuse();
      return;
    }
    _editor.CloseOpen();
    _editor.Render();
  }

  /// <summary>Back (Esc): one step out of the slot the dock is in; false when it is in none.</summary>
  public bool LeaveSlot()
  {
    if (!_editing.Active || !_editing.Leave())
      return false;
    _editor.Render();
    return true;
  }

  /// <summary>The strip's back: out of the function folded over the input method.</summary>
  public void LeaveFolded()
  {
    if (_editing.Active && _editing.LeaveFolded())
      _editor.Render();
  }

  /// <summary>Out of the slot of the function opened up around the input method.</summary>
  public void LeaveInside()
  {
    if (_editing.Active && _editing.LeaveInside())
      _editor.Render();
  }

  /// <summary>Straight into another slot of the function opened up around the input method.</summary>
  public void HopInside(int slot)
  {
    if (_editing.Active && _editing.HopInside(slot))
      _editor.Render();
  }

  /// <summary>Straight into another slot of the function the dock is inside.</summary>
  public void HopSlot(int slot)
  {
    if (_editing.Active && _editing.Hop(slot))
      _editor.Render();
  }

  /// <summary>The dock goes into slot <paramref name="slot"/> of the picked function.</summary>
  public void EnterSlot(int slot)
  {
    if (!_editing.Active || !_editing.CanEnter(slot))
      return;
    _editing.Enter(slot);
    _editor.Render();
  }

  /// <summary>The dock goes into row <paramref name="slot"/> of the picked comparison list, then into slot <paramref name="inner"/> of its comparison.</summary>
  public void EnterInnerSlot(int slot, int inner)
  {
    if (!_editing.Active || !_editing.CanEnter(slot))
      return;
    _editing.Enter(slot, inner);
    _editor.Render();
  }

  /// <summary>A value picked in the dock joins or replaces the open number's formula.</summary>
  public void PickValue(OverlayValueDefinition value)
  {
    if (_context.Frame == null)
      return;
    if (!_editing.Active)
      return;
    if (_editing.Drop(_editing.Slot, value) == FormulaDropResult.Refused)
      Refuse(value);
    _editor.Render();
  }

  /// <summary><paramref name="value"/> can't go where it was put.</summary>
  public void Refuse(OverlayValueDefinition value) => _editor.Refuse();

  /// <summary>The open number's name in the dock.</summary>
  public string Name(string key) =>
    ShapeImage.Owns(key) ? ShapeImage.Name(key)
    : key == GrowFrom.Key ? L("기준점", "Grow from")
    : ElementPlace.Owns(key) ? ElementPlace.Name(key)
    : ElementStorages.Owns(key) ? _storages.Name(key)
    : _gradient.Name(Kind(key, out _))
      ?? Kind(key, out int index) switch
      {
        ShapeMeasures.WidthKey => L("너비", "Width"),
        ShapeMeasures.HeightKey => L("높이", "Height"),
        StrokeKey => L("테두리 두께", "Border width"),
        ShapeMeasures.RotationKey => L("회전", "Rotation"),
        "fill-opacity" => L("채우기 불투명도", "Fill opacity"),
        "stroke-opacity" => L("테두리 불투명도", "Border opacity"),
        ShapeColors.ShadowOpacity => L("그림자 불투명도", "Shadow opacity"),
        ShadowXKey => L("그림자 위치 →", "Shadow offset →"),
        ShadowYKey => L("그림자 위치 ↓", "Shadow offset ↓"),
        ShadowSizeKey => L("그림자 두께", "Shadow thickness"),
        ShadowBlurKey => L("그림자 흐림", "Shadow blur"),
        _ => L("꼭짓점 ", "Corner ") + (index + 1) + L(" 둥글기", " rounding"),
      };

  /// <summary>The open number's result as the dock shows it, with its unit.</summary>
  public string ResultText(string key)
  {
    if (key == GrowFrom.Key)
      return _grow.Result(_values.WithSamples, _editing.Active ? _editing.Root : null);
    if (ElementPlace.Owns(key))
      return _place.Result(key, _editing.Active ? _editing.Root : _place.Slot(key).Read(), _values.WithSamples);
    if (ElementStorages.Owns(key))
      return _storages.Result(key, _editing.Active ? _editing.Root : _storages.Slot(key)?.Read(), _values);
    // A switch says itself on its pill.
    if (ShapeImage.Owns(key))
      return null;
    OverlayVariable formula = _editing.Active ? _editing.Root : Read(key);
    if (formula.IsEmpty)
      return null;
    return FormulaFieldView.Number(Result(formula, Plain(key))) + Unit(key);
  }

  /// <summary>What <paramref name="formula"/> works out to with the editor's examples; <paramref name="fallback"/> when nothing (no case holds).</summary>
  public double Result(OverlayVariable formula, double fallback = double.NaN) =>
    formula.TryNumber(_values.WithSamples, out double result, out _) ? result : fallback;

  /// <summary>What the open number of <paramref name="key"/> shows: the formula being typed, or the saved one.</summary>
  public OverlayVariable Shown(string key) => Field == key && _editing.Active ? _editing.Root : Read(key);

  /// <summary>A number shows its result; one worked out from a formula reads in the accent.</summary>
  public void Show(FormulaFieldView field, string key)
  {
    OverlayVariable formula = Shown(key);
    bool computed = !formula.IsPlainNumber(out double plain) && !formula.IsEmpty;
    double shown =
      computed ? Result(formula, Plain(key))
      : formula.IsEmpty ? double.NaN
      : plain;
    field.Set(FormulaFieldView.Number(shown), computed, Field == key);
  }

  /// <summary>The bar's border width, like the other numbers.</summary>
  public void ShowStrokeWidth()
  {
    OverlayVariable stroke = Shown(StrokeKey);
    _strokeWidth.ShowField(
      stroke,
      stroke.IsEmpty ? "" : FormulaFieldView.Number(Result(stroke)) + " px",
      Field == StrokeKey
    );
  }
}
