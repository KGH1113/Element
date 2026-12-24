using System;
using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Parts.Formula;

/// <summary>
/// The variable the dock has open: the field's (<see cref="Slot"/>), and the
/// path into it, a function's slot or a group being a variable of its own
/// (<see cref="Path"/>). One piece of the innermost is picked; values go in
/// after it or in its place, the keypad types into a number, and what the
/// picked piece is decides the input method. Every change is checked
/// against what the field must give: the field takes it while it fits, and
/// keeps what it had while it doesn't (<see cref="Problem"/>). The dock and
/// its parts read it and follow each change by themselves.
/// </summary>
internal sealed class FormulaEditing : Observable
{
  private readonly List<FormulaFrame> _path = new();
  private FormulaSlot _slot;
  private OverlayVariable _root;
  private int _selected = -1;
  private bool _typed;
  private OverlayPiece _newOperand;
  private OverlayTypeProblem _problem;

  public FormulaSlot Slot
  {
    get
    {
      Reading();
      return _slot;
    }
  }

  public bool Active
  {
    get
    {
      Reading();
      return _slot != null;
    }
  }

  /// <summary>The innermost open variable: the field's, or a slot inside it.</summary>
  public OverlayVariable Working
  {
    get
    {
      Reading();
      return _path.Count > 0 ? _path[_path.Count - 1].Variable : null;
    }
  }

  /// <summary>The field's whole variable.</summary>
  public OverlayVariable Root
  {
    get
    {
      Reading();
      return _root;
    }
  }

  /// <summary>Where the dock is: the field first, then each slot opened inside it.</summary>
  public IReadOnlyList<FormulaFrame> Path
  {
    get
    {
      Reading();
      return _path;
    }
  }

  /// <summary>What the innermost open variable must give.</summary>
  public OverlayValueType Kind
  {
    get
    {
      Reading();
      return _path.Count > 0 ? _path[_path.Count - 1].Type : OverlayValueType.Number;
    }
  }

  /// <summary>The picked piece's index in <see cref="Working"/>; -1 with none (values go at the end).</summary>
  public int Selected
  {
    get
    {
      Reading();
      return _selected;
    }
  }

  /// <summary>The picked piece; null with none.</summary>
  public OverlayPiece SelectedPiece
  {
    get
    {
      Reading();
      OverlayVariable working = _path.Count > 0 ? _path[_path.Count - 1].Variable : null;
      return working != null && _selected >= 0 && _selected < working.Count ? working[_selected] : null;
    }
  }

  /// <summary>Why the field's variable can't be what the field needs; null while it can.</summary>
  public OverlayTypeProblem Problem
  {
    get
    {
      Reading();
      return _problem;
    }
  }

  /// <summary>Something was typed or put in since the field opened; a variable only read back is not.</summary>
  public bool Typed
  {
    get
    {
      Reading();
      return _typed;
    }
  }

  // ---- Opening ----

  public void Activate(FormulaSlot slot)
  {
    if (slot == null)
    {
      Deactivate();
      return;
    }
    // The same field keeps where it is and what is picked; undo deactivates
    // first, so a restored variable is read afresh.
    bool same = _slot != null && _slot.Key == slot.Key && _root != null;
    _slot = slot;
    if (same)
      return;
    _root = slot.Read().Clone();
    _path.Clear();
    _path.Add(new FormulaFrame(_root, slot.Type, -1, slot.IsText, null));
    _selected = _root.Count - 1;
    _newOperand = null;
    _typed = false;
    _problem = Check();
    Changed();
  }

  public void Deactivate()
  {
    if (_slot == null && _root == null)
      return;
    _slot = null;
    _root = null;
    _path.Clear();
    _selected = -1;
    _problem = null;
    Changed();
  }

  // ---- Moving around ----

  /// <summary>Picks piece <paramref name="index"/> of the innermost variable; a second click on it lets go.</summary>
  public void Select(int index)
  {
    if (_path.Count == 0)
      return;
    OverlayVariable working = _path[_path.Count - 1].Variable;
    _selected = index >= 0 && index < working.Count && index != _selected ? index : -1;
    Changed();
  }

  /// <summary>Whether the picked piece has a variable to go into: a function's slot or a group's.</summary>
  public bool CanEnter(int slot)
  {
    OverlayPiece piece = SelectedPiece;
    return piece != null && slot >= 0 && slot < piece.Slots.Length;
  }

  /// <summary>
  /// What slot <paramref name="slot"/> of the picked function must give: what
  /// the function says, and for a condition's, steps' or pick's answers
  /// whatever the function must give where it sits.
  /// </summary>
  public OverlayValueType SlotType(int slot)
  {
    Reading();
    OverlayPiece piece = SelectedPiece;
    return piece == null ? OverlayValueType.Any
      : piece.Kind == OverlayPieceKind.Group ? NeededAt(_selected, replacing: true)
      : OverlayVariableTypes.SlotType(piece, slot, NeededAt(_selected, replacing: true));
  }

  /// <summary>What the picked function must give where it sits: a condition's answers are of this type.</summary>
  public OverlayValueType PickedGives
  {
    get
    {
      Reading();
      return NeededAt(_selected, replacing: true);
    }
  }

  /// <summary>Goes into slot <paramref name="slot"/> of the picked function or group.</summary>
  public void Enter(int slot)
  {
    if (!CanEnter(slot))
      return;
    Open(slot);
    Changed();
  }

  /// <summary>
  /// Goes into slot <paramref name="slot"/> of the picked function, then into
  /// slot <paramref name="inner"/> of the function it holds: a comparison
  /// list's row, then what that comparison compares.
  /// </summary>
  public void Enter(int slot, int inner)
  {
    if (!CanEnter(slot))
      return;
    Open(slot);
    OverlayVariable working = _path[_path.Count - 1].Variable;
    if (working.Count == 1 && working[0].Kind == OverlayPieceKind.Function)
    {
      _selected = 0;
      if (CanEnter(inner))
        Open(inner);
    }
    Changed();
  }

