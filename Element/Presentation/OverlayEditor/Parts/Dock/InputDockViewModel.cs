using Element.Configuration.Overlay;
using Element.Domain.Layout;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Images;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts.Dock.Functions;
using Element.Presentation.OverlayEditor.Parts.Dock.Images;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Dock.Line;
using Element.Presentation.OverlayEditor.Parts.Dock.ValueBrowser;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.OverlayEditor.Parts.Grow;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Parts.Dock;

/// <summary>
/// What the input dock shows: on the left its line (the field open and what
/// it holds) over the values that fit there, on the right the input method
/// of what is picked. The line lays out the innermost function the dock is
/// in; when that function sits in another's slot, the one around stays over
/// the input method, folded (<see cref="Fold"/>). It says nothing in words:
/// what can't be finished or can't take what was given shakes (<see cref="Alarm"/>).
/// </summary>
/// <remarks>
/// Data goes one way. The formula being typed (<see cref="FormulaEditing"/>)
/// tells its readers when it changes, so the line and the keypad follow each
/// key by themselves; the editor only says what is edited and what to call it
/// (<see cref="Show"/>). What the player does in the dock goes back up
/// through <see cref="IInputDockActions"/>: the dock itself changes nothing
/// that is edited.
/// </remarks>
internal sealed class InputDockViewModel : ViewModel
{
  private readonly FormulaEditing _editing;
  private readonly IInputDockActions _actions;
  private readonly bool _reduceMotion;
  private readonly IOverlayNumberSource _samples;
  private readonly Overlay.Values.OverlayValues _values;

  /// <param name="values">What the overlay shows now, for the chips; null shows names only.</param>
  /// <param name="editing">The formula the keypad types; the line shows it as it changes.</param>
  /// <param name="actions">Where everything the player does in the dock goes.</param>
  /// <param name="reduceMotion">Nothing shakes; what is wrong only changes color.</param>
  /// <param name="caret">With nothing open, values go in at a text's caret, and the keyboard types there.</param>
  public InputDockViewModel(
    OverlayValues values,
    FormulaEditing editing,
    IInputDockActions actions,
    bool reduceMotion,
    bool caret = false
  )
  {
    _editing = editing;
    _actions = actions;
    _reduceMotion = reduceMotion;
    // What the game reads now, or each value's example while it reads nothing: which way a condition goes.
    _samples = values?.WithSamples;
    _values = values;
    Keyboard = caret;
    Keypad = Own(new KeypadViewModel(actions, editing));
    TimeKeypad = Own(new KeypadViewModel(actions, editing, time: true));
    Values = Own(new ValueBrowserViewModel(values, actions, editing, caret, reduceMotion));
    Line = Own(new LineViewModel(actions));
    Form = Own(
      new FunctionFormViewModel(
        actions.Enter,
        null,
        actions.SetFunction,
        actions.Grow,
        actions.Shrink,
        actions.EnterInner,
        actions.SetSlot
      )
    );
    Form.Still.Value = reduceMotion;
    // On the strip a click on the slot the dock is already in does nothing.
    Fold = Own(
      new FunctionFormViewModel(
        slot =>
        {
          if (slot != Fold.In.Value)
            actions.Hop(slot);
        },
        actions.Leave
      )
    );
    // Opened up around the input method, a press on another slot goes straight there; on the one it is in, nothing.
    Inner = Own(
      new FunctionFormViewModel(
        slot =>
        {
          if (slot != Inner.In.Value)
            actions.HopInside(slot);
        },
        actions.LeaveInside
      )
    );
    Inner.Still.Value = reduceMotion;
    // A function's slots are the same things in all its shapes: whole, opened up and folded, each moves into the other.
    Form.Shapes = Fold.Shapes = Inner.Shapes = Shapes;
    _highlight = () => UiTheme.Accent;
    Points = Own(new GrowPickerViewModel(actions.Point));
    Typing = Computed(() => Owner.Value != null && _editing.Active);
    Idle = Computed(() => !Keyboard && Owner.Value == null && Choice.Value == DockMethod.Rest);
    Method = Computed(() => MethodOf(_editing, Choice.Value));
    SwitchOn = Computed(() => PickedBool(_editing));
    CompareOn = Computed(() => PickedCompare(_editing));
    Signs = Computed(() => SignsOf(_editing));
    Color rest = UiPalette.EditorControl;
    Rest = rest;
    Lit = Color.Lerp(rest, UiPalette.SoftAccent, .34f);
    AccentInk = UiPalette.SoftAccent;
    OnInk = UiPalette.Foreground;
  }

