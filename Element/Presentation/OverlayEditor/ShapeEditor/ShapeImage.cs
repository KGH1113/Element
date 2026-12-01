using Element.Application.Images;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Images;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Images;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.Dock.Images;
using Element.Presentation.OverlayEditor.Parts.Formula;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.ShapeEditor;

/// <summary>
/// A fill that is an image, as its input method edits it: the picture
/// picked, adding files to the Images folder, how the image sits in its box
/// and the tint, which opens the tint's color in the same place.
/// </summary>
internal sealed class ShapeImage : IImageLibraryActions
{
  private readonly IShapeEditorActions _editor;
  private readonly IShapeEditorContext _context;
  private readonly FormulaEditing _editing;
  private readonly OverlayImages _images;
  private readonly EditorHistory<OverlayShapeSettings> _history;
  private readonly ShapeColors _colors;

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
  }

  /// <summary>The fill is an image now: its own, or one its conditions give.</summary>
  public bool Holds => OverlayImageUse.Holds(_context.Shape?.Fill);

  /// <summary>The input method shows the fit and the tint as the fill has them now.</summary>
  public void ShowLook(InputDockViewModel dock, Color tint)
  {
    OverlayColorSettings fill = _context.Shape?.Fill;
    dock.Images?.ShowLook(fill?.ImageFit ?? OverlayImageFit.Fit, tint);
  }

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
    OverlayImageImport added = library.ImportFiles(L("이미지 추가", "Add images"));
    if (added.Unreadable.Count > 0 || added.TooLarge.Count > 0 || added.Failed.Count > 0)
      _editor.Refuse();
    if (added.Added.Count > 0)
      PickImage(added.Added[0]);
    else
      _editor.Render();
  }

  public void OpenImagesFolder() => _images?.Library?.OpenFolder();

  /// <summary>One of the fit keys: the image sits so in its box, a step of its own to undo.</summary>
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

  /// <summary>The tint key: the tint's color takes the input method's place; Esc or Enter comes back to the image.</summary>
  public void OpenTint() => _colors.OpenTint();
}
