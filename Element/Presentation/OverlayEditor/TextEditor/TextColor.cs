using System;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Localization;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Text;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.ColorPicker;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.OverlayEditor.Parts.Inspector;
using Element.Presentation.OverlayEditor.Parts.Property;
using Element.Presentation.Ui.ColorPicker;
using Element.Presentation.Ui.Theme;
using TMPro;
using UnityEngine;
using T = Element.Presentation.Localization.Strings.TextEditor;

namespace Element.Presentation.OverlayEditor.TextEditor;

/// <summary>
/// The text's color: the bar's button with a swatch of the selection's
/// color (or the whole text's), and the color picker right above the
/// keypad, which carries the color's opacity as a number the dock types.
/// While the picker is open the dock points at the color's cases
/// (<see cref="ColorCases"/>): "X-Accuracy = 100 then ● Highlight".
/// </summary>
internal sealed class TextColor
{
  private readonly IEditorActions _editor;
  private readonly ITextEditorContext _context;
  private readonly TextDocumentEditing _text;
  private readonly TextFormulas _formulas;
  private readonly TextGradient _gradient;
  private readonly OverlayValues _values;
  private readonly ColorPickerPanel _picker;
  private readonly OverlayGradientFormulas _swatchFormulas = new();
  private readonly OverlayResolvedGradient _swatchGradient = new();
  private PropertyButtonViewModel _colorButton,
    _opacityButton;
  private Color _shown = Color.white;
  private OverlayResolvedGradient _shownGradient;

  public TextColor(
    IEditorActions editor,
    ITextEditorContext context,
    TextDocumentEditing text,
    TextFormulas formulas,
    TextGradient gradient,
    OverlayValues values,
    TMP_FontAsset font,
    Func<bool> reduceMotion
  )
  {
    _editor = editor;
    _context = context;
    _text = text;
    _formulas = formulas;
    _gradient = gradient;
    _values = values;
    _picker = new ColorPickerPanel(
      font,
      reduceMotion,
      () => _text.Remember(false),
      () => _context.Frame != null,
      // Its numbers go with it.
      () =>
        _formulas.Field == TextFormulas.OpacityKey
        || _formulas.Field == TextShadow.OpacityKey
        || TextGradient.IsKey(_formulas.Field),
      _editor.CloseOpen,
      _editor.Render
    );
    OpacitySlot = new FormulaSlot(TextFormulas.OpacityKey, OverlayValueType.Number, ReadOpacity, WriteOpacity);
    // One set of cases, as a shape's picker has: it reads and writes the color the picker is on.
    Cases = new ColorCases(
      _picker,
      () => ForShadow ? _text.Shadow.Color : _text.RangeColor(),
      color =>
      {
        if (ForShadow)
          WriteShadowColor(color);
        else
          WriteColor(color);
      },
      _editor.Render,
      gradients: () => !ForShadow
    );
  }

  /// <summary>The color's cases, which the dock types while the picker is open: the letters' or the shadow's.</summary>
  public ColorCases Cases { get; }

  /// <summary>Whether the picker shows the shadow's color rather than the letters'.</summary>
  public bool ForShadow { get; private set; }

  /// <summary>The picker's opacity edits the color it shows.</summary>
  public string OpacityKey => ForShadow ? TextShadow.OpacityKey : TextFormulas.OpacityKey;

  /// <summary>The dock points at the color's cases: the picker is open and no number of its is typed.</summary>
  public bool CasesOpen => _picker.Picker != null && _picker.Picker.Visible;

  public UiColorPicker Picker => _picker.Picker;

  public OpacityFieldView Opacity => _picker.Opacity;

  /// <summary>The bar's Text color button; made by <see cref="BuildButton"/>.</summary>
  public PropertyButtonViewModel Button => _colorButton;

  /// <summary>What the open picker colors, as the column's back row names it.</summary>
  public string Title { get; private set; } = "";

  /// <summary>The color the picker belongs to, as the dock names it: the selection's or the text's.</summary>
  public string OwnTitle { get; private set; } = "";

  /// <summary>How the keypad reads and writes the picker's opacity.</summary>
  public FormulaSlot OpacitySlot { get; }