  /// <summary>
  /// Picks piece <paramref name="index"/> of the variable <paramref name="route"/>
  /// leads to, from the field's, in one go: every condition's slot is laid out
  /// on the line, so any of them is a click away. -1 picks the variable
  /// itself, where a value then goes in at its end.
  /// </summary>
  public void SelectAt(IReadOnlyList<FormulaStep> route, int index)
  {
    if (_path.Count == 0)
      return;
    while (_path.Count > 1)
      _path.RemoveAt(_path.Count - 1);
    if (route != null)
      foreach (FormulaStep step in route)
      {
        OverlayVariable here = _path[_path.Count - 1].Variable;
        if (step.Piece < 0 || step.Piece >= here.Count)
          break;
        _selected = step.Piece;
        if (!CanEnter(step.Slot))
          break;
        Open(step.Slot);
      }
    OverlayVariable working = _path[_path.Count - 1].Variable;
    _selected = index >= 0 && index < working.Count ? index : -1;
    Changed();
  }

  // Goes one variable in, without telling the readers yet.
  private void Open(int slot)
  {
    OverlayPiece piece = SelectedPiece;
    OverlayValueType around = NeededAt(_selected, replacing: true);
    OverlayValueType type =
      piece.Kind == OverlayPieceKind.Group ? around : OverlayVariableTypes.SlotType(piece, slot, around);
    bool mayBeEmpty =
      piece.Kind == OverlayPieceKind.Function && OverlayVariableTypes.SlotMayBeEmpty(piece, slot, around);
    OverlayVariable inner = piece.Slots[slot];
    _path.Add(new FormulaFrame(inner, type, slot, mayBeEmpty, piece) { Outer = _selected });
    _selected = inner.Count - 1;
  }

  /// <summary>Back out of the innermost slot, the piece it belongs to picked again.</summary>
  public bool Back()
  {
    if (_path.Count <= 1)
      return false;
    FormulaFrame left = _path[_path.Count - 1];
    _path.RemoveAt(_path.Count - 1);
    _selected = left.Outer;
    Changed();
    return true;
  }

  /// <summary>Back out to depth <paramref name="depth"/> of the path (0 is the field).</summary>
  public void BackTo(int depth)
  {
    while (_path.Count > depth + 1 && Back()) { }
  }

  // ---- Inside a function ----

  /// <summary>How many functions' slots the dock went into, one inside another; 0 at the field.</summary>
  public int Depth
  {
    get
    {
      Reading();
      int depth = 0;
      for (int i = 1; i < _path.Count; i++)
        if (Folds(i))
          depth++;
      return depth;
    }
  }

  /// <summary>
  /// The step of the path whose variable the line holds: the one the
  /// innermost function the dock is in sits in, so that function is laid out
  /// on the line with the open slot in it. 0 at the field, and while the
  /// dock is in no function.
  /// </summary>
  public int LineStep
  {
    get
    {
      Reading();
      return LineStart();
    }
  }

  /// <summary>The step of the path the function folded over the input method opened; 0 for none.</summary>
  public int HeldStep
  {
    get
    {
      Reading();
      return Held();
    }
  }

  /// <summary>
  /// The function folded over the input method: the nearest one around the
  /// variable the line holds. Null while the line holds the field's own,
  /// where everything the dock is in shows on the line.
  /// </summary>
  public OverlayPiece Around
  {
    get
    {
      Reading();
      int held = Held();
      return held > 0 ? _path[held].Owner : null;
    }
  }

  /// <summary>Which of <see cref="Around"/>'s slots the dock is in; -1 for none.</summary>
  public int AroundSlot
  {
    get
    {
      Reading();
      int held = Held();
      return held > 0 ? _path[held].Slot : -1;
    }
  }

  /// <summary>What <see cref="Around"/>'s answers must give, where that function sits.</summary>
  public OverlayValueType AroundGives
  {
    get
    {
      Reading();
      return GivesAt(Held());
    }
  }

  /// <summary>
  /// The function whose slot the dock is in: the nearest around the variable
  /// open (a comparison in a list counts as the list's row). Null at the
  /// field's own variable. Its input method opens up around the slot's.
  /// </summary>
  public OverlayPiece Inside
  {
    get
    {
      Reading();
      int at = Innermost();
      return at > 0 ? _path[at].Owner : null;
    }
  }

  /// <summary>Which of <see cref="Inside"/>'s slots the dock is in; -1 for none.</summary>
  public int InsideSlot
  {
    get
    {
      Reading();
      int at = Innermost();
      return at > 0 ? _path[at].Slot : -1;
    }
  }

  /// <summary>What <see cref="Inside"/>'s answers must give, where that function sits.</summary>
  public OverlayValueType InsideGives
  {
    get
    {
      Reading();
      return GivesAt(Innermost());
    }
  }

  // What the function opened at step <paramref name="step"/> must give where it sits; the field's own type for none.
  private OverlayValueType GivesAt(int step)
  {
    if (step == 0)
      return Kind;
    FormulaFrame outside = _path[step - 1];
    return InCalculation(outside.Variable, _path[step].Outer) ? OverlayValueType.Number : outside.Type;
  }

  // The nearest step into a function that opens up around the dock's input method; 0 for none.
  private int Innermost()
  {
    for (int i = _path.Count - 1; i > 0; i--)
      if (Folds(i))
        return i;
    return 0;
  }

  // Where the line starts: the function slot (or the field) holding the innermost function the dock is in.
  private int LineStart()
  {
    int inner = InnerFunction(_path.Count - 1);
    return inner == 0 ? 0 : InnerFunction(inner - 1);
  }

  // The innermost function the dock is in, laid out on the line with its slots; null for none.
  private OverlayPiece LineFunction()
  {
    int inner = InnerFunction(_path.Count - 1);
    return inner > 0 ? _path[inner].Owner : null;
  }

  // The nearest step at or before <paramref name="from"/> that goes into a function's slot; 0 for none.
  private int InnerFunction(int from)
  {
    for (int i = from; i > 0; i--)
      if (_path[i].Owner?.Kind == OverlayPieceKind.Function)
        return i;
    return 0;
  }

  // The function folded over the input method: the nearest that folds at or before where the line starts; 0 for none.
  private int Held()
  {
    for (int i = LineStart(); i > 0; i--)
      if (Folds(i))
        return i;
    return 0;
  }