  // ---- The input method ----

  /// <summary>What the picked piece is edited with.</summary>
  public readonly Computed<DockMethod> Method;

  /// <summary>
  /// The field open that is picked from a list of its own (a font) and so
  /// has no values on the line: its input method; <see cref="DockMethod.Rest"/> for none.
  /// </summary>
  public readonly State<DockMethod> Choice = new(DockMethod.Rest);

  /// <summary>At rest the keyboard types into the text: the place shows a keyboard.</summary>
  public readonly bool Keyboard;

  /// <summary>The picked true or false; null when none is picked.</summary>
  public readonly Computed<bool?> SwitchOn;

  /// <summary>The picked comparison; '\0' for none.</summary>
  public readonly Computed<char> CompareOn;

  /// <summary>Which signs a comparison's sign can be, by what it compares.</summary>
  public readonly Computed<SignSet> Signs;

  public readonly UiColor Rest,
    Lit,
    AccentInk,
    OnInk;

  /// <summary>No outline: what a choice that doesn't hold wears.</summary>
  public readonly UiColor NoEdge = new Color(0, 0, 0, 0);

  /// <summary>A field's outline while it doesn't have the keys: there, but quiet.</summary>
  public readonly UiColor FieldEdge = FieldLook.SlotEdge;

  /// <summary>Asks the words' field to take the keys: it goes up each time other words are picked.</summary>
  public readonly State<int> WordsFocus = new(0);

  /// <summary>The words' field has the keys: it wears the highlight color's ring.</summary>
  public readonly State<bool> WordsFocused = new(false);

  /// <summary>The words' field took the keys, or let go of them.</summary>
  public void FocusWords(bool focused) => WordsFocused.Value = focused;

  // The words last picked, so picking others brings the caret to them; an empty place for words, likewise.
  private OverlayPiece _wordsPicked;
  private bool _emptyWords;

  /// <summary>The picked words, which the keyboard input method types.</summary>
  public string Words
  {
    [Pure]
    get => _editing.SelectedPiece is { Kind: OverlayPieceKind.Text } piece ? piece.Text : "";
    set => _actions.Words(value);
  }

  public void SetSwitch(bool value) => _actions.Switch(value);

  public void PressCompare(char op) => _actions.Press(op);

  [Pure]
  private static char PickedCompare(FormulaEditing editing) =>
    editing.Active && editing.SelectedPiece is { Kind: OverlayPieceKind.Compare } piece ? piece.Op : '\0';

  // The signs that fit what the comparison whose sign is open compares: numbers all six, words "contains" too.
  [Pure]
  private static SignSet SignsOf(FormulaEditing editing)
  {
    if (!editing.Active || editing.Kind != OverlayValueType.Compare)
      return SignSet.Numbers;
    System.Collections.Generic.IReadOnlyList<FormulaFrame> path = editing.Path;
    OverlayPiece owner = path.Count > 0 ? path[path.Count - 1].Owner : null;
    if (!OverlayFunctions.Is(owner, OverlayFunctions.Comparison))
      return SignSet.Numbers;
    return OverlayVariableTypes.TypeOf(owner.Slots[OverlayFunctions.Left]) switch
    {
      OverlayValueType.Number or OverlayValueType.Any or OverlayValueType.Comparable => SignSet.Numbers,
      OverlayValueType.Text => SignSet.Words,
      _ => SignSet.Equal,
    };
  }

  [Pure]
  private static bool? PickedBool(FormulaEditing editing) =>
    editing.SelectedPiece is { Kind: OverlayPieceKind.Bool } piece ? piece.Bool : null;

  // ---- Its parts ----

  public readonly KeypadViewModel Keypad;

  /// <summary>The keypad of a time: the colon over the grid.</summary>
  public readonly KeypadViewModel TimeKeypad;

  /// <summary>How the key picked shows ("K", ";"); empty while it waits for one to be pressed.</summary>
  public readonly State<string> KeyShown = new("");

