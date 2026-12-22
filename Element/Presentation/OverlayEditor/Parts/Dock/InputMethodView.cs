using Element.Domain.Overlay.Variables;
using Element.Presentation.Localization;
using Element.Presentation.OverlayEditor.Parts.Dock.Functions;
using Element.Presentation.OverlayEditor.Parts.Dock.Images;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.OverlayEditor.Parts.Grow;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementUI;
using TMPro;
using static ElementUI.UI;
using Font = ElementUI.Font;
using T = Element.Presentation.Localization.Strings.EditorParts;

namespace Element.Presentation.OverlayEditor.Parts.Dock;

/// <summary>
/// The input method of what is picked, at the bottom of the right column and
/// always as large: the keypad for a number, a field the keyboard types
/// words into, two keys for true or false, the six comparisons, the nine
/// points, a function's own. A solid color's picker and the font list stand in the same
/// place. With only a text's caret, a keyboard says where the typing goes.
/// When the line holds a function's slot, the function's own input method
/// stays and opens up under that slot, the slot's input method laid out in
/// the room it makes (<see cref="FunctionMorphView"/>). A color, a gradient
/// or a font, whose tools stand over this whole place, has the function
/// folded into a strip on top instead (<see cref="FunctionStripView"/>).
/// Nothing is under it: a value is taken out with the × on its pill on the
/// line, and the field is done with Enter, Esc or a click elsewhere.
/// </summary>
internal sealed class InputMethodView : View<InputDockViewModel>
{
  /// <summary>What an input method has under a folded function's strip.</summary>
  public const float FoldedHeight = KeypadView.MethodHeight - FunctionStripView.Height - FunctionStripView.Gap;

  private const float WordsHeight = 52;

  public InputMethodView(InputDockViewModel vm)
    : base(vm) { }

  public override View Body =>
    ZStack(
        Alignment.Top,
        If(
          () => VM.Nesting.Entering && VM.Shapes.Time < 1,
          () => PreviousForm().Opacity(() => VM.Nesting.ParentOpacity)
        ),
        // Keep the outgoing editor behind the returning cards until its gap has shut.
        If(
          () => VM.Morphing.Value || VM.Shapes.Closing.Value,
          () => new FunctionMorphView(VM.Inner, Opening).AllowsHitTesting(() => VM.Morphing.Value)
        ),
        If(
          () => !VM.Morphing.Value,
          () => Switch(() => VM.Folded.Value, folded => folded ? Folded() : Place(KeypadView.MethodHeight))
        ),
        If(
          () => VM.Nesting.Leaving && VM.Shapes.Time < 1,
          () =>
            PreviousForm()
              .ScaleEffect(() => VM.Nesting.Scale)
              .Offset(x: () => VM.Nesting.X, y: () => VM.Nesting.Y)
              .Opacity(() => VM.Nesting.ChildOpacity)
        )
      )
      .Frame(width: KeypadView.Width, height: KeypadView.MethodHeight, alignment: Alignment.Top);

  private View PreviousForm() =>
    new FunctionFormView(VM.Fold)
      .Frame(width: KeypadView.Width, height: KeypadView.MethodHeight)
      .AllowsHitTesting(false)
      .Named("Previous function");

  // During a close the form already owns the dock, but the opening keeps
  // the editor it had. Its real buttons are revealed at their natural size.
  private View Opening(float height)
  {
    DockMethod method = (DockMethod)VM.Inner.Opening.Value;
    bool grid = method is DockMethod.Keypad or DockMethod.Time;
    View content = grid
      ? new KeypadView(
        method == DockMethod.Time ? VM.TimeKeypad : VM.Keypad,
        KeypadView.GridKeyHeightIn(height),
        VM.Inner
      )
      : Fit(method, height);
    View body = content
      .Frame(width: KeypadView.Width, height: height, alignment: Alignment.Top)
      .AllowsHitTesting(() => VM.Morphing.Value)
      .Named("Input method body");
    return grid
      ? FunctionMotionView.Move(body, VM.Inner.Slot(0), FunctionMotion.Grid)
      : FunctionMotionView.Reveal(body, VM.Inner, FunctionMotion.Opening);
  }