  // Whether step <paramref name="step"/> goes into a function that folds over the input method: any
  // function but a comparison in a list, which the list shows as one of its rows.
  private bool Folds(int step)
  {
    OverlayPiece owner = _path[step].Owner;
    if (owner == null || owner.Kind != OverlayPieceKind.Function)
      return false;
    return !(
      OverlayFunctions.Is(owner, OverlayFunctions.Comparison)
      && step > 1
      && OverlayFunctions.IsList(_path[step - 1].Owner)
    );
  }

  /// <summary>
  /// One step back out (Esc): out of the slot the dock is in, as far as the
  /// nearest function, which is picked again. False at the field, with no
  /// further out.
  /// </summary>
  public bool Leave()
  {
    if (_path.Count <= 1)
      return false;
    Unwind();
    Changed();
    return true;
  }

  /// <summary>
  /// Out of the function folded over the input method (its strip's back),
  /// which is picked again. False with none folded.
  /// </summary>
  public bool LeaveFolded()
  {
    int held = Held();
    if (held == 0)
      return false;
    OutTo(held);
    Changed();
    return true;
  }

  /// <summary>Out of the function the dock is <see cref="Inside"/>, which is picked again. False in none.</summary>
  public bool LeaveInside()
  {
    int at = Innermost();
    if (at == 0)
      return false;
    OutTo(at);
    Changed();
    return true;
  }

  /// <summary>From inside a slot of <see cref="Inside"/> straight into its slot <paramref name="slot"/>.</summary>
  public bool HopInside(int slot)
  {
    int at = Innermost();
    if (at == 0)
      return false;
    OutTo(at);
    if (CanEnter(slot))
      Open(slot);
    Changed();
    return true;
  }

  /// <summary>
  /// From inside the function folded over the input method straight into its
  /// slot <paramref name="slot"/>, without coming out in between.
  /// </summary>
  public bool Hop(int slot)
  {
    int held = Held();
    if (held == 0)
      return false;
    OutTo(held);
    if (CanEnter(slot))
      Open(slot);
    Changed();
    return true;
  }

  // Out to the nearest function that folds, through any group or row inside its slot, without telling the readers yet.
  private void Unwind()
  {
    while (_path.Count > 1)
    {
      bool folds = Folds(_path.Count - 1);
      FormulaFrame left = _path[_path.Count - 1];
      _path.RemoveAt(_path.Count - 1);
      _selected = left.Outer;
      if (folds)
        break;
    }
  }

  // Back out until step <paramref name="step"/> is left too, the piece it opened picked, without telling the readers yet.
  private void OutTo(int step)
  {
    while (_path.Count > step)
    {
      FormulaFrame left = _path[_path.Count - 1];
      _path.RemoveAt(_path.Count - 1);
      _selected = left.Outer;
    }
  }

  /// <summary>
  /// Goes to where what is in the way (<see cref="Problem"/>) can be seen:
  /// a function's empty slot shows on that function, so it is picked,
  /// however far in or out it is. Where it already shows, the dock stays.
  /// </summary>
  public void FaceProblem()
  {
    OverlayPiece at = _problem?.Owner;
    if (at == null || _root == null || at == SelectedPiece || at == Around || at == LineFunction())
      return;
    List<FormulaStep> route = new();
    if (Find(_root, at, route, out int index))
      SelectAt(route, index);
  }

  // The way from a variable to a piece somewhere in it: each step a piece and the slot of it gone into.
  private static bool Find(OverlayVariable variable, OverlayPiece piece, List<FormulaStep> route, out int index)
  {
    for (int i = 0; i < variable.Count; i++)
    {
      if (variable[i] == piece)
      {
        index = i;
        return true;
      }
      OverlayVariable[] slots = variable[i].Slots;
      for (int slot = 0; slot < slots.Length; slot++)
      {
        route.Add(new FormulaStep(i, slot));
        if (Find(slots[slot], piece, route, out index))
          return true;
        route.RemoveAt(route.Count - 1);
      }
    }
    index = -1;
    return false;
  }

  // ---- The keypad ----

  public bool CanPress(char key)
  {
    if (!Active)
      return false;
    if (key == '(')
      return CanOpenGroup();
    if (key == ')')
      return CanCloseGroup();
    OverlayVariable working = Working;
    OverlayValueType kind = Kind;
    OverlayPiece picked = SelectedPiece;
    if (kind == OverlayValueType.Compare)
      // A comparison key changes the picked comparison, or puts one in an empty slot; a condition there is picked away first.
      return IsCompare(key)
        && (
          Path.Count == 1
          || OverlayVariableTypes.SignFits(key, OverlayVariableTypes.ComparisonType(Path[Path.Count - 1].Owner))
        )
        && (picked != null ? picked.Kind == OverlayPieceKind.Compare && picked.Op != key : working.Count == 0);
    if (IsCompare(key))
      return false;
    // A time is typed on the keypad with its colons: "14:30:00".
    if (
      picked is { Kind: OverlayPieceKind.Time }
      || (kind == OverlayValueType.Time && picked == null && working.Count == 0)
    )
      return CanTypeTime(picked, key);
    if (key == ':')
      return false;
    if (
      kind != OverlayValueType.Number
      && kind != OverlayValueType.Any
      && kind != OverlayValueType.Comparable
      && kind != OverlayValueType.Time
    )
      return false;
    if (char.IsDigit(key) || key == '.')
    {
      if (picked != null && picked.Kind == OverlayPieceKind.Number)
        return key == '.'
          ? picked.Text.IndexOf('.') < 0 && Digits(picked.Text) < OverlayVariable.MaxDigits
          : Digits(picked.Text) < OverlayVariable.MaxDigits;
      // A new number starts in an empty variable or after an operator; a
      // value picked is joined with an operator first, never typed over.
      OverlayPiece last = picked ?? working.Last;
      return (last == null || last.Kind == OverlayPieceKind.Operator) && working.Count < OverlayVariable.MaxPieces;
    }
    char op = OverlayVariable.NormalizeOperator(key);
    if (op == '\0')
      return false;
    if (picked == null && working.Count == 0)
      return op == '-';
    if (picked != null && picked.Kind == OverlayPieceKind.Operator)
      return picked.Op != op;
    OverlayPiece before = picked ?? working.Last;
    // A lone "-" needs its digits first; words and colors can't be calculated with.
    if (before == null || (before.Kind == OverlayPieceKind.Number && !before.HasNumber))
      return false;
    return Calculable(before) && working.Count < OverlayVariable.MaxPieces;
  }

