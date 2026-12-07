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
    (FormulaEditing text, OverlayVariable[] words) = Field(OverlayValueType.Any, "\"Acc \"");
    text.Drop(text.Slot, OverlayValueCatalog.Get(OverlayValueId.Accuracy));
    Check(words[0].Serialize() == "\"Acc \" {accuracy}", "in Any a value goes beside the picked one");
    text.Drop(text.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeText));
    Check(text.SelectedPiece?.Kind == OverlayPieceKind.Text, "made words are picked, for the keyboard");
    text.SetText("%");
    Check(words[0].Serialize() == "\"Acc \" {accuracy} \"%\"", "the keyboard types into them");
  }

  private static void ConditionsOpenSlotByslot()
  {
    (FormulaEditing editing, OverlayVariable[] saved) = Field(OverlayValueType.Number, "40");
    editing.Drop(editing.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeCondition));
    OverlayPiece condition = editing.Root[0];
    OverlayPiece test = condition.Slots[OverlayFunctions.Test].Count == 1 ? condition.Slots[OverlayFunctions.Test][0] : null;
    Check(
      OverlayFunctions.Is(condition, OverlayFunctions.If)
        && OverlayFunctions.IsList(test)
        && test.Slots.Length == 1
        && test.Slots[0][0].Slots.All(slot => slot.IsEmpty)
        && condition.Slots[OverlayFunctions.Then].IsEmpty
        && condition.Slots[OverlayFunctions.Otherwise].IsEmpty,
      "a condition comes in empty: one comparison with nothing in it, no answers: " + editing.Working.Serialize()
    );
    Check(editing.Problem != null && saved[0].Serialize() == "40", "the field keeps what it had until the condition is filled");
    Check(
      editing.Kind == OverlayValueType.Comparable
        && editing.Working.IsEmpty
        && OverlayFunctions.IsList(editing.Around)
        && editing.AroundSlot == 0
        && editing.Path.Count == 4,
      "put in, the dock goes straight to its first slot to fill: what its first comparison compares"
    );
    // Every slot is laid out on the line: a click picks it straight away.
    FormulaStep[] Into(params int[] slots)
    {
      FormulaStep[] route = new FormulaStep[slots.Length];
      for (int i = 0; i < slots.Length; i++)
        route[i] = new FormulaStep(0, slots[i]);
      return route;
    }
    editing.SelectAt(Into(OverlayFunctions.Test), -1);
    Check(editing.Path.Count == 2 && editing.Kind == OverlayValueType.Bool, "its test is a true-or-false variable");
    editing.SelectAt(Into(OverlayFunctions.Test), 0);
    Check(
      OverlayFunctions.IsList(editing.SelectedPiece) && editing.SelectedPiece.Slots.Length == 1,
      "its test is a comparison list of one row"
    );
    editing.Enter(0, OverlayFunctions.Left);
    Check(editing.Kind == OverlayValueType.Comparable, "what a row compares takes anything that can be compared");
    editing.Drop(editing.Slot, OverlayValueCatalog.Get(OverlayValueId.Combo));
    Check(
      editing.Around != null && OverlayFunctions.IsList(editing.Around) && editing.AroundSlot == 0,
      "inside a row's comparison the list folds over it, that row lit"
    );
    editing.SelectAt(Into(OverlayFunctions.Test, 0, OverlayFunctions.Sign), -1);
    Check(
      editing.Kind == OverlayValueType.Compare
        && editing.Working.IsEmpty
        && editing.Press('>')
        && editing.Press('≥')
        && editing.Working.Count == 1
        && editing.Working[0].Op == '≥'
        && !editing.CanRemove,
      "the sign starts empty, takes one, then another in its place, and is chosen rather than removed"
    );
    editing.SelectAt(Into(OverlayFunctions.Test, 0, OverlayFunctions.Right), -1);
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
    editing.SelectAt(Into(OverlayFunctions.Test), 0);
    editing.SetFunction(OverlayFunctions.Any);
    Check(saved[0].Serialize() == "if(any({combo}>=100);60;50)", "a list turns from all to any and keeps its rows");
    editing.Grow();
    Check(
      editing.SelectedPiece.Slots.Length == 2 && editing.Problem != null,
      "a row more is a comparison to fill: the field waits for it"
    );
    editing.Shrink(1);
    Check(saved[0].Serialize() == "if(any({combo}>=100);60;50)" && editing.Problem == null, "and it can go again");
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
    editing.Enter(OverlayFunctions.Test);
    OverlayPiece list = editing.SelectedPiece;
    Check(
      editing.Depth == 2
        && editing.LineStep == 1
        && editing.Around == outer
        && editing.AroundSlot == OverlayFunctions.Otherwise
        && editing.AroundGives == OverlayValueType.Number,
      "inside the inner condition, the line holds the outer one's answer and the outer one folds over the input method"
    );
    editing.Enter(0, OverlayFunctions.Right);
    Check(
      editing.Depth == 3
        && editing.LineStep == 3
        && editing.Around == list
        && editing.AroundSlot == 0
        && editing.SelectedPiece?.Text == "50",
      "a row's comparison is laid out in its row on the line: the list folds, that row lit"
    );
    Check(
      editing.LeaveFolded() && editing.Depth == 2 && editing.SelectedPiece == list,
      "back on the strip is out of the list, the list picked again"
    );
    Check(
      editing.LeaveFolded() && editing.Depth == 0 && editing.Around == null && editing.SelectedPiece == outer,
      "the strip is now the outer condition: back is out of it, at the field with it picked"
    );
    editing.Enter(OverlayFunctions.Otherwise);
    editing.Enter(OverlayFunctions.Then);
    Check(editing.Around == outer && editing.AroundSlot == OverlayFunctions.Otherwise, "back inside, the outer one folds again");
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
    (FormulaEditing unfinished, _) = Field(
      OverlayValueType.Number,
      "if({combo}>=100;60;if(all(cmp(;>=;50));30;20))"
    );
    unfinished.Enter(OverlayFunctions.Then);
    OverlayPiece lacking = unfinished.Problem?.Owner;
    Check(OverlayFunctions.Is(lacking, OverlayFunctions.Comparison), "the empty slot is the inner comparison's");
    unfinished.FaceProblem();
    Check(
      unfinished.SelectedPiece == lacking
        && OverlayFunctions.Is(unfinished.Around, OverlayFunctions.If)
        && unfinished.AroundSlot == OverlayFunctions.Test
        && unfinished.LineStep == 2,
      "from another slot the dock goes to the comparison that lacks something: its list is laid out on the line, the inner condition folded"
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

  // A function made from the dock comes in empty, the dock already in its first slot to fill.
  private static void FunctionsStartReady()
  {
    (FormulaEditing editing, OverlayVariable[] saved) = Field(OverlayValueType.Number, "40");
    editing.Drop(editing.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeMap));
    Check(
      OverlayFunctions.Is(editing.Root[0], OverlayFunctions.Map)
        && editing.Root[0].Slots.All(slot => slot.IsEmpty)
        && editing.Problem != null
        && saved[0].Serialize() == "40",
      "a range comes in empty, and the field keeps what it had until it is filled: " + editing.Root.Serialize()
    );
    Check(
      OverlayFunctions.Is(editing.Inside, OverlayFunctions.Map) && editing.InsideSlot == 0 && editing.Kind == OverlayValueType.Number,
      "the dock is in its value at once"
    );
    editing.Drop(editing.Slot, OverlayValueCatalog.Get(OverlayValueId.Combo));
    foreach ((int slot, string typed) in new[] { (1, "0"), (2, "100"), (3, "0"), (4, "100") })
    {
      editing.Leave();
      editing.Enter(slot);
      foreach (char key in typed)
        editing.Press(key);
    }
    Check(saved[0].Serialize() == "map({combo};0;100;0;100)" && editing.Problem == null, "filled slot by slot, the field takes it: " + saved[0].Serialize());
    editing.Leave();
    editing.Drop(editing.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeRound));
    Check(
      saved[0].Serialize() == "round(map({combo};0;100;0;100);0;0;false)" && editing.SelectedPiece.Slots.Length == 4,
      "digits picked while the range is picked take the range as their value, whole, unpadded, without commas: "
        + saved[0].Serialize()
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
    OverlayPiece condition = color.Root[0];
    Check(
      OverlayFunctions.Is(condition, OverlayFunctions.If)
        && condition.Slots[OverlayFunctions.Then].IsEmpty
        && condition.Slots[OverlayFunctions.Otherwise].IsEmpty
        && colorSaved[0].Serialize() == "#FFFFFF",
      "a condition in a color comes in with no colors, the color kept meanwhile: " + color.Root.Serialize()
    );
  }

  // A function picked while a value is picked takes the value into its first slot it fits, in the value's place.
  private static void FunctionsWrapThePickedValue()
  {
    (FormulaEditing size, OverlayVariable[] sized) = Field(OverlayValueType.Number, "{accuracy}");
    Check(
      !size.CanDrop(OverlayValueCatalog.Get(OverlayValueId.MakeCut)) && size.CanDrop(OverlayValueCatalog.Get(OverlayValueId.MakeRound)),
      "with a number picked, a function of words can't be picked; digits can"
    );
    size.Drop(size.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeRound));
    Check(
      sized[0].Serialize() == "round({accuracy};0;0;false)" && OverlayFunctions.Is(size.SelectedPiece, OverlayFunctions.Round) && size.Depth == 0,
      "digits take the picked X-Accuracy as their value, picked in its place; with nothing left to fill the dock stays on them: "
        + sized[0].Serialize()
    );
    (FormulaEditing color, _) = Field(OverlayValueType.Color, "{highlight-color}");
    color.Drop(color.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeMix));
    Check(
      color.Root.Serialize() == "mix(;{highlight-color};)" && color.InsideSlot == 0 && color.Kind == OverlayValueType.Number,
      "a mix takes the picked highlight color into its first color, not its amount; the rest stay empty, the dock in its amount: "
        + color.Root.Serialize()
    );
    (FormulaEditing own, _) = Field(OverlayValueType.Color, "#FF0000");
    own.Drop(own.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeMix));
    Check(
      OverlayFunctions.Is(own.Root[0], OverlayFunctions.Mix) && own.Root[0].Slots.All(slot => slot.IsEmpty),
      "a color picked by hand is replaced by the empty mix, as a typed number is: " + own.Root.Serialize()
    );
    (FormulaEditing words, _) = Field(OverlayValueType.Any, "\"Acc\"");
    words.Drop(words.Slot, OverlayValueCatalog.Get(OverlayValueId.MakeCut));
    Check(
      words.Root.Serialize() == "cut(\"Acc\";)" && words.InsideSlot == 1 && words.Kind == OverlayValueType.Number,
      "picked words go into a shortening, the dock in its length to fill: " + words.Root.Serialize()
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
    Check(sized[0].Serialize() == "combo", "the picked operator goes with the number after it: " + sized[0].Serialize());
  }

  // ( opens a group around the picked number, value or function, which stays picked inside it.
  private static void GroupsAroundThePicked()
  {
    (FormulaEditing size, OverlayVariable[] sized) = Field(OverlayValueType.Number, "{accuracy}");
    Check(size.CanPress('('), "a group can open with a value picked");
    size.Press('(');
    Check(size.Path.Count == 2 && size.SelectedPiece?.Kind == OverlayPieceKind.Value, "inside it, the value stays picked");
    foreach (char key in "+1")
      size.Press(key);
    size.Press(')');
    size.Press('*');
    size.Press('2');
    Check(sized[0].Serialize() == "({accuracy}+1)*2", "what follows joins it inside, and the group calculates on: " + sized[0].Serialize());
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
    condition.SelectAt(new[] { new FormulaStep(0, 0), new FormulaStep(0, 0), new FormulaStep(0, OverlayFunctions.Sign) }, 0);
    Check(
      condition.Kind == OverlayValueType.Compare
        && !condition.Erase()
        && whole[0].Serialize() == "if(all({combo}>=100);60;40)",
      "a sign stays: it is chosen, not removed; an old condition reads as a list of one: " + whole[0].Serialize()
    );
  }
}
