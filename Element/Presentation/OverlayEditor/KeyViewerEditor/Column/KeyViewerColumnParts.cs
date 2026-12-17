using System;
using System.Linq.Expressions;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.OverlayEditor.ModEditor;
using Element.Presentation.OverlayEditor.Parts.Dock.Images;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;
using Row = Element.Presentation.OverlayEditor.Parts.Inspector.InspectorRowStyle;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// The rows the key viewer column is made of, in the look of every editor's
/// property column (<see cref="Row"/>): a row that opens a page, one that
/// also switches its part on and off, a pair of colors for at rest and
/// pressed, picture buttons, the B/I/U/S letters, a picture and the key a
/// key is bound to. Plain switches, sliders, numbers and choices are
/// ElementUI's controls, drawn as rows by <see cref="ModColumnStyle"/>.
/// </summary>
internal sealed class KeyViewerColumnParts
{
  private const float SwatchButtonHeight = 28,
    PictureSide = 30;

  private static readonly UiColor Rest = UiPalette.Wash(UiPalette.EditorControl, .06f);
  private static readonly UiColor Clear = new Color(0, 0, 0, 0);
  private static readonly UiColor Lit = Color.Lerp(UiPalette.EditorControl, UiPalette.SoftAccent, .34f);

  private readonly KeyViewerColumnViewModel _vm;
  private readonly ModPickerContext _pickers;
  private readonly KeyViewerImagePicker _images;

  /// <param name="images">A key's pictures; null when there is no Images folder.</param>
  public KeyViewerColumnParts(KeyViewerColumnViewModel vm, ModPickerContext pickers, KeyViewerImagePicker images)
  {
    _vm = vm;
    _pickers = pickers;
    _images = images;
  }

  public KeyViewerColumnViewModel VM => _vm;

  public ModPickerContext Pickers => _pickers;

  /// <summary>Whether keys can have pictures here.</summary>
  public bool HasImages => _images != null && _images.Available;

  /// <summary>A two-way link to a picked key's setting; <paramref name="ghost"/>: its ghost's.</summary>
  public Binding<T> Bind<T>(KeyViewerFaceField<T> field, bool ghost)
  {
    KeyViewerColumnEdit edit = _vm.Edit;
    return Binding.Create(() => edit.Get(field, ghost), value => edit.Set(field, ghost, value));
  }

  /// <summary>A whole number setting as the float a slider or a number field moves.</summary>
  public Binding<float> Whole(KeyViewerFaceField<int> field, bool ghost)
  {
    KeyViewerColumnEdit edit = _vm.Edit;
    return Binding.Create(
      () => (float)edit.Get(field, ghost),
      value => edit.Set(field, ghost, Mathf.RoundToInt(value))
    );
  }

  /// <summary>One of an enum's values as the index a picker shows.</summary>
  public Binding<int> Choice<T>(KeyViewerFaceField<T> field, bool ghost)
    where T : Enum
  {
    KeyViewerColumnEdit edit = _vm.Edit;
    return Binding.Create(
      () => Convert.ToInt32(edit.Get(field, ghost)),
      value => edit.Set(field, ghost, (T)Enum.ToObject(typeof(T), value))
    );
  }

  public Binding<float> Notes(KeyViewerNotesField<int> field)
  {
    KeyViewerColumnEdit edit = _vm.Edit;
    return Binding.Create(() => (float)edit.Notes(field), value => edit.SetNotes(field, Mathf.RoundToInt(value)));
  }

  public Binding<bool> Notes(KeyViewerNotesField<bool> field)
  {
    KeyViewerColumnEdit edit = _vm.Edit;
    return Binding.Create(() => edit.Notes(field), value => edit.SetNotes(field, value));
  }

  // ---- Rows that open a page ----

  /// <summary>A row naming a page and what is on it; it opens the page in the column.</summary>
  public View PageRow(KeyViewerColumnPage page, bool ghost, UiIconKind icon, string title, View value, string name)
  {
    KeyViewerColumnViewModel vm = _vm;
    return EnvironmentReader(environment =>
      Button(
          Row.Of(
            Row.Icon(icon, () => Ink(environment.IsEnabled)),
            Row.Name(title, () => Ink(environment.IsEnabled)),
            false,
            value ?? Spacer().Frame(width: 1, height: 1),
            Row.Chevron()
          ),
          () => vm.Open(page, ghost),
          ButtonStyle.Plain
        )
        .ButtonStyle(new ButtonSurfaceStyle(Row.Fill, Row.Radius))
        .Named(name)
    );
  }