  /// <summary>Applies a keypad key: digits type into the picked number, an operator joins the next number to it.</summary>
  public bool Press(char key)
  {
    if (!CanPress(key))
      return false;
    if (key == '(')
    {
      OpenGroup();
      return true;
    }
    if (key == ')')
      return Back();
    OverlayVariable working = Working;
    OverlayPiece picked = SelectedPiece;
    if (
      picked is { Kind: OverlayPieceKind.Time }
      || (Kind == OverlayValueType.Time && picked == null && working.Count == 0)
    )
    {
      if (picked is { Kind: OverlayPieceKind.Time })
        picked.Text += key;
      else
        Put(
          OverlayPiece.TimePiece(
            key == ':' ? "0:"
            : key == '.' ? "0."
            : key.ToString()
          )
        );
      Commit();
      return true;
    }
    if (Kind == OverlayValueType.Compare)
    {
      if (picked != null)
        picked.Op = key;
      else
      {
        working.Add(OverlayPiece.ComparePiece(key));
        _selected = 0;
      }
      Commit();
      return true;
    }
    if (char.IsDigit(key) || key == '.')
    {
      if (picked != null && picked.Kind == OverlayPieceKind.Number)
      {
        _newOperand = null;
        string text = picked.Text;
        // "0" then "7" is "7", not "07".
        if (key != '.' && (text == "0" || text == "-0"))
          text = text.Substring(0, text.Length - 1);
        picked.Text = text + (key == '.' && (text.Length == 0 || text[text.Length - 1] == '-') ? "0." : key.ToString());
      }
      else
        Put(OverlayPiece.NumberPiece(key == '.' ? "0." : key.ToString()));
      Commit();
      return true;
    }
    char op = OverlayVariable.NormalizeOperator(key);
    if (picked == null && working.Count == 0)
    {
      // A leading minus starts a negative number.
      InsertAfter(OverlayPiece.NumberPiece("-"));
      Commit();
      return true;
    }
    if (picked != null && picked.Kind == OverlayPieceKind.Operator)
      picked.Op = op;
    else
    {
      // An operator brings the number after it, picked to be typed over, so
      // a calculation never ends in an operator.
      InsertAfter(OverlayPiece.OperatorPiece(op));
      _newOperand = OverlayPiece.NumberPiece("0");
      InsertAfter(_newOperand);
    }
    Commit();
    return true;
  }

  // A digit, a point or a colon fits a time while it still reads as one: at most hours, minutes and seconds, decimals last.
  private static bool CanTypeTime(OverlayPiece picked, char key)
  {
    if (!char.IsDigit(key) && key != '.' && key != ':')
      return false;
    string text = (picked?.Text ?? "") + key;
    if (text.Length > 12)
      return false;
    if (key == ':' && text.IndexOf('.') >= 0)
      return false;
    string seconds = text.Substring(text.LastIndexOf(':') + 1);
    if (key == '.' && seconds.IndexOf('.') != seconds.Length - 1)
      return false;
    return OverlayTimes.TryParse(text.EndsWith(":") || text.EndsWith(".") ? text + "0" : text, out _);
  }

  // A group opens where a number could start: in an empty place, after an operator, or over the number an operator brought.
  private bool CanOpenGroup()
  {
    OverlayValueType kind = Kind;
    if (kind != OverlayValueType.Number && kind != OverlayValueType.Any && kind != OverlayValueType.Comparable)
      return false;
    OverlayVariable working = Working;
    if (working.Count >= OverlayVariable.MaxPieces || _path.Count > 12)
      return false;
    OverlayPiece picked = SelectedPiece;
    if (picked == null)
      return working.Count == 0 || working.Last.Kind == OverlayPieceKind.Operator;
    if (picked.Kind == OverlayPieceKind.Operator)
      return true;
    // A number, a value or a function picked goes into the group it opens, to calculate on inside it.
    return Calculable(picked);
  }

  // A group closes from inside it once it holds something.
  private bool CanCloseGroup() =>
    _path.Count > 1 && _path[_path.Count - 1].Owner?.Kind == OverlayPieceKind.Group && !Working.IsEmpty;

  // A group opens and the dock goes into it: after an operator, in an empty place or over the number an operator
  // brought, an empty one; around the picked number, value or function otherwise, which stays picked inside it.
  private void OpenGroup()
  {
    OverlayPiece picked = SelectedPiece;
    // The number an operator brought, to be typed over, gives its place to an empty group.
    bool typedOver =
      picked is { Kind: OverlayPieceKind.Number }
      && _selected > 0
      && Working[_selected - 1].Kind == OverlayPieceKind.Operator;
    bool around = picked != null && picked.Kind != OverlayPieceKind.Operator && !typedOver;
    OverlayPiece group = OverlayPiece.GroupPiece(around ? new OverlayVariable(picked) : new OverlayVariable());
    if (around || typedOver)
      Working.Set(_selected, group);
    else
      InsertAfter(group);
    _typed = true;
    _problem = Check();
    Open(0);
    if (!around)
      _selected = -1;
    Changed();
  }

  public bool CanBackspace => Active && SelectedPiece is { Kind: OverlayPieceKind.Number };

  /// <summary>
  /// Whether backspace (the keyboard's or the keypad's) has a step to take
  /// back: a digit, a letter, or the picked piece (with nothing picked, the
  /// last one), an operator among them.
  /// </summary>
  public bool CanErase
  {
    get
    {
      if (!Active || Working.Count == 0)
        return false;
      OverlayPiece piece = SelectedPiece ?? Working.Last;
      return piece.Kind == OverlayPieceKind.Number
        || piece.Kind == OverlayPieceKind.Time
        || piece.Kind == OverlayPieceKind.Text && piece.Text.Length > 0
        || Kind != OverlayValueType.Compare && Kind != OverlayValueType.Point;
    }
  }

