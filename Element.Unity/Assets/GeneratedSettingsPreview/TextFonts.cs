using Element.Configuration.Overlay;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.OverlayEditor.Parts.Property;
using Element.Presentation.Ui.ColorPicker;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Popovers;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.TextEditor
{

/// <summary>
/// Fonts: like size and color, a font goes to the selected characters, or to
/// the whole text when nothing is selected. The font is an input space of
/// its own type: it holds a font, or a function that gives fonts (a
/// condition, steps, pick). Its input method is the font list, which stands
/// in the dock where the keypad does while a font is what the dock has
/// picked. Each pick shows on the text at once.
/// </summary>
internal sealed class TextFonts
{
  private const int FontLabelLength = 18;

  private readonly IEditorActions _editor;
  private readonly ITextEditorContext _context;
  private readonly TextDocumentEditing _text;
  private readonly TextColor _color;
  private readonly TextFormulas _formulas;
  private PropertyButtonViewModel _fontButton;
  private UiFontPopover _fontPopover;

  public TextFonts(
    IEditorActions editor,
    ITextEditorContext context,
    TextDocumentEditing text,
    TextColor color,
    TextFormulas formulas
  )
  {
    _editor = editor;
    _context = context;
    _text = text;
    _color = color;
    _formulas = formulas;
    Slot = new FormulaSlot(TextFormulas.FontKey, OverlayValueType.Font, Read, Write);
  }

  /// <summary>How the dock reads and writes the font.</summary>
  public FormulaSlot Slot { get; }

  public bool Visible => _fontPopover?.Visible ?? false;

  /// <summary>The font list; made by <see cref="Build"/>.</summary>
  public IPopover Popover => _fontPopover;

  /// <summary>The font search has the keyboard.</summary>
  public bool IsTyping => _fontPopover.IsTyping;

  public bool Contains(Vector2 screen) => _fontPopover.Contains(screen);

  /// <summary>The bar's Font button; made by <see cref="BuildButton"/>.</summary>
  public PropertyButtonViewModel Button => _fontButton;

  public PropertyButtonViewModel BuildButton() =>
    _fontButton = new PropertyButtonViewModel(
      "Text font",
      L("폰트", "Font"),
      () => _formulas.Activate(TextFormulas.FontKey),
      field: OverlayValueType.Font
    );

  public void Build(EditorFramePanel screen, OverlayFonts fonts, bool reduceMotion)
  {
    // Whoever closes it redraws the bar; the next session is its own undo step.
    _fontPopover = new UiFontPopover(screen.Ui, screen.Frame, fonts, reduceMotion, PickFont, bare: true)
    {
      // It stands in the input method's place, which is smaller than a popover.
      Compact = true,
    };
  }

  public void Tick() => _fontPopover.Tick();

  public void Hide() => _fontPopover?.Hide();

  /// <summary>
  /// The font list shows while a font is what the dock has picked
  /// (<paramref name="shown"/>), marking that font; it goes away otherwise.
  /// </summary>
  public void Follow(bool shown)
  {
    if (_fontPopover == null)
      return;
    if (!shown)
    {
      if (_fontPopover.Visible)
        _fontPopover.Hide();
      return;
    }
    string current = PickedFont();
    if (_fontPopover.Visible)
    {
      _fontPopover.SetCurrent(current);
      return;
    }
    UiColorPicker picker = _color.Picker;
    if (picker.Visible)
      picker.Hide();
    // The dock names the list; it needs no title of its own.
    _fontPopover.Show("", current, L("기본 폰트", "Default font"), DefaultFontName(_context.Element.Fonts));
  }

  /// <summary>
  /// The open font field goes on with a new selection, or with the whole
  /// text once nothing is selected: it reads that part's font afresh, and its
  /// next pick is an undo step of its own.
  /// </summary>
  public void Retarget()
  {
    if (!_formulas.Edits(TextFormulas.FontKey, out _))
      return;
    _text.BreakFormula();
    _formulas.Editing.Deactivate();
    _formulas.Sync();
    if (Visible)
      _fontPopover.SetCurrent(PickedFont());
  }

  // The font the dock has picked: a font piece's, or the range's own when none is picked yet.
  private string PickedFont()
  {
    FormulaEditing editing = _formulas.Editing;
    if (editing.Active && editing.SelectedPiece is { Kind: OverlayPieceKind.Font } piece)
      return piece.Text;
    string font = _text.RangeFont();
    return Overlay.Text.OverlayTextComposer.IsFontFormula(font) ? null : font;
  }

  // A font picked in the list goes to the font the dock has picked, or in as one where none is.
  private void PickFont(string key)
  {
    FormulaEditing editing = _formulas.Editing;
    if (!editing.Active || !_formulas.Edits(TextFormulas.FontKey, out _))
      return;
    editing.SetFont(OverlayFontKey.Normalize(key));
    _editor.Render();
  }

  // What the font holds: a function that gives fonts, the font itself, or nothing where the range mixes fonts.
  private OverlayVariable Read()
  {
    string font = _text.RangeFont();
    if (font == null)
      return new OverlayVariable();
    return Overlay.Text.OverlayTextComposer.IsFontFormula(font)
      ? OverlayVariable.Parse(font)
      : new OverlayVariable(OverlayPiece.FontPiece(font));
  }

  // One font saves as its key; a function that gives fonts as itself.
  private void Write(OverlayVariable formula)
  {
    _text.RememberFormula(TextFormulas.FontKey);
    string font =
      formula.Count == 1 && formula[0].Kind == OverlayPieceKind.Font
        ? OverlayFontKey.Normalize(formula[0].Text)
        : formula.Serialize();
    _text.Range(out int start, out int end);
    if (start < end)
      _text.Document.SetFont(start, end, font);
    else
      _text.PendingFont = font;
  }

  /// <summary>The bar names the range's font, or the function that gives it, lit while the dock has it.</summary>
  public void ShowButton()
  {
    bool active = _formulas.Edits(TextFormulas.FontKey, out OverlayVariable typed);
    OverlayVariable held = typed ?? Read();
    if (held.Count == 1 && held[0].Kind == OverlayPieceKind.Function)
      _fontButton.ShowField(held, "", active);
    else
      _fontButton.ShowField(new FieldChip("font", FontLabel(), OverlayValueType.Font) { Bare = true }, active);
  }

  private string FontLabel()
  {
    string font = PickedFont() ?? _text.RangeFont();
    if (font == null)
      return L("여러 개", "Mixed");
    if (font.Length == 0)
      return L("기본", "Default");
    string name = OverlayFonts.DisplayName(font);
    return name.Length > FontLabelLength ? name.Substring(0, FontLabelLength - 1).TrimEnd() + "…" : name;
  }

  internal static string DefaultFontName(OverlayFonts fonts) =>
    fonts == null || fonts.DefaultKey.Length == 0
      ? L("메이플스토리", "MapleStory")
      : OverlayFonts.DisplayName(fonts.DefaultKey);

  // Where the dock draws an input method: the list is the font field's.
  public void Place(InputDockPanel dock)
  {
    if (_fontPopover == null || !_fontPopover.Visible || dock == null)
      return;
    Rect place = dock.MethodArea;
    _fontPopover.Place(place.x, place.y, place.width, place.height);
    _fontPopover.Root.SetAsLastSibling();
  }
}

}