  public PropertyButtonViewModel BuildButton() =>
    _colorButton = new PropertyButtonViewModel(
      "Text color",
      T.Color,
      OpenPicker,
      opens: true,
      field: OverlayValueType.Color
    );

  /// <summary>The column's opacity field; made by <see cref="BuildOpacityButton"/>.</summary>
  public PropertyButtonViewModel OpacityButton => _opacityButton;

  public PropertyButtonViewModel BuildOpacityButton() =>
    _opacityButton = new PropertyButtonViewModel(
      "Text opacity",
      Strings.Common.Paint.Opacity,
      () => _formulas.Activate(TextFormulas.OpacityKey),
      field: OverlayValueType.Number
    );

  /// <summary>The opacity field: what it holds and what that works out to in percent.</summary>
  public void ShowOpacityButton()
  {
    bool active = _formulas.Edits(TextFormulas.OpacityKey, out OverlayVariable typed);
    OverlayVariable alpha = typed ?? ReadOpacity();
    double percent = _formulas.Result(alpha, _text.RangeColor().Alpha * 100);
    _opacityButton.ShowField(alpha, FormulaFieldView.Number(percent) + " %", active);
  }

  /// <summary>The picker over the controls, with its opacity as a number.</summary>
  public void BuildPicker(EditorFramePanel screen)
  {
    _picker.Build(screen.Frame);
    _picker.BuildOpacity(screen.Ui, () => _formulas.Activate(OpacityKey));
  }

  /// <summary>The color picker opens right above the keypad, in its column.</summary>
  public void LayOutAbove(InputDockPanel dock) => _picker.LayOutAbove(dock);

  public void DisposePicker() => _picker.Dispose();

  private void OpenPicker() => Open(false);

  /// <summary>The shadow's color takes the picker; the same row again puts it away.</summary>
  public void OpenShadow() => Open(true);

  // The same row closes its picker; the other color's row moves it over.
  private void Open(bool shadow)
  {
    _editor.CloseOpen();
    UiColorPicker picker = _picker.Picker;
    if (picker.Visible && ForShadow == shadow)
    {
      picker.Hide();
      _editor.Render();
      return;
    }
    // Another color: the dock reads it afresh, not the pieces of the one before.
    if (ForShadow != shadow)
      _formulas.Editing.Deactivate();
    ForShadow = shadow;
    // Opened, its first change is a new undo step, as a shape's picker does.
    _picker.NewSession();
    ShowOwn();
    _editor.Render();
  }

  private void ShowOwn()
  {
    if (ForShadow)
      ShowShadow();
    else
      ShowRange();
  }

  /// <summary>
  /// The open picker goes on with a new selection, or with the whole text
  /// once nothing is selected: it shows that color, and its first change is
  /// a new undo step.
  /// </summary>
  public void Retarget()
  {
    UiColorPicker picker = _picker.Picker;
    if (picker == null || !picker.Visible)
      return;
    _picker.NewSession();
    // The shadow is the whole text's, whatever is selected; it shows again as undo left it.
    ShowOwn();
  }

  /// <summary>
  /// After every change: the picker edits a case's color while the formula
  /// being typed ends in one, and the range's own color otherwise.
  /// </summary>
  public void Follow()
  {
    Cases.Follow(_formulas.Editing, ShowOwn);
    if (Cases.OnCase)
      Title = ColorCases.CaseTitle;
  }

  // The color the dock made, for the whole range: one undo step with the picker's changes.
  private void WriteColor(OverlayColorSettings color)
  {
    _picker.RememberChange();
    _text.Range(out int start, out int end);
    _text.SetColor(start, end, color);
  }

  // The shadow's color the dock made: one undo step with the picker's changes.
  private void WriteShadowColor(OverlayColorSettings color)
  {
    _picker.RememberChange();
    _text.Shadow.Color = color;
  }