  /// <summary>
  /// Takes the picked number's last digit away: its last digit leaves 0, and
  /// 0 goes with the number (<see cref="Remove"/>).
  /// </summary>
  public bool Backspace()
  {
    if (!CanBackspace)
      return false;
    OverlayPiece piece = SelectedPiece;
    string text = piece.Text;
    if (text.Length > 1 && text != "-0")
      piece.Text = text.Substring(0, text.Length - 1);
    else if (text != "0")
      piece.Text = "0";
    else
      return Remove();
    if (piece.Text == "-")
      piece.Text = "0";
    Commit();
    return true;
  }

  /// <summary>
  /// Takes back one step of what was put in, as backspace on the keyboard
  /// does: a digit of the picked number, a letter of the picked words, else
  /// the picked value whole. With nothing picked it is the last one put in.
  /// </summary>
  public bool Erase()
  {
    if (!Active)
      return false;
    OverlayVariable working = Working;
    if (working.Count == 0)
      return false;
    if (_selected < 0 || _selected >= working.Count)
      _selected = working.Count - 1;
    OverlayPiece piece = working[_selected];
    if (piece.Kind == OverlayPieceKind.Number)
      return Backspace();
    if (piece.Kind == OverlayPieceKind.Time && piece.Text.Length > 1)
    {
      piece.Text = piece.Text.Substring(0, piece.Text.Length - 1);
      Commit();
      return true;
    }
    if (piece.Kind == OverlayPieceKind.Text && piece.Text.Length > 0)
    {
      // A letter outside the basic plane is two chars: both go.
      int cut = piece.Text.Length > 1 && char.IsLowSurrogate(piece.Text[piece.Text.Length - 1]) ? 2 : 1;
      piece.Text = piece.Text.Substring(0, piece.Text.Length - cut);
      Commit();
      return true;
    }
    if (CanRemove)
      return Remove();
    Changed();
    return false;
  }

  /// <summary>
  /// Whether a picked piece can be taken out: anything but what a
  /// comparison's or a point's field holds, which is swapped for another,
  /// never left empty.
  /// </summary>
  public bool CanRemove =>
    Active && SelectedPiece != null && Kind != OverlayValueType.Compare && Kind != OverlayValueType.Point;

  /// <summary>
  /// Takes the picked piece out (지우기). In a calculation its operator goes
  /// with it, so what is left still calculates: the number after an
  /// operator takes that operator, a picked operator takes the number after it.
  /// </summary>
  public bool Remove()
  {
    if (!CanRemove)
      return false;
    OverlayVariable working = Working;
    int index = _selected;
    if (working[index].Kind == OverlayPieceKind.Operator)
    {
      int count = index + 1 < working.Count ? 2 : 1;
      for (int i = 0; i < count; i++)
        working.RemoveAt(index);
      _selected = index - 1;
    }
    else if (index > 0 && working[index - 1].Kind == OverlayPieceKind.Operator)
    {
      working.RemoveAt(index);
      working.RemoveAt(index - 1);
      _selected = index - 2;
    }
    else if (index + 1 < working.Count && working[index + 1].Kind == OverlayPieceKind.Operator)
    {
      working.RemoveAt(index + 1);
      working.RemoveAt(index);
      _selected = Math.Min(index, working.Count - 1);
    }
    else
    {
      working.RemoveAt(index);
      _selected = working.Count == 0 ? -1 : Math.Min(index, working.Count - 1);
    }
    if (_selected >= working.Count)
      _selected = working.Count - 1;
    Commit();
    return true;
  }

  // ---- What input methods set ----

  /// <summary>The picked words become <paramref name="words"/>.</summary>
  /// <summary>The picked words become <paramref name="words"/>; an empty place for words takes them.</summary>
  public void SetText(string words)
  {
    if (
      !string.IsNullOrEmpty(words)
      && PutWhereEmpty(OverlayPiece.TextPiece(words), OverlayValueType.Text, OverlayValueType.Any)
    )
      return;
    OverlayPiece piece = SelectedPiece;
    if (piece == null || piece.Kind != OverlayPieceKind.Text || piece.Text == (words ?? ""))
      return;
    piece.Text = words ?? "";
    Commit();
  }

  /// <summary>
  /// The key pressed (<paramref name="name"/>, Unity's name for it) goes in:
  /// into the picked key, or where a key is asked for and nothing is yet.
  /// </summary>
  public void SetKey(string name)
  {
    if (string.IsNullOrEmpty(name))
      return;
    if (PutWhereEmpty(OverlayPiece.KeyPiece(name), OverlayValueType.Key, OverlayValueType.Key))
      return;
    OverlayPiece piece = SelectedPiece;
    if (piece == null || piece.Kind != OverlayPieceKind.Key || piece.Text == name)
      return;
    piece.Text = name;
    Commit();
  }

  /// <summary>Whether the picked piece, or the empty place, takes a key pressed now.</summary>
  public bool TakesKey =>
    Active
    && (
      SelectedPiece is { Kind: OverlayPieceKind.Key }
      || (SelectedPiece == null && Working.IsEmpty && Kind == OverlayValueType.Key)
    );

  /// <summary>The picked image becomes the one named <paramref name="name"/>.</summary>
  public void SetImage(string name)
  {
    if (PutWhereEmpty(OverlayPiece.ImagePiece(name ?? ""), OverlayValueType.Image, OverlayValueType.Paint))
      return;
    OverlayPiece piece = SelectedPiece;
    if (piece == null || piece.Kind != OverlayPieceKind.Image || piece.Text == (name ?? ""))
      return;
    piece.Text = name ?? "";
    Commit();
  }

  /// <summary>The picked color becomes <paramref name="color"/>: one picked by hand, or the highlight color.</summary>
  public void SetColor(OverlayPiece color)
  {
    if (PutWhereEmpty(color, OverlayValueType.Color, OverlayValueType.Paint))
      return;
    OverlayPiece piece = SelectedPiece;
    if (piece == null || !piece.IsOwnColor || piece.SameAs(color))
      return;
    Working.Set(_selected, color);
    Commit();
  }