  /// <summary>Every other element that keeps storages, each with them, for picking one.</summary>
  public readonly State<StorageGroup[]> StorageGroups = new(System.Array.Empty<StorageGroup>());

  public void PickStorage(OverlayValueDefinition storage) => _actions.PickStorage(storage);

  /// <summary>The values that fit where values go now.</summary>
  public readonly ValueBrowserViewModel Values;

  /// <summary>The line: the variable open and its pieces.</summary>
  public readonly LineViewModel Line;

  /// <summary>The picked function's slots, as its input method draws them.</summary>
  public readonly FunctionFormViewModel Form;

  /// <summary>
  /// The function around the variable the line holds, folded into a strip
  /// over the input method; it shows the last one while <see cref="Folded"/> is false.
  /// </summary>
  public readonly FunctionFormViewModel Fold;

  // The highlight color now, for the colors functions mix.
  private readonly System.Func<Color> _highlight;

  /// <summary>The line holds a function's slot: that function is folded over the input method.</summary>
  public readonly State<bool> Folded = new(false);

  /// <summary>The function whose slot the dock is in, opened up around the slot's input method.</summary>
  public readonly FunctionFormViewModel Inner;

  /// <summary>The dock is in a function's slot and that function is opened up around the slot's input method.</summary>
  public readonly State<bool> Morphing = new(false);

  /// <summary>The picked point among the nine, or Auto.</summary>
  public readonly GrowPickerViewModel Points;


  /// <summary>An image's input method: the pictures it can be and how it looks; null in an editor without images.</summary>
  public ImageLibraryViewModel Images { get; private set; }

  /// <summary>Gives the dock an image's input method.</summary>
  public void UseImages(
    OverlayImages images,
    IImageLibraryActions actions,
    Property.PropertyButtonViewModel[] fields
  ) => Images = Own(new ImageLibraryViewModel(images, actions, fields));

  // The image list was showing when last shown: it reads the folder again only as it opens.
  private bool _imagesShown;

  // ---- What the view reads ----

  /// <summary>Something is open in the dock and the keypad has it.</summary>
  public readonly Computed<bool> Typing;

  /// <summary>
  /// Nothing is open, and no caret types anywhere (a shape's editor): the
  /// dock shows faintly what will stand in it, and a field is to be clicked.
  /// </summary>
  public readonly Computed<bool> Idle;

  /// <summary>What the dock edits, such as "width" or "value:3"; null while nothing is.</summary>
  public readonly State<string> Owner = new(null);

  /// <summary>Finishing was refused and what was in the way is still so: it is outlined until it is put right.</summary>
  public readonly State<bool> Alarmed = new(false);

  // ---- What the editor tells it ----