  // The picker on the shadow's color: solid colors only. One picked for a shadow
  // nobody sees yet starts half see-through.
  private void ShowShadow()
  {
    UiColorPicker picker = _picker.Picker;
    Cases.ShowingOwn();
    Title = OwnTitle = Strings.Common.Shadow.Color;
    picker.ExternalOpacity = true;
    picker.ShowSource(
      Title,
      _text.Shadow.Color,
      color =>
      {
        OverlayShadowSettings shadow = _text.Shadow;
        bool hidden = shadow.Color.Alpha <= 0 && string.IsNullOrEmpty(shadow.Color.AlphaFormula);
        shadow.Color = _picker.Changed(
          shadow.Color,
          color,
          _formulas.Field == TextShadow.OpacityKey,
          _formulas.Editing
        );
        if (hidden && shadow.Color.Alpha <= 0 && _formulas.Field != TextShadow.OpacityKey)
          shadow.Color.Alpha = .5f;
        _editor.Render();
      },
      false,
      false
    );
  }

  // The picker on the range's color: the selection's, or the whole text's.
  private void ShowRange()
  {
    UiColorPicker picker = _picker.Picker;
    Cases.ShowingOwn();
    Title = OwnTitle = _text.HasSelection ? T.SelectedColor : T.Color;
    picker.ExternalOpacity = true;
    picker.ShowSource(
      Title,
      _text.RangeColor(),
      color =>
      {
        _text.Range(out int start, out int end);
        _text.SetColor(
          start,
          end,
          _picker.Changed(_text.RangeColor(), color, _formulas.Field == TextFormulas.OpacityKey, _formulas.Editing)
        );
        _editor.Render();
      }
    );
  }

  /// <summary>The picker in the property column from the tool's top, above the keypad.</summary>
  public void Place(InputDockPanel dock, InspectorPanel inspector) =>
    _picker.Place(dock, inspector.ToolTop, typing: _formulas.Field != null);

  public void ShowButton() =>
    _colorButton.ShowField(FieldChips.Of(_text.RangeColor(), _shown, _shownGradient), Picker.Visible && !ForShadow);

  /// <summary>The range's color in the bar's button: its swatch, or its gradient.</summary>
  public void ShowSwatch()
  {
    OverlayColorSettings color = _text.RangeColor();
    _swatchFormulas.Compile(color);
    bool gradient = _swatchFormulas.Resolve(color, UiTheme.Accent, _values.WithSamples, 1, 1, _swatchGradient);
    // A condition shows the color it gives for the examples.
    Color shown = OverlayTextComposer.Resolve(
      color,
      UiTheme.Accent,
      null,
      _values.WithSamples,
      OverlayTextComposer.Cases(color),
      out _
    );
    _shown = shown;
    _shownGradient = gradient ? _swatchGradient : null;
  }

  // The picker's opacity shows its result like the size.
  public void ShowOpacity()
  {
    if (!Picker.Visible)
      return;
    if (ForShadow)
    {
      bool open = _formulas.Edits(TextShadow.OpacityKey, out OverlayVariable held);
      OverlayColorSettings shadow = _text.Shadow.Color;
      OverlayVariable shown = held ?? OpacityFieldView.Read(shadow);
      Opacity.Show(shown, _formulas.Result(shown, shadow.Alpha * 100), shadow.Alpha, open);
      return;
    }
    bool opacity = _formulas.Edits(TextFormulas.OpacityKey, out OverlayVariable typed);
    OverlayVariable alpha = typed ?? ReadOpacity();
    OverlayColorSettings color = _text.RangeColor();
    Opacity.Show(
      alpha,
      _formulas.Result(alpha, color.Alpha * 100),
      _gradient.PickedStop(color)?.Alpha ?? color.Alpha,
      opacity
    );
  }

  // A picked gradient color has its own opacity.
  private OverlayVariable ReadOpacity() =>
    _gradient.PickedStop(_text.RangeColor()) != null
      ? _gradient.ReadStop(false)
      : OpacityFieldView.Read(_text.RangeColor());

  private void WriteOpacity(OverlayVariable formula)
  {
    if (_gradient.PickedStop(_text.RangeColor()) != null)
    {
      _gradient.WriteStop(false, formula);
      return;
    }
    _text.RememberFormula(TextFormulas.OpacityKey);
    _text.Range(out int start, out int end);
    OverlayColorSettings color = OpacityFieldView.Write(_text.RangeColor(), formula);
    if (start < end)
      _text.Document.SetAlpha(start, end, color.Alpha, color.AlphaFormula);
    else
      _text.PendingColor = color;
  }
}