  /// <summary>
  /// The picked font becomes the one <paramref name="key"/> names; where no
  /// font is picked and a font goes (an empty font, a condition's empty
  /// answer), it goes in as one.
  /// </summary>
  public void SetFont(string key)
  {
    OverlayPiece piece = SelectedPiece;
    if (piece != null && piece.Kind == OverlayPieceKind.Font)
    {
      if (piece.Text == (key ?? ""))
        return;
      piece.Text = key ?? "";
      Commit();
      return;
    }
    if (Kind != OverlayValueType.Font || (piece != null && piece.Kind != OverlayPieceKind.Font && !Working.IsEmpty))
      return;
    Put(OverlayPiece.FontPiece(key));
    Commit();
  }

  /// <summary>The picked point becomes <paramref name="point"/>.</summary>
  public void SetPoint(OverlayGrowth point)
  {
    if (PutWhereEmpty(OverlayPiece.PointPiece(point), OverlayValueType.Point, OverlayValueType.Point))
      return;
    OverlayPiece piece = SelectedPiece;
    if (piece == null || piece.Kind != OverlayPieceKind.Point || piece.Point == point)
      return;
    piece.Point = point;
    Commit();
  }

  /// <summary>
  /// Slot <paramref name="slot"/> of the picked function holds
  /// <paramref name="number"/> alone now: how many decimals or whole digits
  /// digits keep, pressed on the number its input method writes.
  /// </summary>
  public void SetSlot(int slot, double number)
  {
    OverlayPiece piece = SelectedPiece;
    if (piece == null || piece.Kind != OverlayPieceKind.Function || slot < 0 || slot >= piece.Slots.Length)
      return;
    OverlayVariable held = piece.Slots[slot];
    string text = OverlayVariable.NumberText(number);
    if (held.Count == 1 && held[0].Kind == OverlayPieceKind.Number && held[0].Text == text)
      return;
    held.Clear();
    held.Add(OverlayPiece.NumberPiece(text));
    Commit();
  }

  /// <summary>The picked true or false becomes <paramref name="value"/>; an empty place for one takes it.</summary>
  public void SetBool(bool value)
  {
    if (PutWhereEmpty(OverlayPiece.BoolPiece(value), OverlayValueType.Bool, OverlayValueType.Bool))
      return;
    OverlayPiece piece = SelectedPiece;
    if (piece == null || piece.Kind != OverlayPieceKind.Bool || piece.Bool == value)
      return;
    piece.Bool = value;
    Commit();
  }

  // An input method writes a fixed value: where the place is empty and takes <paramref name="a"/> or
  // <paramref name="b"/>, <paramref name="piece"/> goes in and is picked. False anywhere else.
  private bool PutWhereEmpty(OverlayPiece piece, OverlayValueType a, OverlayValueType b)
  {
    if (!Active || SelectedPiece != null || !Working.IsEmpty || (Kind != a && Kind != b))
      return false;
    Put(piece);
    Commit();
    return true;
  }

  // ---- Functions ----

  /// <summary>The picked function, when one is picked; null otherwise.</summary>
  public OverlayFunction PickedFunction
  {
    get
    {
      Reading();
      return OverlayFunctions.Of(SelectedPiece);
    }
  }

  /// <summary>
  /// The picked function becomes <paramref name="key"/>, one of its family
  /// (smallest and largest; round, floor and ceil; all and any): its slots
  /// keep what they hold.
  /// </summary>
  public void SetFunction(string key)
  {
    OverlayPiece piece = SelectedPiece;
    OverlayFunction from = OverlayFunctions.Of(piece);
    if (from == null || !OverlayFunctions.TryGet(key, out OverlayFunction to) || to.Family != from.Family)
      return;
    if (piece.Text == key || !to.Fits(piece.Slots.Length))
      return;
    piece.Text = key;
    Commit();
  }

  /// <summary>Whether the picked function can take one more of what repeats in it: a number, a color, a row, an answer.</summary>
  public bool CanGrow
  {
    get
    {
      Reading();
      OverlayPiece piece = SelectedPiece;
      return OverlayFunctions.Of(piece)?.CanGrow(piece.Slots.Length) == true;
    }
  }

  /// <summary>Whether the picked function can let one of what repeats in it go.</summary>
  public bool CanShrink
  {
    get
    {
      Reading();
      OverlayPiece piece = SelectedPiece;
      return OverlayFunctions.Of(piece)?.CanShrink(piece.Slots.Length) == true;
    }
  }

  /// <summary>
  /// One more of what repeats in the picked function, at its end: another
  /// number to compare, a color to mix, a comparison row, a step with a
  /// bound a little past the last, an answer to pick.
  /// </summary>
  public void Grow()
  {
    OverlayPiece piece = SelectedPiece;
    OverlayFunction function = OverlayFunctions.Of(piece);
    if (function == null || !function.CanGrow(piece.Slots.Length))
      return;
    int at = piece.Slots.Length;
    for (int i = 0; i < function.Repeat.Length; i++)
      piece.InsertSlot(at + i, StartOf(function, piece, at + i));
    Commit();
  }

  /// <summary>The group of repeating slots slot <paramref name="slot"/> of the picked function is in goes.</summary>
  public void Shrink(int slot)
  {
    OverlayPiece piece = SelectedPiece;
    OverlayFunction function = OverlayFunctions.Of(piece);
    if (function == null || !function.CanShrink(piece.Slots.Length))
      return;
    int start = function.GroupStart(slot);
    if (start < 0)
      return;
    for (int i = 0; i < function.Repeat.Length; i++)
      piece.RemoveSlot(start);
    Commit();
  }

  // What a slot added to a function starts with.
  private static OverlayVariable StartOf(OverlayFunction function, OverlayPiece piece, int slot)
  {
    switch (function.Key)
    {
      // One more comparison, empty, as everything put in starts.
      case OverlayFunctions.All:
      case OverlayFunctions.Any:
        return new OverlayVariable(OverlayFunctions.BlankComparison());
      default:
        return new OverlayVariable();
    }
  }

  // ---- Values ----