  private View Fit(DockMethod method, float height) =>
    method switch
    {
      DockMethod.Compare => Smaller(Compares(), CompareHeight, height),
      DockMethod.Rest => VM.Keyboard ? Typing(height) : Keys(height),
      _ => Method(method, height),
    };

  // Two rows of signs, as tall as the keypad's keys.
  private const float CompareHeight = 2 * KeypadView.PadKeyHeight + KeypadView.Gap;

  private const float SwitchHeight = 72,
    KeyCapHeight = 104 + 18 + 26;

  // How tall an input method is on its own: true or false, words, a key and the signs have their height; the rest fill their place.
  [Pure]
  internal static float OpenHeight(int method, float available) =>
    System.Math.Min(available, Natural((DockMethod)method));

  private static float Natural(DockMethod method) =>
    method switch
    {
      DockMethod.Switch => SwitchHeight,
      DockMethod.Words => WordsHeight,
      DockMethod.Key => KeyCapHeight,
      DockMethod.Compare => CompareHeight,
      _ => float.PositiveInfinity,
    };

  // An input method laid out at its own height, drawn smaller to fit: the same layout, closer.
  private static View Smaller(View method, float natural, float height) =>
    height >= natural
      ? method
      : method
        .FixedSize()
        .ScaleEffect(height / natural, Alignment.Top)
        .Frame(width: KeypadView.Width, height: height, alignment: Alignment.Top);

  // Inside a condition's slot: the condition folded on top, the slot's input method under it.
  private View Folded() => VStack(spacing: FunctionStripView.Gap, new FunctionStripView(VM.Fold), Place(FoldedHeight));

  // The input method in the place it has. Going into a slot it grows out of that slot's
  // place on the strip; coming back out, the condition settles back around it.
  private View Place(float height) =>
    ZStack(
      Alignment.Top,
      If(
        () => VM.Method.Value == DockMethod.Function && VM.Form.Calculates.Value,
        () => KeypadView.Operators(VM.Keypad, VM.Form).Padding(new Insets(height - KeypadView.ShortHeight, 0, 0, 0))
      ),
      Switch(() => VM.Method.Value, method => Method(method, height))
        .Frame(width: KeypadView.Width, height: height, alignment: Alignment.Top)
        .ScaleEffect(() => VM.BodyScale)
        .Offset(x: () => VM.BodyX, y: () => VM.BodyY)
        .Opacity(() => VM.BodyOpacity)
        .Named("Input method body")
    );

  private View Method(DockMethod method, float height) =>
    method switch
    {
      DockMethod.Rest => VM.Keyboard ? Typing(KeypadView.MethodHeight) : Keys(height),
      DockMethod.Words => Words(),
      DockMethod.Switch => TrueOrFalse(),
      DockMethod.Compare => Compares(),
      DockMethod.Function => new FunctionFormView(VM.Form, height),
      DockMethod.Points => new GrowKeysView(VM.Points, height),
      DockMethod.Images when VM.Images != null => new ImageLibraryView(VM.Images, height),
      DockMethod.Images => Clear(height),
      DockMethod.Time => new KeypadView(VM.TimeKeypad, KeypadView.GridKeyHeightIn(height)),
      DockMethod.Key => KeyCap(height),
      // The color picker itself stands here, over this place; so does the font list. A gradient's tool is above.
      DockMethod.Color or DockMethod.Fonts or DockMethod.Gradient => Clear(height),
      _ => new KeypadView(VM.Keypad, KeypadView.GridKeyHeightIn(height)),
    };

  private static View Clear(float height) => Spacer().Frame(width: KeypadView.Width, height: height);

