using System;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Text;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.Ui.ColorPicker;
using Element.Presentation.Ui.Theme;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.Parts.ColorPicker;

/// <summary>
/// A color as a variable: one color (picked by hand, or the highlight
/// color), or a condition giving colors. The dock opens it like any field
/// (<see cref="Slot"/>) while its picker is open, and the picker is the
/// input method of the color piece picked in the dock: it shows that color
/// and its changes go to it. With nothing but a gradient, the picker edits
/// the gradient itself.
/// </summary>
internal sealed class ColorCases
{
  /// <summary>The dock's key for a color.</summary>
  public const string Key = "color";

  private readonly ColorPickerPanel _picker;
  private readonly Func<OverlayColorSettings> _color;
  private readonly Action<OverlayColorSettings> _write;
  private readonly Action _render;
  private OverlayPiece _shown;
  private int _shownDepth = -1;
  private bool _onCase;

  /// <param name="color">The color edited: the selection's, the fill or the border.</param>
  /// <param name="write">Stores a new color; the owner keeps the change for undo.</param>
  /// <param name="type">What the color edited must give now: a fill also takes images (paint); a plain color by default.</param>
  /// <param name="gradients">Whether the color edited can be a gradient now; always by default.</param>
  public ColorCases(
    ColorPickerPanel picker,
    Func<OverlayColorSettings> color,
    Action<OverlayColorSettings> write,
    Action render,
    Func<OverlayValueType> type = null,
    Func<bool> gradients = null
  )
  {
    _picker = picker;
    _color = color;
    _write = write;
    _render = render;
    Slot = new FormulaSlot(Key, type ?? (() => OverlayValueType.Color), Read, Write, gradients);
  }

  /// <summary>How the dock reads and writes the color.</summary>
  public FormulaSlot Slot { get; }

  private Action<OverlayValueDefinition> _pick;
  private Action _toImage,
    _toGradient;

  /// <summary>
  /// Puts a value where the dock puts values (the screen's own way): the
  /// picker offers a picture or a gradient through it, where the place takes one.
  /// </summary>
  public Action<OverlayValueDefinition> Pick
  {
    get => _pick;
    set
    {
      _pick = value;
      _toImage = value == null ? null : () => value(OverlayValueCatalog.Get(OverlayValueId.MakeImage));
      _toGradient = value == null ? null : () => value(OverlayValueCatalog.Get(OverlayValueId.MakeGradient));
    }
  }

  /// <summary>The picker shows a color piece inside a condition, not the color as a whole.</summary>
  public bool OnCase => _onCase;

  /// <summary>What the column's back row says while the picker shows a color inside a condition.</summary>
  public static string CaseTitle => L("조건 안의 색", "Color in the condition");

  /// <summary>The owner showed the color as a whole in the picker again.</summary>
  public void ShowingOwn()
  {
    _onCase = false;
    _shown = null;
    _shownDepth = -1;
    if (_picker.Picker != null)
    {
      _picker.Picker.ShowsOther = false;
      _picker.Picker.Resting = false;
    }
  }

  /// <summary>
  /// After every change: the picker shows the color piece picked in the dock
  /// and edits it. A color that is one piece, or a gradient, is edited as a
  /// whole (<paramref name="showOwn"/>); with something else picked (a
  /// condition), the picker waits, saying how to pick a color.
  /// </summary>
  public void Follow(FormulaEditing editing, Action showOwn)
  {
    UiColorPicker picker = _picker.Picker;
    if (picker == null)
      return;
    bool open = picker.Visible && editing.Active && editing.Slot?.Key == Key;
    // What else the place takes, offered under the picker: a picture (a fill), a gradient (a whole color).
    Offer(picker, open && editing.Kind == OverlayValueType.Paint && editing.CanDrop(OverlayValueCatalog.Get(OverlayValueId.MakeImage)) ? _toImage : null,
      open && editing.CanDrop(OverlayValueCatalog.Get(OverlayValueId.MakeGradient)) && !(_color()?.IsGradient ?? false) ? _toGradient : null);
    if (!open)
      return;
    OverlayPiece piece = editing.SelectedPiece;
    int depth = editing.Path.Count;
    bool whole = depth == 1 && (editing.Root.Count == 0 || (editing.Root.Count == 1 && IsColor(editing.Root[0])));
    if (whole)
    {
      if (_onCase || _shown != null)
      {
        ShowingOwn();
        showOwn();
      }
      return;
    }
    if (piece != null && IsColor(piece))
    {
      if (!_onCase || _shown == null || !_shown.SameAs(piece) || _shownDepth != depth)
        ShowPiece(editing, piece, depth);
      return;
    }
    // An empty place for a color: the picker is its input method, and the first color picked goes in.
    if (
      piece == null
      && editing.Working.IsEmpty
      && (editing.Kind == OverlayValueType.Color || editing.Kind == OverlayValueType.Paint)
    )
    {
      if (!_onCase || _shown == null || _shownDepth != depth)
        ShowPiece(editing, OverlayPiece.ColorPiece("#FFFFFF"), depth);
      return;
    }
    if (_shown != null || !_onCase)
      ShowWaiting();
  }