  /// <summary>
  /// What the dock edits now: <paramref name="owner"/> (null for nothing),
  /// named <paramref name="name"/> and <paramref name="whose"/> it is, with
  /// <paramref name="result"/> (already in its unit) on the right. The
  /// formula itself the dock reads from what the keypad types.
  /// </summary>
  public void Show(string owner, string name, string result, string whose = null)
  {
    Owner.Value = owner;
    Choice.Value = DockMethod.Rest;
    Values.Closed.Value = false;
    if (!_editing.Active || _editing.Problem == null)
      Alarmed.Value = false;
    Line.Alarmed = Alarmed.Value;
    Line.Show(owner != null ? _editing : null, name, result, whose);
    OverlayPiece picked = _editing.Active ? _editing.SelectedPiece : null;
    // Words picked, or an empty place for words: the caret goes into their field, so the keyboard types at once.
    OverlayPiece words = picked != null && picked.Kind == OverlayPieceKind.Text ? picked : null;
    bool emptyWords =
      owner != null
      && _editing.Active
      && picked == null
      && _editing.Working.IsEmpty
      && (_editing.Kind == OverlayValueType.Text || _editing.Kind == OverlayValueType.Any);
    if ((words != null && words != _wordsPicked) || (emptyWords && !_emptyWords))
      WordsFocus.Value++;
    _wordsPicked = words;
    _emptyWords = emptyWords;
    if (picked != null && picked.Kind == OverlayPieceKind.Function)
      Form.Show(
        picked,
        _editing.PickedGives,
        _editing.Problem,
        Alarmed.Value,
        _samples,
        _highlight(),
        _editing.CanGrow,
        _editing.CanShrink,
        // A function that gives a number can be calculated with: × after it, as the keyboard's * does.
        _editing.CanPress('*')
      );
    // In a function's true-or-false slot that function stays as it is, whole, the slot outlined: true and false
    // are picked from the values, and only a function put there brings an input method of its own.
    bool stays = owner != null && StaysInFunction(_editing);
    if (stays)
      Form.Show(_editing.Inside, _editing.InsideGives, _editing.Problem, Alarmed.Value, _samples, _highlight(), false, false);
    Form.Pick(stays ? _editing.InsideSlot : -1);
    if (picked != null && picked.Kind == OverlayPieceKind.Point)
      Points.Show(picked.Point, Anchor9.Center);
    KeyShown.Value = picked is { Kind: OverlayPieceKind.Key } ? Overlay.Values.OverlayKeyLabels.Label(picked.Text) : "";
    if (picked is { Kind: OverlayPieceKind.Value } && picked.Value == OverlayValueId.MakeStorageRef)
      StorageGroups.Value = StorageGroup.Others(_editing.ElementId, _values);
    bool images = picked != null && picked.Kind == OverlayPieceKind.Image && Images != null;
    if (images)
      Images.Show(picked.Text, !_imagesShown);
    _imagesShown = images;
    OverlayPiece around = owner != null && _editing.Active ? _editing.Around : null;
    int slot = around != null ? _editing.AroundSlot : -1;
    if (around != null)
      Fold.Show(around, _editing.AroundGives, _editing.Problem, Alarmed.Value, _samples, _highlight(), false, false);
    // In a function's slot that function opens up around the slot's input method, unless that input method
    // stands over the whole place (a color, a gradient, a font).
    OverlayPiece inside = owner != null && _editing.Active ? _editing.Inside : null;
    bool morphing = inside != null && Morphs(Method.Value);
    if (morphing)
      Inner.Show(inside, _editing.InsideGives, _editing.Problem, Alarmed.Value, _samples, _highlight(), false, false);
    // Which shape the function the dock is in has (whole, opened up around a slot, folded) changes within one
    // animation: its slots move from one shape into the other and the rest cross-fades. Out of it, the opened-up
    // function keeps the slot it was opened at, so it fades out as it was.
    UI.WithAnimation(
      _reduceMotion ? null : ShapeMotion,
      () =>
      {
        if (morphing)
        {
          Inner.In.Value = _editing.InsideSlot;
          Inner.Opening.Value = (int)Method.Value;
        }
        Morphing.Value = morphing;
        Fold.In.Value = slot;
        Folded.Value = around != null;
      }
    );
    Arrive(owner, around != null, slot, owner != null && _editing.Active ? _editing.Depth : 0, Where());
    Runtime.Probe();
  }

  // How a function turns from one shape into another: as long and as soft as the dock's arrival.
  private static readonly ElementUI.Motion ShapeMotion = ElementUI.Motion.CriticallyDamped(.34f, 7 / .34f);

  /// <summary>
  /// Inside a function's slot, whether the function opens up around the slot's
  /// input method. A color, a gradient or a font, whose tools stand over the
  /// whole place, folds the function into a strip on top instead; so does a
  /// function picked in the slot, whose own input method has the whole place.
  /// </summary>
  [Pure]
  public static bool Morphs(DockMethod method) =>
    method is not (DockMethod.Color or DockMethod.Gradient or DockMethod.Fonts or DockMethod.Function);

  // ---- How the input method arrives ----

  // Where the dock was when last shown: going in, across or back out from there glides.
  private string _shownOwner;
  private bool _shownFolded;
  private int _shownShape,
    _shownInner = -1;
  private int _shownSlot = -1,
    _shownDepth,
    _shownLine,
    _shownWhere;

  // Where values go now, as one number that changes when the dock goes into, across or out of a slot or a group.
  private int Where()
  {
    if (!_editing.Active)
      return 0;
    System.Collections.Generic.IReadOnlyList<FormulaFrame> path = _editing.Path;
    FormulaFrame last = path[path.Count - 1];
    return path.Count == 1 ? 0 : (path.Count << 16) | ((last.Outer & 0xFF) << 8) | (last.Slot & 0xFF);
  }