  /// <summary>
  /// Whether <paramref name="value"/> may be dropped on <paramref name="slot"/>
  /// at all, before it opens: a value whose type the field can hold, or one
  /// made on the spot.
  /// </summary>
  public static bool Accepts(FormulaSlot slot, OverlayValueDefinition value)
  {
    if (slot == null)
      return false;
    OverlayValueType type = OverlayVariableTypes.TypeOf(value);
    if (type == OverlayValueType.Image)
      return slot.Type == OverlayValueType.Image || slot.Type == OverlayValueType.Paint;
    // Numbers, words and true or false also go into a comparison or a function's slot, wherever it is;
    // so does anything made on the spot. Where exactly it goes is checked once the field is open.
    return OverlayVariableTypes.Fits(slot.Type, type)
      || type == OverlayValueType.Number
      || type == OverlayValueType.Text
      || type == OverlayValueType.Bool
      || value.IsMaker;
  }

  // A text run is one expression. Only an operator's new operand or a slot
  // inside that expression takes another value. Functions can still wrap it.
  public bool InsertsBeside(OverlayValueDefinition value) =>
    Active
    && Slot.IsText
    && _path.Count == 1
    && !Working.IsEmpty
    && !Wraps(value)
    && SelectedPiece?.Kind != OverlayPieceKind.Operator
    && (_newOperand == null || _newOperand != SelectedPiece);

  /// <summary>Whether <paramref name="value"/> can go where values go now: after the picked piece, or in its place.</summary>
  public bool CanDrop(OverlayValueDefinition value)
  {
    // A gradient is a whole color of its own: only a color field itself takes one.
    if (value.Id == OverlayValueId.MakeGradient)
      return Active
        && _path.Count == 1
        && (Kind == OverlayValueType.Color || Kind == OverlayValueType.Paint)
        && (Slot?.TakesGradient ?? true);
    if (!Active)
      return false;
    if (InsertsBeside(value))
      return true;
    OverlayPiece piece = PieceFor(value);
    // A function picked while a piece is picked takes that piece in: it must give what the piece's place
    // takes, and have a slot the piece fits.
    if (Wraps(value))
    {
      OverlayValueType place = NeededAt(_selected, replacing: true);
      OverlayPiece made = Made(value, place);
      return made != null
        && OverlayVariableTypes.Fits(place, OverlayVariableTypes.TypeOf(made))
        && WrapSlot(made, SelectedPiece, place) >= 0;
    }
    OverlayValueType needed = NeededAt(_selected, Replaces());
    OverlayValueType found = OverlayVariableTypes.TypeOf(piece);
    // A comparison or a point goes only where one is needed, and only one or a condition goes there.
    bool own = needed == OverlayValueType.Compare || needed == OverlayValueType.Point;
    if (own)
      return found == needed || (needed == OverlayValueType.Point && OverlayFunctions.Of(piece)?.FollowsPlace == true);
    // An image only fills a shape: it goes nowhere else, not even where anything goes.
    if (found == OverlayValueType.Image)
      return needed == OverlayValueType.Image || needed == OverlayValueType.Paint;
    return OverlayVariableTypes.Fits(needed, found)
      && found != OverlayValueType.Compare
      && found != OverlayValueType.Point;
  }

  /// <summary>
  /// <paramref name="value"/> goes into <paramref name="slot"/> (which the
  /// keypad then has): after the picked piece, or in its place where two
  /// values can't sit side by side. A value made on the spot becomes a new
  /// piece of its kind and is picked.
  /// </summary>
  public FormulaDropResult Drop(FormulaSlot slot, OverlayValueDefinition value)
  {
    // An open function validates its own input. Its outer field can have a different type,
    // such as a list inside Includes in a numeric Condition.
    if (slot == null || ((!Active || _slot.Key != slot.Key) && !Accepts(slot, value)))
      return FormulaDropResult.Refused;
    Activate(slot);
    if (!CanDrop(value) || InsertsBeside(value))
      return FormulaDropResult.Refused;
    if (Wraps(value))
    {
      // The picked piece goes into the function's first slot it fits, and the function stands in its place, picked.
      OverlayValueType place = NeededAt(_selected, replacing: true);
      OverlayPiece taken = SelectedPiece;
      OverlayPiece function = Made(value, place);
      OverlayVariable into = function.Slots[WrapSlot(function, taken, place)];
      into.Clear();
      into.Add(taken);
      CutLikeTheGame(function);
      Working.Set(_selected, function);
      Commit();
      return FormulaDropResult.Applied;
    }
    FormulaFrame frame = _path[_path.Count - 1];
    bool fillsDigits = frame.Slot == OverlayFunctions.DigitsValue && frame.Variable.IsEmpty;
    Put(Made(value, NeededAt(_selected, Replaces())));
    if (fillsDigits)
      CutLikeTheGame(frame.Owner);
    _newOperand = null;
    Commit();
    return FormulaDropResult.Applied;
  }

  // New digits round to the nearest. Given a value the game cuts (progress, X-Accuracy), they start rounding down
  // like it, so 99.5 never reads 100; the player can still choose another way.
  private static void CutLikeTheGame(OverlayPiece digits)
  {
    if (
      !OverlayFunctions.Is(digits, OverlayFunctions.Round)
      || !digits.Slots[OverlayFunctions.DigitsValue].IsSingleValue(out OverlayValueId id)
    )
      return;
    OverlayValueDefinition value = OverlayValueCatalog.Get(id);
    if (value.HasDigits && value.Rounding != OverlayRounding.Nearest)
      digits.Text = OverlayFunctions.Floor;
  }

  // A function picked while a value is picked wraps that value: a game value, words or another function. A number,
  // a color or anything else written by hand (what a field opens with picked) is replaced by the example instead.
  private bool Wraps(OverlayValueDefinition value) =>
    value.IsFunction
    && SelectedPiece is { } picked
    && picked.Kind is OverlayPieceKind.Value or OverlayPieceKind.Function or OverlayPieceKind.Text;