  // Sets what the picker offers only when it changed, so nothing is drawn again for nothing.
  private static void Offer(UiColorPicker picker, Action image, Action gradient)
  {
    if (picker.Model.FillWithImage != image)
      picker.Model.FillWithImage = image;
    if (picker.Model.ToGradient != gradient)
      picker.Model.ToGradient = gradient;
  }

  // The picker on one color piece: highlight or custom, solid, with the color's own opacity.
  private void ShowPiece(FormulaEditing editing, OverlayPiece piece, int depth)
  {
    _onCase = true;
    _shown = piece.Clone();
    _shownDepth = depth;
    float alpha = _color()?.Alpha ?? 1;
    OverlayColorSettings shown =
      piece.Kind == OverlayPieceKind.Color
        ? OverlayColorSettings.Custom(piece.Text, alpha)
        : OverlayColorSettings.HighlightColor(alpha);
    _picker.NewSession();
    _picker.Picker.ShowsOther = true;
    _picker.Picker.Resting = false;
    _picker.Picker.ShowSource(
      CaseTitle,
      shown,
      picked =>
      {
        OverlayPiece given = picked.Highlight
          ? OverlayPiece.ValuePiece(OverlayValueId.HighlightColor)
          : OverlayPiece.ColorPiece(picked.Hex ?? "#FFFFFF");
        _shown = given.Clone();
        editing.SetColor(given);
        _render();
      },
      gradient: false
    );
  }

  // Nothing to pick a color for: the picker rests, and the picked piece's own input method shows in its place.
  private void ShowWaiting()
  {
    _onCase = true;
    _shown = null;
    _shownDepth = -1;
    _picker.Picker.Resting = true;
  }

  /// <summary>The color shown now, as a swatch for the dock's result.</summary>
  public string Result(IOverlayNumberSource samples)
  {
    OverlayColorSettings color = _color();
    Color shown = OverlayTextComposer.Resolve(
      color,
      UiTheme.Accent,
      null,
      samples,
      OverlayTextComposer.Cases(color),
      out _
    );
    // The line shows it as its swatch beside its code.
    return "#" + ColorUtility.ToHtmlStringRGB(shown);
  }

  // The color as a variable: its own pieces, or its plain color as one piece; a gradient reads as 그라데이션.
  private OverlayVariable Read()
  {
    OverlayColorSettings color = _color();
    if (color == null)
      return new OverlayVariable();
    if (!string.IsNullOrEmpty(color.Formula))
      return OverlayVariable.Parse(color.Formula);
    if (color.IsImage)
      return new OverlayVariable(OverlayPiece.ImagePiece(color.Image));
    if (color.IsGradient)
      return new OverlayVariable(OverlayPiece.ValuePiece(OverlayValueId.MakeGradient));
    return new OverlayVariable(
      color.Highlight ? OverlayPiece.ValuePiece(OverlayValueId.HighlightColor) : OverlayPiece.ColorPiece(color.Hex)
    );
  }

  // One color piece is the plain color again; anything more keeps the plain color underneath.
  private void Write(OverlayVariable variable)
  {
    // 그라데이션 as it reads: the gradient itself is changed in the picker.
    if (
      variable.Count == 1
      && variable[0].Kind == OverlayPieceKind.Value
      && variable[0].Value == OverlayValueId.MakeGradient
    )
      return;
    OverlayColorSettings color = (_color() ?? new OverlayColorSettings()).Clone();
    if (variable.Count == 1 && IsColor(variable[0]))
    {
      color.Formula = string.Empty;
      color.Gradient = null;
      color.Image = string.Empty;
      color.Highlight = variable[0].Kind == OverlayPieceKind.Value;
      if (!color.Highlight)
        color.Hex = variable[0].Text;
    }
    // One image picked is the fill's own image.
    else if (variable.Count == 1 && variable[0].Kind == OverlayPieceKind.Image && variable[0].Text.Length > 0)
    {
      color.Formula = string.Empty;
      color.Gradient = null;
      color.Image = variable[0].Text;
    }
    else
      color.Formula = variable.Serialize();
    _write(color);
  }

  private static bool IsColor(OverlayPiece piece) =>
    piece.Kind == OverlayPieceKind.Color
    || (piece.Kind == OverlayPieceKind.Value && OverlayValueCatalog.Get(piece.Value).IsColor);
}
