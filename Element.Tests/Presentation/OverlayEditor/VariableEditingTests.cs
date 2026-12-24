using System.Linq;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Presentation.OverlayEditor;

// The dock's variable: the keypad types into the picked number, values go
// after the picked piece or in its place, a function's slots open in turn,
// and the field takes a change only while it fits.
internal static class VariableEditingTests
{
  [Suite("the dock edits a variable piece by piece, into slots, and keeps a field that doesn't fit")]
  public static void Run()
  {
    TheKeypadTypesNumbers();
    ValuesGoInPlace();
    ConditionsOpenSlotByslot();
    FunctionsCompareInsideNumericFields();
    TheDockStepsOutAndAcross();
    GroupsAndPowers();
    FunctionsStartReady();
    FunctionsWrapThePickedValue();
    BackspaceInCalculations();
    GroupsAroundThePicked();
    BackspaceTakesBackOneStep();
  }

  private static (FormulaEditing Editing, OverlayVariable[] Saved) Field(OverlayValueType type, string start)
  {
    OverlayVariable[] saved = { OverlayVariable.Parse(start) };
    FormulaEditing editing = new();
    editing.Activate(new FormulaSlot("field", type, () => saved[0], variable => saved[0] = variable));
    return (editing, saved);
  }

  private static void TheKeypadTypesNumbers()
  {
    (FormulaEditing editing, OverlayVariable[] saved) = Field(OverlayValueType.Number, "40");
    Check(editing.SelectedPiece?.Text == "40", "a field opens with its last piece picked");
    editing.Press('5');
    Check(saved[0].Serialize() == "405", "digits go into the picked number");
    editing.Press('*');
    editing.Press('2');
    Check(saved[0].Serialize() == "405*2", "an operator joins the next number");
    editing.Press('.');
    Check(!editing.CanPress('.') && editing.Press('5') && saved[0].Serialize() == "405*2.5", "one point per number");
    editing.Backspace();
    editing.Backspace();
    Check(saved[0].Serialize() == "405*2", "backspace takes digits: " + saved[0].Serialize());
    editing.Backspace();
    Check(saved[0].Serialize() == "405*0" && editing.SelectedPiece?.Text == "0", "its last digit leaves 0");
    editing.Backspace();
    Check(saved[0].Serialize() == "405", "and 0 goes with its operator, so it still calculates");
    Check(!editing.CanPress('≥'), "comparisons only go in a condition's operator");

    // An operator brings the number after it, picked, so nothing ends in an operator.
    editing.Press('+');
    Check(
      editing.Root.Serialize() == "405+0" && editing.SelectedPiece?.Text == "0" && editing.Problem == null,
      "+ brings its 0, picked: " + editing.Root.Serialize()
    );
    editing.Press('7');
    Check(saved[0].Serialize() == "405+7", "a digit types over that 0");
    editing.SelectAt(null, 1);
    Check(
      editing.SelectedPiece?.Kind == OverlayPieceKind.Operator && editing.Remove(),
      "a picked operator can be removed"
    );
    Check(saved[0].Serialize() == "405", "and it takes the number it joined: " + saved[0].Serialize());
  }