  // The first slot of <paramref name="function"/>, sitting where <paramref name="place"/> is asked for, that
  // <paramref name="piece"/> fits; -1 for none.
  private static int WrapSlot(OverlayPiece function, OverlayPiece piece, OverlayValueType place)
  {
    OverlayValueType type = OverlayVariableTypes.TypeOf(piece);
    // A condition, steps or the like gives what its place takes.
    if (type == OverlayValueType.Any)
      type = place;
    for (int i = 0; i < function.Slots.Length; i++)
    {
      OverlayValueType slot = OverlayVariableTypes.SlotType(function, i, place);
      if (slot == OverlayValueType.Compare || slot == OverlayValueType.Point && type != OverlayValueType.Point)
        continue;
      if (type == OverlayValueType.Image && slot != OverlayValueType.Image && slot != OverlayValueType.Paint)
        continue;
      if (OverlayVariableTypes.Fits(slot, type))
        return i;
    }
    return -1;
  }

  /// <summary>
  /// The piece a value put where <paramref name="place"/> is asked for
  /// becomes: a function comes with its slots empty, to be filled; anything
  /// else as <see cref="PieceFor"/>.
  /// </summary>
  public static OverlayPiece Made(OverlayValueDefinition value, OverlayValueType place) => PieceFor(value);

  /// <summary>The piece a value becomes: a reference to a live value, or a new piece of a made kind.</summary>
  public static OverlayPiece PieceFor(OverlayValueDefinition value) =>
    value.Id switch
    {
      OverlayValueId.MakeNumber => OverlayPiece.NumberPiece("0"),
      OverlayValueId.MakeText => OverlayPiece.TextPiece(""),
      OverlayValueId.MakeBool => OverlayPiece.BoolPiece(true),
      OverlayValueId.MakeFalse => OverlayPiece.BoolPiece(false),
      OverlayValueId.MakeGroup => OverlayPiece.GroupPiece(new OverlayVariable()),
      OverlayValueId.MakePoint => OverlayPiece.PointPiece(OverlayGrowth.Auto),
      OverlayValueId.CustomColor => OverlayPiece.ColorPiece("#FFFFFF"),
      OverlayValueId.MakeImage => OverlayPiece.ImagePiece(""),
      OverlayValueId.MakeDefaultFont => OverlayPiece.FontPiece(""),
      OverlayValueId.MakeKey => OverlayPiece.KeyPiece(""),
      OverlayValueId.MakeTime => OverlayPiece.TimePiece(""),
      _ when value.IsFunction => OverlayFunctions.Blank(OverlayFunctions.MadeBy(value.Id)?.Key),
      _ => OverlayPiece.ValuePiece(value.Id),
    };

  // ---- Where things go ----

  // Puts a value after the picked piece, or in its place where it can't sit beside it.
  private void Put(OverlayPiece piece)
  {
    OverlayVariable working = Working;
    if (Replaces())
    {
      int index = _selected >= 0 ? _selected : working.Count - 1;
      working.Set(index, piece);
      _selected = index;
      return;
    }
    InsertAfter(piece);
  }

  // A value replaces the picked one unless it can sit beside it (in Any) or follows an operator.
  private bool Replaces()
  {
    OverlayVariable working = Working;
    if (working == null || working.Count == 0)
      return false;
    if (Kind == OverlayValueType.Compare || Kind == OverlayValueType.Point)
      return true;
    OverlayPiece at = _selected >= 0 ? working[_selected] : working.Last;
    if (at.Kind == OverlayPieceKind.Operator)
      return false;
    if (Kind != OverlayValueType.Any || _path.Count > 1)
      return true;
    // In Any, a value beside a calculation's number would join nothing: it replaces that number.
    int index = _selected >= 0 ? _selected : working.Count - 1;
    return InCalculation(working, index);
  }

  private void InsertAfter(OverlayPiece piece)
  {
    OverlayVariable working = Working;
    int at = _selected >= 0 ? _selected + 1 : working.Count;
    working.Insert(at, piece);
    _selected = at;
  }

  // What a piece put at <paramref name="index"/> (in its place, or after it) must give.
  private OverlayValueType NeededAt(int index, bool replacing)
  {
    OverlayVariable working = Working;
    OverlayValueType kind = Kind;
    if (working == null || working.Count == 0)
      return kind;
    if (index < 0)
      index = working.Count - 1;
    if (!replacing)
      return working[index].Kind == OverlayPieceKind.Operator ? OverlayValueType.Number : kind;
    return InCalculation(working, index) ? OverlayValueType.Number : kind;
  }

  private static bool InCalculation(OverlayVariable variable, int index) =>
    (index > 0 && variable[index - 1].Kind == OverlayPieceKind.Operator)
    || (index + 1 < variable.Count && variable[index + 1].Kind == OverlayPieceKind.Operator);

  private static bool Calculable(OverlayPiece piece)
  {
    OverlayValueType type = OverlayVariableTypes.TypeOf(piece);
    return type == OverlayValueType.Number || (type == OverlayValueType.Any && piece.Kind != OverlayPieceKind.Text);
  }

  private static bool IsCompare(char key) => key is '<' or '≤' or '=' or '≠' or '≥' or '>' or '~';

  private static int Digits(string text)
  {
    int digits = 0;
    foreach (char c in text)
      if (char.IsDigit(c))
        digits++;
    return digits;
  }

  // The variable changed in place: its readers follow, and the field takes it while it fits.
  private void Commit()
  {
    _typed = true;
    // Picking a different type on either side must never leave a hidden
    // invalid sign in the condition (for example, Includes > true).
    for (int i = _path.Count - 1; i > 0; i--)
    {
      OverlayPiece owner = _path[i].Owner;
      if (!OverlayFunctions.Is(owner, OverlayFunctions.If) && !OverlayFunctions.Is(owner, OverlayFunctions.Comparison))
        continue;
      OverlayVariable sign = owner.Slots[OverlayFunctions.Sign];
      if (
        sign.Count == 1
        && sign[0].Kind == OverlayPieceKind.Compare
        && !OverlayVariableTypes.SignFits(sign[0].Op, OverlayVariableTypes.ComparisonType(owner))
      )
        sign[0].Op = '=';
    }
    _problem = Check();
    Changed();
    if (_problem == null)
      _slot.Write(_root.Clone());
  }

  // What keeps the edit from being finished: why the field's variable can't be what the field needs.
  private OverlayTypeProblem Check() =>
    _root == null ? null : OverlayVariableTypes.Check(_root, _slot.Type, _slot.IsText);
}