  /// <summary>
  /// A part a key has or not (notes, the count, a ghost key): its switch on
  /// the row, and the row opens its page. Switched off, the page's rows read
  /// muted and keep their values.
  /// </summary>
  public View PartRow(
    KeyViewerColumnPage page,
    bool ghost,
    UiIconKind icon,
    string title,
    KeyViewerFaceField<bool> on,
    bool onGhost,
    View value,
    string name
  )
  {
    KeyViewerColumnViewModel vm = _vm;
    KeyViewerColumnEdit edit = _vm.Edit;
    View open = Button(
        Row.Of(
          Row.Icon(icon, () => Colors.Foreground),
          Row.Name(title, () => Colors.Foreground),
          false,
          value ?? Spacer().Frame(width: 1, height: 1),
          // Room for the switch laid over the row, a little before the chevron.
          Spacer().Frame(width: 30 + 10, height: 18),
          Row.Chevron()
        ),
        () => vm.Open(page, ghost),
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(Row.Fill, Row.Radius))
      .Named(name);
    View flip = Button(
        new SwitchIndicator(() => (bool?)edit.Get(on, onGhost), () => true).Padding(new Insets(11, 6, 11, 6)),
        () => edit.Set(on, onGhost, !edit.Get(on, onGhost)),
        ButtonStyle.Plain
      )
      // The switch is what reacts: no light of its own across a slice of the row.
      .ButtonStyle(new ButtonSurfaceStyle(Clear, 0, hovered: Clear, pressed: Clear, selected: Clear, disabled: Clear))
      .Named("Switch " + name);
    return open.Overlay(flip.Padding(new Insets(0, 0, 0, 26)), Alignment.Trailing);
  }

  /// <summary>Words on the right of a row, muted.</summary>
  public static View Value(Expression<Func<string>> text) => Row.Value(text, () => Colors.Muted);

  /// <summary>A color as a small round swatch, for a row's right side.</summary>
  public View Dot(KeyViewerFaceField<KeyViewerColor> color, bool ghost)
  {
    KeyViewerColumnEdit edit = _vm.Edit;
    return new SwatchDot(() => Paint(edit.Get(color, ghost)), () => NoGradient()).Padding(new Insets(0, 4, 0, 0));
  }

  /// <summary>Back to the page under this one, naming this one.</summary>
  public View Back(string title) => Row.Back(() => title, () => _vm.Back, "Page back");

