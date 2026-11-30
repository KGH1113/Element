using System;
using Element.Application.Images;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Images;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Images;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.Dock.Images;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.OverlayEditor.Parts.Property;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.ShapeEditor;

/// <summary>
/// A fill that is an image: the picture list (its input method), adding
/// files to the Images folder, the fit field, and the first picture of a
/// new image setting its box to the picture's own shape.
/// </summary>
internal sealed class ShapeImage : IImageLibraryActions
{
  /// <summary>The dock's key for the fit.</summary>
  public const string FitKey = "fit";

  // A new image's box takes its picture's size, its longer side at most this many units.
  private const float StartSide = 320;

  private readonly IShapeEditorActions _editor;
  private readonly IShapeEditorContext _context;
  private readonly FormulaEditing _editing;
  private readonly OverlayImages _images;
  private readonly EditorHistory<OverlayShapeSettings> _history;
  private PropertyButtonViewModel _fitButton;

  // The picture a new image's box waits to take the size of, once it is read; null for none.
  private string _sizeTo;
  private bool _sized;

  public ShapeImage(
    IShapeEditorActions editor,
    IShapeEditorContext context,
    FormulaEditing editing,
    OverlayImages images,
    EditorHistory<OverlayShapeSettings> history
  )
  {
    _editor = editor;
    _context = context;
    _editing = editing;
    _images = images;
    _history = history;
  }

  public OverlayImages Images => _images;

  /// <summary>The column's fit row, there while the fill is an image; made by <see cref="BuildFit"/>.</summary>
  public PropertyButtonViewModel FitButton => _fitButton;

  /// <summary>The fill is an image now: its own, one its conditions give, or one yet to be picked.</summary>
  public bool Holds => OverlayImageUse.Holds(_context.Shape?.Fill);

  /// <summary>The editor opened <paramref name="isNew"/>ly: a new image's box follows its first picture.</summary>
  public void Opened(bool sizeToFirstPicture)
  {
    _sizeTo = null;
    _sized = !sizeToFirstPicture;
  }

  public PropertyButtonViewModel BuildFit() =>
    _fitButton = new PropertyButtonViewModel(
      "Image fit",
      L("맞춤", "Fit"),
      () => _editor.Activate(FitKey),
      opens: true,
      fieldGlyph: TypeMarks.ImageGlyph
    );

  /// <summary>The fit row says the fit; lit while it is open. It and the tint step out while the fill is a color.</summary>
  public void ShowRows(PropertyButtonViewModel tint, bool open)
  {
    bool holds = Holds;
    _fitButton.Shown.Value = holds;
    if (tint != null)
      tint.Shown.Value = holds;
    _fitButton.ShowField(
      new FieldChip("fit", FitName(_context.Shape.Fill?.ImageFit ?? OverlayImageFit.Fit), OverlayValueType.Any)
      {
        Glyph = TypeMarks.ImageGlyph,
      },
      open
    );
  }

  /// <summary>The fit open in the dock: three keys, each drawing the picture shown now as that fit would.</summary>
  public void ShowFit(InputDockViewModel dock, OverlayImage shown)
  {
    OverlayImageFit fit = _context.Shape.Fill?.ImageFit ?? OverlayImageFit.Fit;
    dock.ShowChoice(DockMethod.Fit, L("채우기", "Fill"), L("맞춤", "Fit"), TypeMarks.ImageGlyph, FitName(fit));
    dock.Fit?.Show(fit, shown?.Thumbnail);
  }

  /// <summary>One of the three keys: the image sits so in its box, a step of its own to undo.</summary>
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

  public static string FitName(OverlayImageFit fit) =>
    fit switch
    {
      OverlayImageFit.Fill => L("채우기", "Fill"),
      OverlayImageFit.Stretch => L("늘리기", "Stretch"),
      _ => L("맞추기", "Fit"),
    };

  // ---- The picture list ----

  public void PickImage(string name)
  {
    OverlayPiece picked = _editing.Active ? _editing.SelectedPiece : null;
    if (picked == null || picked.Kind != OverlayPieceKind.Image)
      return;
    _editing.SetImage(name);
    if (!_sized && _sizeTo == null)
      _sizeTo = name;
    _editor.Render();
  }

  public void AddImageFiles()
  {
    IOverlayImageLibrary library = _images?.Library;
    if (library == null)
      return;
    OverlayImageImport added = library.ImportFiles(L("이미지 추가", "Add images"));
    if (added.Unreadable.Count > 0 || added.TooLarge.Count > 0 || added.Failed.Count > 0)
      _editor.Refuse();
    if (added.Added.Count > 0)
      PickImage(added.Added[0]);
    else
      _editor.Render();
  }

  public void OpenImagesFolder() => _images?.Library?.OpenFolder();

  /// <summary>
  /// Once the first picture of a new image is read, its box takes the
  /// picture's shape (one step with the pick); false while it still waits.
  /// </summary>
  public bool SizeToPicture()
  {
    if (_sized || _sizeTo == null || _images == null)
      return false;
    OverlayImage image = _images.Get(_sizeTo);
    if (image == null || image.Status == OverlayImageStatus.Loading)
      return false;
    _sized = true;
    _sizeTo = null;
    if (!image.Ready)
      return false;
    OverlayImageFitting.StartSize(image.Width, image.Height, StartSide, out float width, out float height);
    OverlayShapeSettings shape = _context.Shape;
    float scale = Math.Max(.01f, _context.ElementScale);
    shape.Width = width / scale;
    shape.Height = height / scale;
    shape.WidthFormula = shape.HeightFormula = string.Empty;
    return true;
  }
}