  // One key cap: empty and outlined while it waits for a key, the key's name once one is pressed.
  // Pressing another key changes it; Esc alone closes without one.
  private View KeyCap(float height) =>
    VStack(
        spacing: 18,
        Text(() => VM.KeyShown.Value)
          .Font(Font.Body.Sized(34).Bolded())
          .Foreground(UiPalette.Foreground)
          .LineLimit(1)
          .TextAlignment(TextAlign.Center)
          .Frame(width: 132, height: KeyCapHeight - 18 - 26)
          .Background(UiPalette.EditorControl, 18, new UnityEngine.Color(1, 1, 1, .22f))
          .Named("Key cap"),
        Image(ElementIcons.Of(UiIconKind.Keyboard), 26).Foreground(UiPalette.Muted)
      )
      .Frame(width: KeypadView.Width, height: height);

  // With nothing open in a shape's editor, the keypad stands faintly where an input method will.
  private static View Keys(float height)
  {
    float key = KeypadView.GridKeyHeightIn(height);
    View[] rows = new View[5];
    rows[0] = Row(KeypadView.ShortHeight);
    for (int i = 1; i < rows.Length; i++)
      rows[i] = Row(key);
    return VStack(spacing: KeypadView.Gap, rows)
      .Frame(width: KeypadView.Width, height: height, alignment: Alignment.Top)
      .AllowsHitTesting(false);

    View Row(float tall)
    {
      View[] keys = new View[4];
      for (int k = 0; k < keys.Length; k++)
        keys[k] = Capsule()
          .Fill(InputDockView.IdleFill)
          .Named("Input method idle")
          .Frame(maxWidth: float.PositiveInfinity, height: tall);
      return HStack(spacing: KeypadView.Gap, keys);
    }
  }

  // The text itself has the keys: a keyboard, and three words.
  private static View Typing(float height) =>
    VStack(
        spacing: 10,
        HAlignment.Center,
        Image(ElementIcons.Of(UiIconKind.Keyboard), 46).Foreground(Colors.Muted),
        UI.Text(T.Dock.TypeHint).Font(Font.Caption.Sized(13)).Foreground(Colors.Muted).LineLimit(1).Named("Input rest")
      )
      .Frame(width: KeypadView.Width, height: height, alignment: Alignment.Center);