  public static View Heading(string title) =>
    Row.Heading(title).Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading);

  // ---- Colors ----

  /// <summary>
  /// A color at rest and pressed, side by side; each opens Element's color
  /// picker in the column. While the pressed one is picked the canvas shows
  /// the keys held.
  /// </summary>
  public View ColorPair(
    string title,
    KeyViewerFaceField<KeyViewerColor> idle,
    KeyViewerFaceField<KeyViewerColor> active,
    bool ghost,
    string name
  )
  {
    if (!ghost && _vm.Edit.StatCount > 0)
      return ColorRow(title, idle, false, name);
    return HStack(
        0,
        Row.Name(title, () => Colors.Foreground).Padding(new Insets(0, 12 + Row.LeadWidth + 8, 0, 0)),
        Spacer(minLength: 8),
        HStack(
          4,
          Swatch(L("평소", "Idle"), title, idle, ghost, false, name + " idle"),
          Swatch(L("누를 때", "Pressed"), title, active, ghost, true, name + " pressed")
        )
      )
      .Padding(new Insets(0, 0, 0, 6))
      .Frame(maxWidth: float.PositiveInfinity, height: Row.Height)
      .Background(Row.Fill, Row.Radius);
  }

  /// <summary>One color, its swatch and HEX, opening the picker.</summary>
  public View ColorRow(string title, KeyViewerFaceField<KeyViewerColor> color, bool ghost, string name)
  {
    KeyViewerColumnEdit edit = _vm.Edit;
    Binding<KeyViewerColor> binding = Bind(color, ghost);
    return EnvironmentReader(environment =>
      Button(
          Row.Of(
            new SwatchDot(() => Paint(edit.Get(color, ghost)), () => NoGradient()),
            Row.Name(title, () => Ink(environment.IsEnabled)),
            false,
            Row.Value(() => ColorName(edit.Get(color, ghost)), () => Ink(environment.IsEnabled)),
            Row.Chevron()
          ),
          () => OpenColor(title, binding, false),
          ButtonStyle.Plain
        )
        .ButtonStyle(new ButtonSurfaceStyle(Row.Fill, Row.Radius))
        .Named("Color " + name)
    );
  }

  private View Swatch(
    string state,
    string title,
    KeyViewerFaceField<KeyViewerColor> color,
    bool ghost,
    bool pressed,
    string name
  )
  {
    KeyViewerColumnEdit edit = _vm.Edit;
    Binding<KeyViewerColor> binding = Bind(color, ghost);
    string tool = title + " · " + state;
    return EnvironmentReader(environment =>
      Button(
          HStack(
              6,
              UI.Text(state)
                .Font(Font.Caption.Sized(12))
                .Foreground(() => MutedInk(environment.IsEnabled))
                .LineLimit(1),
              new SwatchDot(() => Paint(edit.Get(color, ghost)), () => NoGradient())
            )
            .Padding(new Insets(0, 8, 0, 6))
            .Frame(height: SwatchButtonHeight),
          () => OpenColor(tool, binding, pressed),
          ButtonStyle.Plain
        )
        .ButtonStyle(new ButtonSurfaceStyle(Rest, SwatchButtonHeight / 2))
        .Named("Color " + name)
    );
  }

  private void OpenColor(string title, Binding<KeyViewerColor> color, bool pressed)
  {
    if (_pickers.Column == null)
      return;
    _vm.Pressing(false);
    KeyViewerColor initial = color.Value;
    OverlayColorSettings source = initial.Highlight
      ? OverlayColorSettings.HighlightColor(initial.a)
      : OverlayColorSettings.Custom("#" + ColorUtility.ToHtmlStringRGB(initial.Custom), initial.a);
    _pickers.Column.Open(
      title,
      _ =>
        new ModColorToolView(title, source, (value, linked) => color.Value = new KeyViewerColor(value, linked)).Frame(
          maxWidth: float.PositiveInfinity,
          alignment: Alignment.Top
        )
    );
    if (pressed)
      _vm.Pressing(true);
  }

  // ---- Fonts and pictures ----

  public View FontRow(string title, KeyViewerFaceField<string> font, bool ghost) =>
    ModParts.FontPicker(title, Bind(font, ghost), _pickers);

  /// <summary>
  /// A key's picture for one state: its file name (or that there is none),
  /// opening the Images folder's pictures in the column, the fit under Style.
  /// </summary>
  public View ImageRow(
    string title,
    KeyViewerFaceField<string> image,
    KeyViewerFaceField<OverlayImageFit> fit,
    bool ghost,
    bool pressed,
    string name,
    string tool = null
  )
  {
    KeyViewerColumnEdit edit = _vm.Edit;
    return Button(
        Row.Of(
          Row.Icon(UiIconKind.Image, () => Colors.Foreground),
          Row.Name(title, () => Colors.Foreground),
          false,
          Row.Value(() => ImageName(edit.Get(image, ghost)), () => Colors.Muted),
          Row.Chevron()
        ),
        () => OpenImages(tool ?? title, image, fit, ghost, pressed),
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(Row.Fill, Row.Radius))
      .Named("Image " + name);
  }

  private void OpenImages(
    string title,
    KeyViewerFaceField<string> image,
    KeyViewerFaceField<OverlayImageFit> fit,
    bool ghost,
    bool pressed
  )
  {
    if (_pickers.Column == null || !HasImages)
      return;
    _vm.Pressing(false);
    KeyViewerColumnEdit edit = _vm.Edit;
    KeyViewerImagePicker images = _images;
    _pickers.Column.Open(
      title,
      _ => new ImageLibraryView(
        images.Open(
          () => edit.Get(image, ghost),
          name => edit.Set(image, ghost, name),
          () => edit.Get(fit, ghost),
          value => edit.Set(fit, ghost, value)
        )
      )
    );
    if (pressed)
      _vm.Pressing(true);
  }

  // ---- Picture buttons ----

  /// <summary>Choices drawn as pictures side by side, the picked one lit.</summary>
  public View Pictures<T>(
    string title,
    KeyViewerFaceField<T> field,
    bool ghost,
    string name,
    params (T Value, UiIconKind Icon)[] choices
  )
    where T : Enum
  {
    KeyViewerColumnEdit edit = _vm.Edit;
    View[] buttons = new View[choices.Length];
    for (int i = 0; i < choices.Length; i++)
    {
      T value = choices[i].Value;
      int code = Convert.ToInt32(value);
      buttons[i] = Button(
          Image(ElementIcons.Of(choices[i].Icon), 16)
            .Foreground(Colors.Foreground)
            .Frame(width: PictureSide, height: PictureSide - 4),
          () => edit.Set(field, ghost, value),
          ButtonStyle.Plain
        )
        .ButtonStyle(new ButtonSurfaceStyle(() => Same(edit.Get(field, ghost), code) ? Lit : Rest, 7))
        .Named(name + " " + value);
    }
    return EnvironmentReader(environment =>
      Row.Of(null, Row.Name(title, () => Ink(environment.IsEnabled)), false, HStack(3, buttons))
        .Background(Row.Fill, Row.Radius)
    );
  }

  /// <summary>Bold, italic, underline and strikethrough as four letters to switch.</summary>
  public View Letters(
    string title,
    KeyViewerFaceField<bool> bold,
    KeyViewerFaceField<bool> italic,
    KeyViewerFaceField<bool> underline,
    KeyViewerFaceField<bool> strike,
    bool ghost,
    string name
  ) =>
    EnvironmentReader(environment =>
      Row.Of(
          null,
          Row.Name(title, () => Ink(environment.IsEnabled)),
          false,
          HStack(
            3,
            Letter("<b>B</b>", bold, ghost, name + " bold"),
            Letter("<i>I</i>", italic, ghost, name + " italic"),
            Letter("<u>U</u>", underline, ghost, name + " underline"),
            Letter("<s>S</s>", strike, ghost, name + " strikethrough")
          )
        )
        .Background(Row.Fill, Row.Radius)
    );

  private View Letter(string letter, KeyViewerFaceField<bool> field, bool ghost, string name)
  {
    KeyViewerColumnEdit edit = _vm.Edit;
    return Button(
        UI.Text(letter)
          .Font(Font.Caption.Sized(14))
          .RichText()
          .TextAlignment(TextAlign.Center)
          .Frame(width: PictureSide, height: PictureSide - 4),
        () => edit.Set(field, ghost, !edit.Get(field, ghost)),
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => edit.Get(field, ghost) ? Lit : Rest, 7))
      .Named("Style " + name);
  }

  // ---- The key a key is bound to ----

  /// <summary>
  /// The key a key (or its ghost) is bound to, as a key cap; a click waits
  /// for the next key or mouse button, which binds it. Esc stops waiting.
  /// </summary>
  public View InputRow(bool ghost)
  {
    KeyViewerColumnViewModel vm = _vm;
    KeyViewerColumnEdit edit = _vm.Edit;
    int mine = ghost ? 1 : 0;
    string waiting = L("키를 누르세요", "Press a key");
    UiColor waitingInk = UiPalette.SoftAccent;
    return Button(
        Row.Of(
          Row.Icon(UiIconKind.Keyboard, () => Colors.Foreground),
          Row.Name(L("입력", "Input"), () => Colors.Foreground),
          false,
          UI.Text(() => Cap(vm.Recording.Value == mine, waiting, edit.Binding(ghost)))
            .Font(Font.Caption.Sized(12))
            .Foreground(() => vm.Recording.Value == mine ? waitingInk : Colors.Foreground)
            .LineLimit(1)
            .Padding(new Insets(0, 9, 0, 9))
            .Frame(minWidth: 30, height: 24)
            .Background(() => vm.Recording.Value == mine ? Lit : Rest, 6)
        ),
        () => Toggle(vm, ghost),
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(Row.Fill, Row.Radius))
      .Named(ghost ? "Ghost input" : "Input");
  }

  private static void Toggle(KeyViewerColumnViewModel vm, bool ghost)
  {
    if (vm.Recording.Value != KeyViewerColumnViewModel.NotRecording)
      vm.StopRecording();
    else
      vm.Record(ghost);
  }

  // ---- Words ----

  [ElementUI.Pure]
  public static UiColor Ink(bool on) => on ? Colors.Foreground : Colors.Muted;

  [ElementUI.Pure]
  private static UiColor MutedInk(bool on) => on ? Colors.Muted : (UiColor)UiPalette.Disabled;

  [ElementUI.Pure]
  private static Color Paint(KeyViewerColor color) => color.Resolve(UiTheme.Accent);

  [ElementUI.Pure]
  private static OverlayResolvedGradient NoGradient() => null;

  [ElementUI.Pure]
  private static bool Same<T>(T value, int code)
    where T : Enum => Convert.ToInt32(value) == code;

  [ElementUI.Pure]
  private static string ColorName(KeyViewerColor color) =>
    (color.Highlight ? L("하이라이트", "Highlight") : "#" + ColorUtility.ToHtmlStringRGB(color.Custom))
    + (color.a < .995f ? "  " + Mathf.RoundToInt(color.a * 100) + "%" : "");

  [ElementUI.Pure]
  private static string Cap(bool recording, string waiting, string binding) =>
    recording ? waiting
    : string.IsNullOrEmpty(binding) ? L("없음", "None")
    : binding;

  [ElementUI.Pure]
  private static string ImageName(string image)
  {
    if (string.IsNullOrEmpty(image))
      return L("없음", "None");
    return image.Length > 16 ? image.Substring(0, 15) + "…" : image;
  }
}