  private static void ValuesGoInPlace()
  {
    (FormulaEditing editing, OverlayVariable[] saved) = Field(OverlayValueType.Number, "40");
    editing.Drop(editing.Slot, OverlayValueCatalog.Get(OverlayValueId.Combo));
    Check(saved[0].Serialize() == "combo", "in a number field a value replaces the picked one");
    Check(!editing.CanDrop(OverlayValueCatalog.Get(OverlayValueId.SongTitle)), "words don't fit a number");
    Check(
      editing.Drop(editing.Slot, OverlayValueCatalog.Get(OverlayValueId.SongTitle)) == FormulaDropResult.Refused,
      "and are refused"
    );
    (FormulaEditing text, OverlayVariable[] words) = Field(OverlayValueType.Any, "combo");
    OverlayValueDefinition accuracy = OverlayValueCatalog.Get(OverlayValueId.Accuracy);
    Check(
      text.InsertsBeside(accuracy) && text.Drop(text.Slot, accuracy) == FormulaDropResult.Refused,
      "an independent value must start another text run"
    );
    text.Press('*');
    Check(
      !text.InsertsBeside(accuracy) && text.Drop(text.Slot, accuracy) == FormulaDropResult.Applied,
      "an operator takes its operand in the same run"
    );
    Check(
      words[0].Serialize() == "{combo}*{accuracy}" && text.InsertsBeside(accuracy),
      "a completed calculation stays together"
    );
    (FormulaEditing literal, OverlayVariable[] typed) = Field(OverlayValueType.Any, "");
    literal.Drop(literal.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeText));
    Check(literal.SelectedPiece?.Kind == OverlayPieceKind.Text, "made words are picked, for the keyboard");
    literal.SetText("%");
    Check(typed[0].Serialize() == "\"%\"", "the keyboard types into them");
  }

  private static void ConditionsOpenSlotByslot()
  {
    (FormulaEditing editing, OverlayVariable[] saved) = Field(OverlayValueType.Number, "40");
    editing.Drop(editing.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeCondition));
    OverlayPiece condition = editing.Working[0];
    Check(
      OverlayFunctions.Is(condition, OverlayFunctions.If)
        && editing.SelectedPiece == condition
        && condition.Slots.Length == 5
        && condition.Slots[OverlayFunctions.Sign][0].Op == '=',
      "a condition comes in alone, picked, its test and answers empty: " + editing.Working.Serialize()
    );
    Check(
      editing.Problem != null && saved[0].Serialize() == "40",
      "the field keeps what it had until the condition is filled"
    );
    // Every slot is laid out on the line: a click picks it straight away.
    FormulaStep[] Into(params int[] slots)
    {
      FormulaStep[] route = new FormulaStep[slots.Length];
      for (int i = 0; i < slots.Length; i++)
        route[i] = new FormulaStep(0, slots[i]);
      return route;
    }
    editing.SelectAt(Into(OverlayFunctions.Left), -1);
    Check(
      editing.Path.Count == 2 && editing.Kind == OverlayValueType.Comparable,
      "the condition compares values directly"
    );
    editing.Drop(editing.Slot, OverlayValueCatalog.Get(OverlayValueId.Combo));
    editing.SelectAt(Into(OverlayFunctions.Sign), 0);
    Check(
      editing.Kind == OverlayValueType.Compare
        && editing.Press('>')
        && editing.Press('≥')
        && editing.Working.Count == 1
        && editing.Working[0].Op == '≥',
      "the sign starts at equality and can be changed in place"
    );
    editing.SelectAt(Into(OverlayFunctions.Right), -1);
    Check(editing.Kind == OverlayValueType.Number, "what it compares with follows what it compares: a number");
    foreach (char key in "100")
      editing.Press(key);
    editing.SelectAt(Into(OverlayFunctions.Then), -1);
    foreach (char key in "60")
      editing.Press(key);
    Check(editing.Problem != null && saved[0].Serialize() == "40", "with an answer still empty the field waits");
    editing.SelectAt(Into(OverlayFunctions.Otherwise), -1);
    foreach (char key in "50")
      editing.Press(key);
    Check(
      editing.Problem == null && saved[0].Serialize() == "if(all({combo}>=100);60;50)",
      "every slot filled, the field takes the condition: " + saved[0].Serialize()
    );
    editing.SelectAt(Into(OverlayFunctions.Left), 0);
    editing.Drop(editing.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeBool));
    editing.SelectAt(Into(OverlayFunctions.Sign), 0);
    Check(
      editing.SelectedPiece.Op == '=' && !editing.CanPress('>') && !editing.CanPress('≤') && editing.Press('≠'),
      "switching to Boolean immediately limits the sign, including keyboard input"
    );
    editing.SelectAt(Into(OverlayFunctions.Right), 0);
    editing.Drop(editing.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeFalse));
    Check(editing.Problem == null && saved[0].Serialize() == "if(all(true!=false);60;50)", "Boolean comparison saves");
  }

  private static void FunctionsCompareInsideNumericFields()
  {
    (FormulaEditing editing, OverlayVariable[] saved) = Field(OverlayValueType.Number, "40");
    void Add(OverlayValueId id)
    {
      OverlayValueDefinition picked = OverlayValueCatalog.Get(id);
      Check(
        editing.CanDrop(picked) && editing.Drop(editing.Slot, picked) == FormulaDropResult.Applied,
        "the current input accepts " + id
      );
    }
    Add(OverlayValueId.MakeCondition);
    void At(int slot) => editing.SelectAt(new[] { new FormulaStep(0, slot) }, 0);
    At(OverlayFunctions.Sign);
    editing.Press('<');
    At(OverlayFunctions.Right);
    Add(OverlayValueId.MakeBool);
    At(OverlayFunctions.Sign);
    Check(
      editing.SelectedPiece.Op == '=' && !editing.CanPress('<') && !editing.CanPress('≥'),
      "a Boolean on the right limits comparisons even with the left empty"
    );
    At(OverlayFunctions.Left);
    Add(OverlayValueId.MakeHas);
    editing.Enter(0);
    Add(OverlayValueId.PressedKeys);
    editing.Leave();
    editing.Enter(1);
    Add(OverlayValueId.MakeKey);
    editing.SetKey("K");
    At(OverlayFunctions.Then);
    editing.Press('7');
    At(OverlayFunctions.Otherwise);
    editing.Press('3');
    Check(
      editing.Problem == null && saved[0].Serialize() == "if(all(has({pressed-keys};key(\"K\"))=true);7;3)",
      "a numeric condition compares Includes with true: " + saved[0].Serialize()
    );
  }

  // Inside a function's slot: the line holds the variable that function sits
  // in, laid out; a function further out folds over the input method, and
  // its strip steps back out of it or straight across to another of its slots.
  private static void TheDockStepsOutAndAcross()
  {
    (FormulaEditing editing, _) = Field(OverlayValueType.Number, "if({combo}>=100;60;if({combo}>=50;30;20))");
    OverlayPiece outer = editing.SelectedPiece;
    Check(
      editing.Depth == 0
        && editing.LineStep == 0
        && editing.Around == null
        && editing.AroundSlot == -1
        && !editing.Leave()
        && !editing.LeaveFolded()
        && !editing.Hop(0),
      "at the field there is no function around, nowhere back to and nowhere across"
    );
    editing.Enter(OverlayFunctions.Then);
    Check(
      editing.Depth == 1
        && editing.LineStep == 0
        && editing.Around == null
        && !editing.LeaveFolded()
        && editing.SelectedPiece?.Text == "60",
      "inside a slot of a function in the field, the line holds the field with the function laid out: nothing folds"
    );
    editing.SelectAt(new[] { new FormulaStep(0, OverlayFunctions.Otherwise) }, 0);
    OverlayPiece inner = editing.SelectedPiece;
    Check(
      OverlayFunctions.Is(inner, OverlayFunctions.If) && editing.Depth == 1 && editing.LineStep == 0,
      "another slot of it is a click on the line away; an answer that is a condition is picked there"
    );
    editing.Enter(OverlayFunctions.Left);
    Check(
      editing.Depth == 2
        && editing.LineStep == 1
        && editing.Around == outer
        && editing.AroundSlot == OverlayFunctions.Otherwise
        && editing.AroundGives == OverlayValueType.Number,
      "inside the inner condition, the line holds the outer one's answer and the outer one folds over the input method"
    );
    Check(
      editing.HopInside(OverlayFunctions.Right) && editing.Depth == 2 && editing.SelectedPiece?.Text == "50",
      "the right side is one click from the left, without a nested list"
    );
    Check(
      editing.LeaveFolded() && editing.Depth == 0 && editing.Around == null && editing.SelectedPiece == outer,
      "the strip is now the outer condition: back is out of it, at the field with it picked"
    );
    editing.Enter(OverlayFunctions.Otherwise);
    editing.Enter(OverlayFunctions.Then);
    Check(
      editing.Around == outer && editing.AroundSlot == OverlayFunctions.Otherwise,
      "back inside, the outer one folds again"
    );
    Check(
      editing.Leave() && editing.Depth == 1 && editing.SelectedPiece == editing.Working[0] && editing.LineStep == 0,
      "Esc is one step: out of the inner condition's slot, the inner condition picked in the outer one's answer"
    );
    editing.Enter(OverlayFunctions.Then);
    editing.Hop(OverlayFunctions.Then);
    Check(
      editing.Depth == 1 && editing.Around == null && editing.SelectedPiece?.Text == "60",
      "across on the strip goes straight into another slot of the folded function"
    );

    // What keeps the field from being finished shows on its own function: the dock goes there.
    (FormulaEditing unfinished, _) = Field(OverlayValueType.Number, "if({combo}>=100;60;if(all(cmp(;>=;50));30;20))");
    unfinished.Enter(OverlayFunctions.Then);
    OverlayPiece lacking = unfinished.Problem?.Owner;
    Check(OverlayFunctions.Is(lacking, OverlayFunctions.If), "the empty slot is the inner comparison's");
    unfinished.FaceProblem();
    Check(
      unfinished.SelectedPiece == lacking && unfinished.Depth == 1 && unfinished.LineStep == 0,
      "the dock goes directly to the condition with the missing operand"
    );
  }

  // The keypad's ( ) open and close a group, and ^ comes before × and ÷.
  private static void GroupsAndPowers()
  {
    (FormulaEditing editing, OverlayVariable[] saved) = Field(OverlayValueType.Number, "2");
    editing.Press('*');
    Check(editing.CanPress('('), "a group can open over the number an operator brought");
    editing.Press('(');
    Check(editing.Path.Count == 2 && !editing.CanPress(')'), "inside an empty group it can't close yet");
    foreach (char key in "3+1")
      editing.Press(key);
    Check(editing.Press(')') && editing.Path.Count == 1, "it closes from inside");
    editing.Press('^');
    editing.Press('2');
    Check(saved[0].Serialize() == "2*(3+1)^2", "saved as written: " + saved[0].Serialize());
    Check(
      saved[0].TryNumber(null, out double result, out _) && result == 32,
      "the power first, then the product: " + result
    );
  }

  // Old formulas are still editable, but new expressions cannot create the retired operations.
  private static void FunctionsStartReady()
  {
    foreach (string key in new[] { "map", "steps", "compare", "list", "mod", "time-text", "storage-ref" })
      Check(!OverlayValueCatalog.TryGet("make-" + key, out _), "no standalone dock entry for " + key);
    (FormulaEditing editing, OverlayVariable[] saved) = Field(OverlayValueType.Number, "map({combo};0;100;0;100)");
    Check(
      OverlayFunctions.Is(editing.SelectedPiece, OverlayFunctions.Map) && editing.Problem == null,
      "a saved range still opens"
    );
    editing.Drop(editing.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeRound));
    Check(
      saved[0].Serialize() == "round(map({combo};0;100;0;100);0;0;false)" && editing.SelectedPiece.Slots.Length == 4,
      "digits can wrap a saved expression: " + saved[0].Serialize()
    );
    editing.SetFunction(OverlayFunctions.Floor);
    Check(OverlayFunctions.Is(editing.SelectedPiece, OverlayFunctions.Floor), "and round down instead, in place");
    (FormulaEditing color, OverlayVariable[] colorSaved) = Field(OverlayValueType.Color, "#FFFFFF");
    Check(
      color.CanDrop(OverlayValueCatalog.Get(OverlayValueId.MakeMix))
        && !color.CanDrop(OverlayValueCatalog.Get(OverlayValueId.MakeRound)),
      "a color takes a mix, not digits"
    );
    color.Drop(color.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeCondition));
    OverlayPiece condition = color.Working[0];
    Check(
      OverlayFunctions.Is(condition, OverlayFunctions.If)
        && condition.Slots[OverlayFunctions.Then].IsEmpty
        && condition.Slots[OverlayFunctions.Otherwise].IsEmpty
        && colorSaved[0].Serialize() == "#FFFFFF",
      "a condition in a color comes in with no colors, the color kept meanwhile: " + color.Working.Serialize()
    );
  }

  // A function picked while a value is picked takes the value into its first slot it fits, in the value's place.
  private static void FunctionsWrapThePickedValue()
  {
    (FormulaEditing size, OverlayVariable[] sized) = Field(OverlayValueType.Number, "{accuracy}");
    Check(
      !size.CanDrop(OverlayValueCatalog.Get(OverlayValueId.MakeCut))
        && size.CanDrop(OverlayValueCatalog.Get(OverlayValueId.MakeRound)),
      "with a number picked, a function of words can't be picked; digits can"
    );
    size.Drop(size.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeRound));
    Check(
      sized[0].Serialize() == "floor({accuracy};0;0;false)"
        && OverlayFunctions.Is(size.SelectedPiece, OverlayFunctions.Floor),
      "digits take the picked X-Accuracy as their value, cut as the game cuts it, picked in its place: "
        + sized[0].Serialize()
    );
    (FormulaEditing bpm, OverlayVariable[] beats) = Field(OverlayValueType.Number, "{tile-bpm}");
    bpm.Drop(bpm.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeRound));
    Check(
      beats[0].Serialize() == "round({tile-bpm};0;0;false)",
      "BPM, which the game doesn't cut, rounds: " + beats[0].Serialize()
    );
    (FormulaEditing filled, OverlayVariable[] fills) = Field(OverlayValueType.Number, "1");
    filled.Drop(filled.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeRound));
    filled.Enter(OverlayFunctions.DigitsValue);
    filled.Drop(filled.Slot, OverlayValueCatalog.Get(OverlayValueId.ProgressCurrent));
    Check(
      fills[0].Serialize() == "floor({progress-current};0;0;false)",
      "empty digits filled with progress cut it too: " + fills[0].Serialize()
    );
    filled.Back();
    filled.SetFunction(OverlayFunctions.Round);
    filled.Enter(OverlayFunctions.DigitsValue);
    filled.Drop(filled.Slot, OverlayValueCatalog.Get(OverlayValueId.BestProgress));
    Check(
      fills[0].Serialize() == "round({progress-best};0;0;false)",
      "a way chosen by the player stays when the value is swapped: " + fills[0].Serialize()
    );
    (FormulaEditing color, _) = Field(OverlayValueType.Color, "{highlight-color}");
    color.Drop(color.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeMix));
    Check(
      color.Working.Serialize() == "mix(;{highlight-color};)",
      "a mix takes the picked highlight color into its first color, not its amount; the rest stay empty: "
        + color.Working.Serialize()
    );
    (FormulaEditing own, _) = Field(OverlayValueType.Color, "#FF0000");
    own.Drop(own.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeMix));
    Check(
      OverlayFunctions.Is(own.Working[0], OverlayFunctions.Mix) && own.Working[0].Slots.All(slot => slot.IsEmpty),
      "a color picked by hand is replaced by the empty mix, as a typed number is: " + own.Working.Serialize()
    );
    (FormulaEditing words, _) = Field(OverlayValueType.Any, "\"Acc\"");
    words.Drop(words.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeCut));
    Check(
      words.Working.Serialize() == "cut(\"Acc\";)",
      "picked words go into a shortening, its length to fill: " + words.Working.Serialize()
    );
  }

  // Backspace, the keyboard's or the keypad's, takes back one step wherever the dock is in a calculation.
  private static void BackspaceInCalculations()
  {
    (FormulaEditing size, OverlayVariable[] sized) = Field(OverlayValueType.Number, "{combo}*2+{miss}");
    Check(size.CanErase, "with a value picked, backspace has a step to take back");
    size.Erase();
    Check(sized[0].Serialize() == "{combo}*2", "the picked value goes with its operator: " + sized[0].Serialize());
    size.SelectAt(null, 1);
    Check(size.CanErase && size.SelectedPiece?.Kind == OverlayPieceKind.Operator, "with the operator picked too");
    size.Erase();
    Check(
      sized[0].Serialize() == "combo",
      "the picked operator goes with the number after it: " + sized[0].Serialize()
    );
  }

  // ( opens a group around the picked number, value or function, which stays picked inside it.
  private static void GroupsAroundThePicked()
  {
    (FormulaEditing size, OverlayVariable[] sized) = Field(OverlayValueType.Number, "{accuracy}");
    Check(size.CanPress('('), "a group can open with a value picked");
    size.Press('(');
    Check(
      size.Path.Count == 2 && size.SelectedPiece?.Kind == OverlayPieceKind.Value,
      "inside it, the value stays picked"
    );
    foreach (char key in "+1")
      size.Press(key);
    size.Press(')');
    size.Press('*');
    size.Press('2');
    Check(
      sized[0].Serialize() == "({accuracy}+1)*2",
      "what follows joins it inside, and the group calculates on: " + sized[0].Serialize()
    );
  }

  // Backspace on the keyboard: a digit of a number, a letter of words, a value whole.
  private static void BackspaceTakesBackOneStep()
  {
    (FormulaEditing text, OverlayVariable[] said) = Field(OverlayValueType.Any, "\"Acc \" {combo} 42");
    Check(
      text.SelectedPiece?.Text == "42" && text.Erase() && said[0].Serialize() == "\"Acc \" {combo} 4",
      "a digit of the picked number goes first"
    );
    text.Erase();
    text.Erase();
    Check(
      said[0].Serialize() == "\"Acc \" {combo}",
      "its last digit leaves 0, and 0 goes with the number: " + said[0].Serialize()
    );
    Check(
      text.SelectedPiece?.Kind == OverlayPieceKind.Value && text.Erase() && said[0].Serialize() == "\"Acc \"",
      "a value goes whole: " + said[0].Serialize()
    );
    Check(
      text.SelectedPiece?.Kind == OverlayPieceKind.Text && text.Erase() && text.SelectedPiece?.Text == "Acc",
      "words go a letter at a time, a space counted: " + text.SelectedPiece?.Text
    );
    text.Erase();
    text.Erase();
    text.Erase();
    Check(
      text.SelectedPiece?.Text == "" && text.Working.Count == 1,
      "down to no letters, the words are still there, empty"
    );
    Check(
      text.Erase() && text.Working.Count == 0 && !text.Erase(),
      "then the empty words go, and with nothing left backspace does nothing"
    );

    // With nothing picked, it is the last thing put in.
    (FormulaEditing loose, OverlayVariable[] kept) = Field(OverlayValueType.Any, "{combo} {miss}");
    loose.SelectAt(null, -1);
    Check(
      loose.Selected < 0 && loose.Erase() && kept[0].Serialize() == "combo",
      "with none picked the last value goes: " + kept[0].Serialize()
    );

    // What a comparison's sign holds is swapped, never taken out.
    (FormulaEditing condition, OverlayVariable[] whole) = Field(OverlayValueType.Number, "if({combo};>=;100;60;40)");
    condition.SelectAt(new[] { new FormulaStep(0, OverlayFunctions.Sign) }, 0);
    Check(
      condition.Kind == OverlayValueType.Compare
        && !condition.Erase()
        && whole[0].Serialize() == "if(all({combo}>=100);60;40)",
      "a condition sign cannot be erased: " + whole[0].Serialize()
    );
  }
}
