using System;
using System.Globalization;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Localization;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Text;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts.ColorPicker;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.OverlayEditor.Parts.Property;
using Element.Presentation.Ui.Theme;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.TextEditor;

/// <summary>
/// The whole text's 그림자 in the column's Shadow group: its color (the
/// color picker, through <see cref="TextColor"/>), its opacity, its fall →
/// and ↓, its thickness and its blur. The numbers are percent of the
/// letters' size: the letters' distance field reaches a tenth of it
/// altogether, so a fall of 10% is as far as a shadow goes with nothing else.
/// </summary>
internal sealed class TextShadow
{
  /// <summary>The fields' keys in the dock.</summary>
  public const string OpacityKey = "shadow-opacity",
    XKey = "shadow-x",
    YKey = "shadow-y",
    SizeKey = "shadow-size",
    BlurKey = "shadow-blur";

  private const float MostFall = 100,
    MostSpread = 100;

  private readonly TextDocumentEditing _text;
  private readonly TextFormulas _formulas;
  private readonly OverlayValues _values;
  private readonly OverlayShadowResolver _resolver = new();
  private PropertyButtonViewModel _color,
    _opacity,
    _place,
    _x,
    _y,
    _size,
    _blur;

  public TextShadow(TextDocumentEditing text, TextFormulas formulas, OverlayValues values)
  {
    _text = text;
    _formulas = formulas;
    _values = values;
  }

  /// <summary>Whether <paramref name="key"/> is one of the shadow's numbers.</summary>
  public static bool Owns(string key) =>
    key == OpacityKey || key == XKey || key == YKey || key == SizeKey || key == BlurKey;

  /// <summary>What the dock's line calls the field <paramref name="key"/>; null for another.</summary>
  public static string Name(string key) =>
    key switch
    {
      OpacityKey => Strings.Common.Shadow.Opacity,
      XKey => Strings.Common.Shadow.OffsetX,
      YKey => Strings.Common.Shadow.OffsetY,
      SizeKey => Strings.Common.Shadow.Thickness,
      BlurKey => Strings.Common.Shadow.BlurName,
      _ => null,
    };

  /// <summary>The dock's way to read and write the field <paramref name="key"/>; null for another.</summary>
  public FormulaSlot Slot(string key) =>
    Owns(key) ? new FormulaSlot(key, OverlayValueType.Number, () => Read(key), formula => Write(key, formula)) : null;

  /// <summary>The shadow as the text draws it now, with the editor's examples.</summary>
  public OverlayShadowLook Look()
  {
    _resolver.Compile(_text.Shadow);
    return _resolver.Resolve(_text.Shadow, _values.WithSamples, UiTheme.Accent);
  }

  // ---- The column's rows ----

  /// <summary>The Shadow group's rows: color, opacity, offset, thickness and blur.</summary>
  public PropertyButtonViewModel[] BuildButtons(Action openColor)
  {
    _color = new PropertyButtonViewModel(
      "Text shadow",
      Strings.Common.Paint.Color,
      openColor,
      opens: true,
      field: OverlayValueType.Color
    );
    _color.Section.Value = Strings.Common.Paint.Shadow;
    _opacity = new PropertyButtonViewModel(
      "Text shadow opacity",
      Strings.Common.Paint.Opacity,
      () => _formulas.Activate(OpacityKey),
      field: OverlayValueType.Number
    );
    _x = new PropertyButtonViewModel(
      "Text shadow x",
      "→",
      () => _formulas.Activate(XKey),
      field: OverlayValueType.Number
    );
    _y = new PropertyButtonViewModel(
      "Text shadow y",
      "↓",
      () => _formulas.Activate(YKey),
      field: OverlayValueType.Number
    );
    _place = new PropertyButtonViewModel(
      "Text shadow offset",
      Strings.Common.Shadow.Offset,
      () => _formulas.Activate(XKey),
      field: OverlayValueType.Number,
      parts: new[] { _x, _y }
    );
    _size = new PropertyButtonViewModel(
      "Text shadow size",
      Strings.Common.Measure.Thickness,
      () => _formulas.Activate(SizeKey),
      field: OverlayValueType.Number
    );
    _blur = new PropertyButtonViewModel(
      "Text shadow blur",
      Strings.Common.Shadow.Blur,
      () => _formulas.Activate(BlurKey),
      field: OverlayValueType.Number
    );
    return new[] { _color, _opacity, _place, _size, _blur };
  }

  /// <summary>
  /// The rows show what they hold and what that works out to; the color row is
  /// lit while <paramref name="pickerOpen"/>, the open number's while the dock has it.
  /// </summary>
  public void ShowButtons(bool pickerOpen)
  {
    if (_color == null)
      return;
    OverlayShadowLook look = Look();
    _color.ShowField(FieldChips.Of(_text.Shadow.Color, look.Color, null), pickerOpen);
    Show(_opacity, OpacityKey);
    Show(_x, XKey);
    Show(_y, YKey);
    Show(_size, SizeKey);
    Show(_blur, BlurKey);
  }

  private void Show(PropertyButtonViewModel row, string key)
  {
    bool active = _formulas.Edits(key, out OverlayVariable typed);
    OverlayVariable held = typed ?? Read(key);
    row.ShowField(held, Result(key, held), active);
  }

  /// <summary>What the field <paramref name="key"/> holding <paramref name="held"/> works out to, as the line says it.</summary>
  public string Result(string key, OverlayVariable held)
  {
    if (held == null || held.IsEmpty)
      return "";
    return held.TryNumber(_values.WithSamples, out double number, out _)
      ? Math.Round(number, 1).ToString(CultureInfo.InvariantCulture) + " %"
      : "";
  }

  // ---- Reading and writing ----

  private OverlayVariable Read(string key)
  {
    OverlayShadowSettings shadow = _text.Shadow;
    return key switch
    {
      OpacityKey => OpacityFieldView.Read(shadow.Color),
      XKey => Number(shadow.XFormula, shadow.X),
      YKey => Number(shadow.YFormula, shadow.Y),
      SizeKey => Number(shadow.SizeFormula, shadow.Size),
      BlurKey => Number(shadow.BlurFormula, shadow.Blur),
      _ => new OverlayVariable(),
    };
  }

  private static OverlayVariable Number(string formula, float shown) =>
    string.IsNullOrEmpty(formula)
      ? OverlayVariable.FromNumber(Mathf.Round(shown * 10) / 10)
      : OverlayVariable.Parse(formula);

  // A plain number replaces any formula; a formula keeps the number underneath.
  private void Write(string key, OverlayVariable formula)
  {
    _text.RememberFormula(key);
    OverlayShadowSettings shadow = _text.Shadow;
    if (key == OpacityKey)
    {
      shadow.Color = OpacityFieldView.Write(shadow.Color, formula);
      return;
    }
    bool plain = formula.IsPlainNumber(out double value);
    string text = plain ? "" : formula.Serialize();
    float number = (float)value;
    switch (key)
    {
      case XKey:
        if (plain)
          shadow.X = Mathf.Clamp(number, -MostFall, MostFall);
        shadow.XFormula = text;
        break;
      case YKey:
        if (plain)
          shadow.Y = Mathf.Clamp(number, -MostFall, MostFall);
        shadow.YFormula = text;
        break;
      case SizeKey:
        if (plain)
          shadow.Size = Mathf.Clamp(number, 0, MostSpread);
        shadow.SizeFormula = text;
        break;
      case BlurKey:
        if (plain)
          shadow.Blur = Mathf.Clamp(number, 0, MostSpread);
        shadow.BlurFormula = text;
        break;
    }
  }
}
