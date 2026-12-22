using Element.Application.Images;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Images;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Localization;
using Element.Presentation.Overlay.Images;
using Element.Presentation.Overlay.Text;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.Dock.Images;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.OverlayEditor.Parts.Property;
using Element.Presentation.Ui.Theme;
using UnityEngine;
using T = Element.Presentation.Localization.Strings.ShapeEditor;

namespace Element.Presentation.OverlayEditor.ShapeEditor;

/// <summary>
/// A fill that is an image, as its input method edits it: the picture
/// picked, uploading files to the Images folder, how the picture sits in its
/// box, and its style fields: the two flips and keeping the picture's ratio
/// (true or false) and the tint (a color). Each style field is a variable
/// like any: it opens in the dock, takes values and conditions, and done,
/// the dock comes back to the image.
/// </summary>
internal sealed class ShapeImage : IImageLibraryActions
{
  public const string FlipAcrossKey = "image-flip-x",
    FlipDownKey = "image-flip-y",
    KeepRatioKey = "keep-ratio";

  private readonly IShapeEditorActions _editor;
  private readonly IShapeEditorContext _context;
  private readonly FormulaEditing _editing;
  private readonly OverlayImages _images;
  private readonly EditorHistory<OverlayShapeSettings> _history;
  private readonly ShapeColors _colors;
  private readonly FormulaSlot _flipAcross,
    _flipDown,
    _keepRatio;
  private PropertyButtonViewModel _flipAcrossRow,
    _flipDownRow,
    _keepRatioRow,
    _tintRow;

  public ShapeImage(
    IShapeEditorActions editor,
    IShapeEditorContext context,
    FormulaEditing editing,
    OverlayImages images,
    EditorHistory<OverlayShapeSettings> history,
    ShapeColors colors
  )
  {
    _editor = editor;
    _context = context;
    _editing = editing;
    _images = images;
    _history = history;
    _colors = colors;
    _flipAcross = new FormulaSlot(
      FlipAcrossKey,
      OverlayValueType.Bool,
      () => Read(FlipAcrossKey),
      v => Write(FlipAcrossKey, v)
    );
    _flipDown = new FormulaSlot(
      FlipDownKey,
      OverlayValueType.Bool,
      () => Read(FlipDownKey),
      v => Write(FlipDownKey, v)
    );
    _keepRatio = new FormulaSlot(
      KeepRatioKey,
      OverlayValueType.Bool,
      () => Read(KeepRatioKey),
      v => Write(KeepRatioKey, v)
    );
  }

  /// <summary>The fill is an image now: its own, or one its conditions give.</summary>
  public bool Holds => OverlayImageUse.Holds(_context.Shape?.Fill);

  /// <summary>What the line says the image's style fields belong to.</summary>
  public static string Whose => Strings.Common.Image;

  /// <summary>Whether <paramref name="key"/> is one of the image's true-or-false fields.</summary>
  public static bool Owns(string key) => key == FlipAcrossKey || key == FlipDownKey || key == KeepRatioKey;

  /// <summary>The dock's way to a style field; null for another key.</summary>
  public FormulaSlot Slot(string key) =>
    key switch
    {
      FlipAcrossKey => _flipAcross,
      FlipDownKey => _flipDown,
      KeepRatioKey => _keepRatio,
      _ => null,
    };

  /// <summary>A style field's name on the line.</summary>
  public static string Name(string key) =>
    key switch
    {
      FlipAcrossKey => T.Image.FlipHorizontal,
      FlipDownKey => T.Image.FlipVertical,
      _ => T.Image.KeepRatio,
    };

  /// <summary>The style tab's fields: the flips, the ratio and the tint, each shown as what it holds.</summary>
  public PropertyButtonViewModel[] BuildFields()
  {
    _flipAcrossRow = new PropertyButtonViewModel(
      "Flip across",
      Name(FlipAcrossKey),
      () => _editor.Activate(FlipAcrossKey),
      field: OverlayValueType.Bool
    );
    _flipDownRow = new PropertyButtonViewModel(
      "Flip down",
      Name(FlipDownKey),
      () => _editor.Activate(FlipDownKey),
      field: OverlayValueType.Bool
    );
    _keepRatioRow = new PropertyButtonViewModel(
      "Keep ratio",
      Name(KeepRatioKey),
      () => _editor.Activate(KeepRatioKey),
      field: OverlayValueType.Bool
    );
    _tintRow = new PropertyButtonViewModel(
      "Image tint",
      T.Image.Tint,
      _colors.OpenTint,
      opens: true,
      field: OverlayValueType.Color
    );
    return new[] { _flipAcrossRow, _flipDownRow, _keepRatioRow, _tintRow };
  }