  // Words, typed on the keyboard into the picked piece: a field that reads as one, its type's mark first, a
  // ring in the highlight color while it has the keys, and the caret in it from the moment the words are picked.
  private View Words() =>
    HStack(
        spacing: 10,
        TypeMarks.Mark(OverlayValueType.Text, 20),
        TextField(Binding.Create(() => VM.Words, value => VM.Words = value), Strings.Common.Text)
          .TextFieldStyle(TextFieldStyle.Plain)
          // What is there stays as the caret comes in after it, and Esc only lets go of the keys: each letter is kept as typed.
          .SelectAllOnFocus(false)
          .RestoreOriginalTextOnEscape(false)
          .FocusOn(() => VM.WordsFocus.Value)
          .OnFocusChanged(VM.FocusWords)
          .Font(Font.Body.Sized(18))
          .Configure<TMP_InputField>(Caret)
          .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity)
          .Named("Words field")
      )
      .Padding(new Insets(0, 12, 0, 12))
      .Frame(maxWidth: float.PositiveInfinity, height: WordsHeight)
      .Background(VM.Rest, 14)
      .Overlay(
        RoundedRectangle(14)
          .Stroke(() => VM.WordsFocused.Value ? VM.AccentInk : VM.FieldEdge, FieldLook.Ring)
          .Named("Words box")
          .AllowsHitTesting(false)
      );

  // The editors' caret, at the end of what is there when the field takes the keys.
  private static void Caret(TMP_InputField field)
  {
    UiCaret.Show(field);
    field.onSelect.AddListener(_ => field.MoveTextEnd(false));
  }

  private View TrueOrFalse() =>
    HStack(spacing: KeypadView.Gap, Choice(Strings.Common.TrueValue, true), Choice(Strings.Common.FalseValue, false));

  private View Choice(string label, bool value) =>
    Button(
        // A Hangul syllable with a final consonant reads a little high; a point lower centres it.
        UI.Text(label)
          .Font(Font.Body.Sized(18))
          .LineLimit(1)
          .TextAlignment(TextAlign.Center)
          .Padding(new Insets(2, 0, 0, 0))
          .Frame(maxWidth: float.PositiveInfinity, height: SwitchHeight, alignment: Alignment.Center),
        () => VM.SetSwitch(value),
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => VM.SwitchOn.Value == value ? VM.Lit : VM.Rest, 14))
      // The one that holds wears the highlight color's outline too, as a lit field does.
      .Overlay(
        RoundedRectangle(14)
          .Stroke(() => VM.SwitchOn.Value == value ? VM.AccentInk : VM.NoEdge, FieldLook.Edge)
          .AllowsHitTesting(false)
      )
      .Named(value ? "Switch true" : "Switch false");

  // The signs that fit what is compared, drawn as icons so none reads as a bracket: six for
  // numbers, = ≠ and "contains" for words, = and ≠ for the rest.
  private View Compares() =>
    Switch(
      () => VM.Signs.Value,
      signs =>
        signs == SignSet.Numbers
          ? Grid(
            3,
            KeypadView.Gap,
            Compare('<', UiIconKind.Less),
            Compare('≤', UiIconKind.LessOrSame),
            Compare('=', UiIconKind.Same),
            Compare('≠', UiIconKind.NotSame),
            Compare('≥', UiIconKind.MoreOrSame),
            Compare('>', UiIconKind.More)
          )
        : signs == SignSet.Words
          ? Grid(3, KeypadView.Gap, Compare('=', UiIconKind.Same), Compare('≠', UiIconKind.NotSame), Contains())
        : Grid(2, KeypadView.Gap, Compare('=', UiIconKind.Same), Compare('≠', UiIconKind.NotSame))
    );

  // "Contains", for words: a word on the key, as there is no sign for it.
  private View Contains() =>
    Button(
        UI.Text(T.Dock.Contains)
          .Font(Font.Body.Sized(17))
          .Foreground(() => VM.CompareOn.Value == '~' ? VM.OnInk : VM.AccentInk)
          .LineLimit(1)
          .Frame(maxWidth: float.PositiveInfinity, height: KeypadView.PadKeyHeight),
        () => VM.PressCompare('~'),
        ButtonStyle.Plain
      )
      .ButtonStyle(
        new ButtonSurfaceStyle(() => VM.CompareOn.Value == '~' ? VM.Lit : VM.Rest, KeypadView.PadKeyHeight / 2)
      )
      .Overlay(
        Capsule()
          .Stroke(() => VM.CompareOn.Value == '~' ? VM.AccentInk : VM.NoEdge, FieldLook.Edge)
          .AllowsHitTesting(false)
      )
      .Named("Key contains");

  private View Compare(char op, UiIconKind icon) =>
    Button(
        Image(ElementIcons.Of(icon), 24)
          .Foreground(() => VM.CompareOn.Value == op ? VM.OnInk : VM.AccentInk)
          .Frame(maxWidth: float.PositiveInfinity, height: KeypadView.PadKeyHeight),
        () => VM.PressCompare(op),
        ButtonStyle.Plain
      )
      .ButtonStyle(
        new ButtonSurfaceStyle(() => VM.CompareOn.Value == op ? VM.Lit : VM.Rest, KeypadView.PadKeyHeight / 2)
      )
      .Overlay(
        Capsule()
          .Stroke(() => VM.CompareOn.Value == op ? VM.AccentInk : VM.NoEdge, FieldLook.Edge)
          .AllowsHitTesting(false)
      )
      .Named("Key " + op);
}