  // Where the input method glides in from: aside, and how small or large.
  private float _fromX,
    _fromY,
    _fromScale = 1;
  private bool _folding;

  /// <summary>Carries the input method into place when the dock goes into a slot, across to another, or back out.</summary>
  public readonly EditorArrival Arrival = new();

  /// <summary>Where a function's slots are matched across its shapes (whole, opened up around a slot, folded).</summary>
  public readonly ElementUI.Namespace Shapes = new();

  public float BodyScale
  {
    [Pure]
    get => Mathf.LerpUnclamped(_fromScale, 1, Arrival.Progress);
  }

  public float BodyX
  {
    [Pure]
    get => _fromX * (1 - Arrival.Progress);
  }

  public float BodyY
  {
    [Pure]
    get => _fromY * (1 - Arrival.Progress);
  }

  public float BodyOpacity
  {
    [Pure]
    get => _bodyFades ? Mathf.Clamp01(Arrival.Progress * 2) : 1;
  }

  // While a function turns from one shape into another, the shapes cross-fade themselves: the body doesn't fade too.
  private bool _bodyFades = true;

  /// <summary>The strip settles into place from a little lower as its condition folds.</summary>
  public float StripY
  {
    [Pure]
    get => _folding ? 10 * (1 - Arrival.Progress) : 0;
  }

  public float StripOpacity
  {
    [Pure]
    get => _folding ? Mathf.Clamp01(Arrival.Progress * 2) : 1;
  }

  // Which shape the input method has: the function opened up around a slot (2), folded into a strip (1), anything else (0).
  private int Shape(bool folded) =>
    Morphing.Value ? 2
    : folded ? 1
    : 0;

  // The same field, somewhere else in it: into a slot or across to another, what is in the slot
  // grows into place, out of its place on the strip when a function is folded there; back out, the
  // input method settles from a little larger. The line glides in from a side when it holds another variable.
  private void Arrive(string owner, bool folded, int slot, int depth, int where)
  {
    int line = owner != null && _editing.Active ? _editing.LineStep : 0;
    bool moved =
      owner != null
      && owner == _shownOwner
      && (folded != _shownFolded || slot != _shownSlot || depth != _shownDepth || where != _shownWhere);
    if (moved)
    {
      bool deeper = depth > _shownDepth;
      bool across = depth == _shownDepth;
      // Out of its place on the strip, while the function is folded into one; opened up, it grows where it is.
      bool strip = folded && slot >= 0 && (deeper || across) && !Morphing.Value;
      bool marked = Fold.Key.Value == OverlayFunctions.If && slot != OverlayFunctions.Test;
      _fromX = strip ? FunctionStripView.CenterOf(slot, Fold.Slots.Value.Length, marked) - KeypadView.Width / 2 : 0;
      _fromY = strip ? -(FunctionStripView.Height / 2 + FunctionStripView.Gap + InputMethodView.FoldedHeight / 2) : 0;
      _fromScale =
        strip ? .2f
        : deeper || across ? .92f
        : 1.08f;
      _folding = folded && !_shownFolded;
      // The function the dock is in turning into another of its shapes (whole, opened up around a slot, folded):
      // its slots move from one into the other and the shapes cross-fade, so the body neither grows nor fades by itself.
      int shape = Shape(folded);
      bool reshaped = !_reduceMotion && (shape != _shownShape || (shape == 2 && Inner.In.Value != _shownInner));
      _bodyFades = !reshaped;
      if (reshaped)
      {
        _folding = false;
        if (shape == 0)
        {
          _fromX = _fromY = 0;
          _fromScale = 1;
        }
      }
      Arrival.Play(across ? .26f : .34f, _reduceMotion);
      if (line != _shownLine)
      {
        Line.SlideFrom = line > _shownLine ? 10 : -10;
        Line.Slide.Play(.24f, _reduceMotion);
      }
    }
    _shownOwner = owner;
    _shownFolded = folded;
    _shownShape = Shape(folded);
    _shownInner = Inner.In.Value;
    _shownSlot = slot;
    _shownDepth = depth;
    _shownLine = line;
    _shownWhere = where;
  }