  /// <summary>The input method shows the fit and each style field as the shape has it now, the open one lit.</summary>
  public void ShowLook(InputDockViewModel dock, string open)
  {
    OverlayColorSettings fill = _context.Shape?.Fill;
    dock.Images?.ShowLook(fill?.ImageFit ?? OverlayImageFit.Fit);
    if (_tintRow == null)
      return;
    ShowSwitch(_flipAcrossRow, FlipAcrossKey, open);
    ShowSwitch(_flipDownRow, FlipDownKey, open);
    ShowSwitch(_keepRatioRow, KeepRatioKey, open);
    OverlayColorSettings tint = fill?.Tint();
    Color shown =
      tint == null ? Color.white
      : tint.Highlight ? UiTheme.Accent
      : OverlayTextComposer.ParseHex(tint.Hex);
    _tintRow.ShowField(
      FieldChips.Of(tint, shown, null),
      _colors.Picker != null && _colors.Picker.Visible && _colors.ForTint
    );
  }

  private void ShowSwitch(PropertyButtonViewModel row, string key, string open)
  {
    OverlayVariable shown = open == key && _editing.Active ? _editing.Root : Read(key);
    row.ShowField(shown, "", open == key);
  }

  // ---- The true-or-false fields ----

  private OverlayVariable Read(string key)
  {
    OverlayShapeSettings shape = _context.Shape;
    OverlayColorSettings fill = shape.Fill ?? new OverlayColorSettings();
    (string formula, bool plain) = key switch
    {
      FlipAcrossKey => (fill.ImageFlipXFormula, fill.ImageFlipX),
      FlipDownKey => (fill.ImageFlipYFormula, fill.ImageFlipY),
      _ => (shape.KeepRatioFormula, shape.KeepRatio),
    };
    return string.IsNullOrEmpty(formula)
      ? new OverlayVariable(OverlayPiece.BoolPiece(plain))
      : OverlayVariable.Parse(formula);
  }

  // A plain 참 or 거짓 is the switch itself; anything more (a condition) is kept as its variable.
  private void Write(string key, OverlayVariable variable)
  {
    _history.Remember(key);
    OverlayShapeSettings shape = _context.Shape;
    OverlayColorSettings fill = shape.Fill;
    bool plain = variable.Count == 1 && variable[0].Kind == OverlayPieceKind.Bool;
    bool value = plain && variable[0].Bool;
    string formula = plain ? string.Empty : variable.Serialize();
    switch (key)
    {
      case FlipAcrossKey when fill != null:
        if (plain)
          fill.ImageFlipX = value;
        fill.ImageFlipXFormula = formula;
        break;
      case FlipDownKey when fill != null:
        if (plain)
          fill.ImageFlipY = value;
        fill.ImageFlipYFormula = formula;
        break;
      case KeepRatioKey:
        // Turned on, the box takes the picture's ratio, its width staying; the height then follows it.
        if (plain && value && (!shape.KeepRatio || !string.IsNullOrEmpty(shape.KeepRatioFormula)))
          TakePictureRatio(shape);
        if (plain)
          shape.KeepRatio = value;
        shape.KeepRatioFormula = formula;
        break;
    }
  }

  private void TakePictureRatio(OverlayShapeSettings shape)
  {
    OverlayImage picture = _images?.Get(_colors.PictureShown);
    if (picture == null || !picture.Ready || picture.Width <= 0)
      return;
    shape.Height = Mathf.Max(1, shape.Width * picture.Height / picture.Width);
    shape.HeightFormula = string.Empty;
  }

  // ---- The picture list ----

  public void PickImage(string name)
  {
    OverlayPiece picked = _editing.Active ? _editing.SelectedPiece : null;
    if (picked == null || picked.Kind != OverlayPieceKind.Image)
      return;
    _editing.SetImage(name);
    _editor.Render();
  }

  public void AddImageFiles()
  {
    IOverlayImageLibrary library = _images?.Library;
    if (library == null)
      return;
    OverlayImageImport added = library.ImportFiles(T.Image.UploadTitle);
    if (added.Unreadable.Count > 0 || added.TooLarge.Count > 0 || added.Failed.Count > 0)
      _editor.Refuse();
    if (added.Added.Count > 0)
      PickImage(added.Added[0]);
    else
      _editor.Render();
  }

  public void OpenImagesFolder() => _images?.Library?.OpenFolder();

  /// <summary>One of the fit keys: the picture sits so in its box, a step of its own to undo.</summary>
  public void PickFit(OverlayImageFit fit)
  {
    OverlayColorSettings fill = _context.Shape.Fill;
    if (fill == null || fill.ImageFit == fit)
      return;
    _history.Break();
    _history.Remember((string)null);
    fill.ImageFit = fit;
    _history.Break();
    _editor.Render();
  }
}