  /// <summary>
  /// The dock has a field open that is picked from a list of its own, in
  /// <paramref name="method"/>'s place: the line names it
  /// (<paramref name="whose"/> <paramref name="name"/>, marked
  /// <paramref name="glyph"/>) and shows <paramref name="label"/>, what it
  /// holds. No values are listed for it.
  /// </summary>
  public void ShowChoice(DockMethod method, string whose, string name, string glyph, string label)
  {
    Owner.Value = null;
    Choice.Value = method;
    Values.Closed.Value = true;
    _imagesShown = false;
    Folded.Value = false;
    Fold.In.Value = -1;
    Morphing.Value = false;
    Inner.In.Value = -1;
    _shownOwner = null;
    _wordsPicked = null;
    Line.ShowChoice(whose, name, glyph, label);
    Runtime.Probe();
  }

  /// <summary>
  /// "No": what was asked can't be done as things are (Enter while a field
  /// can't be finished, a value that can't go where it was put). The line
  /// and the open condition shake, and what is in the way is outlined.
  /// </summary>
  public void Alarm()
  {
    Alarmed.Value = _editing.Active && _editing.Problem != null;
    Line.Shake.Play(_reduceMotion);
    Form.Shake.Play(_reduceMotion);
    Fold.Shake.Play(_reduceMotion);
  }

  protected override void OnDisposed() => Arrival.Dispose();

  /// <summary>
  /// The dock is in a function's true-or-false slot holding nothing, or true or
  /// false: that function's own input method stays, whole, rather than keys
  /// of true and false (those are values, picked from the list).
  /// </summary>
  [Pure]
  public static bool StaysInFunction(FormulaEditing editing) =>
    editing.Active
    && editing.Kind == OverlayValueType.Bool
    && editing.SelectedPiece is null or { Kind: OverlayPieceKind.Bool }
    && editing.Inside != null;

  // What the picked piece is edited with; an empty variable has its type's.
  [Pure]
  private static DockMethod MethodOf(FormulaEditing editing, DockMethod choice)
  {
    // A field picked from its own list has the place while it is open, whatever is picked in the text.
    if (choice != DockMethod.Rest)
      return choice;
    if (!editing.Active)
      return DockMethod.Rest;
    OverlayPiece piece = editing.SelectedPiece;
    if (piece is { Kind: OverlayPieceKind.Value } && piece.Value == OverlayValueId.MakeStorageRef)
      return DockMethod.Storages;
    if (StaysInFunction(editing))
      return DockMethod.Function;
    if (piece == null)
      return editing.Kind switch
      {
        OverlayValueType.Color or OverlayValueType.Paint => DockMethod.Color,
        OverlayValueType.Image => DockMethod.Images,
        OverlayValueType.Bool => DockMethod.Switch,
        // Words, or a text's words or numbers: the keyboard writes them.
        OverlayValueType.Text or OverlayValueType.Any => DockMethod.Words,
        OverlayValueType.Compare => DockMethod.Compare,
        OverlayValueType.Point => DockMethod.Points,
        OverlayValueType.Font => DockMethod.Fonts,
        OverlayValueType.Time => DockMethod.Time,
        OverlayValueType.Key => DockMethod.Key,
        // A list is made by its function, from the list of values.
        OverlayValueType.List => DockMethod.Rest,
        _ => DockMethod.Keypad,
      };
    return piece.Kind switch
    {
      OverlayPieceKind.Text => DockMethod.Words,
      OverlayPieceKind.Bool => DockMethod.Switch,
      OverlayPieceKind.Compare => DockMethod.Compare,
      OverlayPieceKind.Point => DockMethod.Points,
      OverlayPieceKind.Font => DockMethod.Fonts,
      OverlayPieceKind.Function => DockMethod.Function,
      OverlayPieceKind.Image => DockMethod.Images,
      OverlayPieceKind.Time => DockMethod.Time,
      OverlayPieceKind.Key => DockMethod.Key,
      OverlayPieceKind.Value when piece.Value == OverlayValueId.MakeGradient => DockMethod.Gradient,
      OverlayPieceKind.Color => DockMethod.Color,
      OverlayPieceKind.Value when OverlayValueCatalog.Get(piece.Value).IsColor => DockMethod.Color,
      _ => DockMethod.Keypad,
    };
  }
}
