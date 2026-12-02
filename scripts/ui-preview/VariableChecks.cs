using Element.Presentation.OverlayEditor;
using Element.Presentation.OverlayEditor.Canvas;
using Element.Presentation.OverlayEditor.Kinds;
using Element.Presentation.OverlayEditor.Parts.ColorPicker;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.Dock.Functions;
using Element.Domain.Overlay.Functions;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Dock.Line;
using Element.Presentation.OverlayEditor.Parts.Dock.ValueBrowser;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.OverlayEditor.Parts.Property;
using Element.Presentation.OverlayEditor.TextEditor;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Text;
using Element.Presentation.Ui.ColorPicker;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Widgets;
using ElementUI.Ugui;
using TMPro;
using UnityEngine;

namespace Element.Editor
{
  // Variables as the player builds them: a size made a condition slot by
  // slot, a text color whose condition gives the highlight color or one
  // picked by hand (the picker following the color piece picked), and Done
  // saving what the game then draws.
  public static partial class SettingsPreview
  {
    private static void CheckVariables(OverlayEditorScreen editor, OverlayCanvasHost host, Camera camera, RenderTexture texture,
      Canvas[] canvases, string name)
    {
      TextOverlayElement accuracy = host.LayoutTargets.OfType<TextOverlayElement>().Single(target => target.Id == "accuracy");
      Select(editor, IndexOf(editor, accuracy));
      PressEdit(editor);
      TextEditorScreen text = (TextEditorScreen)Kind<TextKind>(editor).Editor;
      Assert(text.IsOpen, "the X-Accuracy text opens in the editor");
      TextDocumentEditing document = TextDocumentOf(text);
      DockProbe dock = DockOf(text);
      TextColor color = TextColorOf(text);
      TextFormulas formulas = TextFormulasOf(text);
      TextMeshProUGUI previewText = TextPreviewOf(text).Text;

      // A size made a condition: combo 100 or more is 60, otherwise 40.
      PropertyButtonViewModel size = Field<TextSize>(text, "_size").Button;
      PressBar(text, size);
      Settle();
      Assert(dock.Owner == "size", "the size opens in the dock");
      Press(DockChip(dock, "Value make-condition"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Function && dock.Vm.Form.Key.Value == OverlayFunctions.If
        && formulas.Editing.Problem == null && document.Document[0].SizeFormula == "if(all({accuracy}=100);100;50)"
        && dock.Vm.Line.Root.Pieces.Length == 1 && dock.Vm.Line.Root.Pieces[0].Label == L("조건", "Condition")
        && dock.Vm.Line.Root.Pieces[0].IsFunction && dock.Vm.Line.Root.Pieces[0].Kind == LinePieceKind.Function
        && dock.Vm.Line.Root.Pieces[0].Slots.Length == 3 && dock.Vm.Line.Root.Pieces[0].Slots.All(slot => !slot.Empty),
        "a new condition comes filled with an example and the size takes it at once: one function laid out on the line, its mark an f, its three slots after its name: "
          + document.Document[0].SizeFormula + " / " + dock.FormulaText);
      // The fork: what it tests in one bar on top, the two answers side by side under it.
      Rect place = ScreenRectOf(dock.MethodRoot);
      Rect test = SlotRect(dock, OverlayFunctions.Test), yes = SlotRect(dock, OverlayFunctions.Then), no = SlotRect(dock, OverlayFunctions.Otherwise);
      Assert(yes.yMax < test.yMin && no.yMax < test.yMin && yes.xMax < no.xMin && Mathf.Abs(yes.width - no.width) < .5f
        && Mathf.Abs(yes.center.y - no.center.y) < .5f && yes.height > test.height * 2
        && Mathf.Abs(test.center.x - place.center.x) < 1.5f,
        "what it tests stands in one bar, the two answers side by side under it as large tiles: " + test + " / " + yes + " / " + no);
      Assert(new[] { test, yes, no }.All(row => place.Contains(row.center) && row.yMin >= place.yMin - .5f), "all of it in the input method's place");
      Assert(dock.Vm.Form.Slot(OverlayFunctions.Then).Big.Value == "100" && dock.Vm.Form.Slot(OverlayFunctions.Otherwise).Big.Value == "50"
        && dock.Vm.Form.Slots.Value.All(row => row.Look.Value != SlotLook.Empty),
        "a new condition's slots show the example they came with");
      CheckForkMarks(dock, "a new condition");
      SaveFrame(camera, texture, canvases, name + "-variable-condition");
      // The game's tab pressed while the condition is picked: it has numbers for the size.
      Press(ByName<Pressable>(dock.Root, "Values tab Game"));
      Settle();
      Assert(dock.Values.Tab.Value == ValueTab.Game, "a sidebar entry pressed shows its values");
      string fieldName = dock.Vm.Line.Name, fieldWhose = dock.Vm.Line.Whose;
      int glides = dock.Vm.Arrival.Asked, slides = dock.Vm.Line.Slide.Asked;
      Press(DockSlot(dock, OverlayFunctions.Test));
      Settle();
      Assert(formulas.Editing.Path.Count == 2 && formulas.Editing.Kind == OverlayValueType.Bool && formulas.Editing.LineStep == 0
        && dock.Vm.Line.Name == fieldName && dock.Vm.Line.Whose == fieldWhose && dock.Vm.Method.Value == DockMethod.Function
        && dock.Vm.Form.Key.Value == OverlayFunctions.All,
        "its test is gone into: the line still holds the size, and the example's comparison list is picked there: " + dock.Vm.Line.Name + " / " + dock.Vm.Method.Value);
      Assert(dock.Vm.Arrival.Asked == glides + 1 && dock.Vm.Line.Slide.Asked == slides,
        "going in, the input method arrives once; the line stays, as it holds the same field");
      // The list taken out with its ×: an empty true or false has its two keys.
      Press(RemoveKey(dock));
      Settle();
      Assert(formulas.Editing.Working.Count == 0 && dock.Vm.Method.Value == DockMethod.Switch,
        "the list taken out, the empty test has the two keys of true or false: " + dock.Vm.Method.Value);
      CheckLineFunction(dock, OverlayFunctions.Test, L("참·거짓", "True or false"), "the size's condition");
      // The game has no true or false: its entry is dimmed and can't be pressed, so the functions open.
      Pressable gameTab = ByName<Pressable>(dock.Root, "Values tab Game");
      Assert(dock.Values.Tabs[(int)ValueTab.Game].Count.Value == 0 && !gameTab.IsInteractable() && DrawnOpacity(gameTab.transform) < .5f
        && dock.Values.Tab.Value == ValueTab.Functions && dock.Values.Tabs[(int)ValueTab.Functions].Count.Value == 3,
        "the game's entry counts none for a true or false: dimmed, it can't be pressed, and the functions open: "
          + dock.Values.Tab.Value + " " + string.Join(",", dock.Values.Tabs.Select(tab => tab.Count.Value)));
      Assert(DockListed(dock, "Value make-list") && DockListed(dock, "Value make-condition") && !DockListed(dock, "Value combo")
        && !DockListed(dock, "Value make-bool") && !DockListed(dock, "Value make-compare"),
        "true or false lists the functions that give one (a condition, steps, the comparison list); no numbers, and true and false come from their keys");
      SaveFrame(camera, texture, canvases, name + "-variable-strip");
      SaveFrame(camera, texture, canvases, name + "-line-function");
      // Enter while a slot that must hold something is empty: refused with a shake, the slot outlined.
      Press(LineFunctionName(dock));
      Settle();
      int shaken = dock.Vm.Form.Shake.Asked;
      Finish(text);
      Assert(dock.Owner == "size" && dock.Vm.Alarmed.Value && dock.Vm.Form.Shake.Asked == shaken + 1 && dock.Vm.Line.Shake.Asked > 0
        && dock.Vm.Form.Slot(OverlayFunctions.Test).Bad.Value
        && !dock.Root.GetComponentsInChildren<TextMeshProUGUI>(false).Any(label => label.name == "Notice"),
        "Enter on a condition with an empty test is refused without words: the form shakes and the empty slot is outlined");
      SaveFrame(camera, texture, canvases, name + "-variable-refused");
      Press(DockSlot(dock, OverlayFunctions.Test));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Switch, "back into the empty test, its two keys");
      // Its keys put true or false in.
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(key => key.name == "Switch true"));
      Settle();
      Assert(formulas.Editing.Working.Count == 1 && formulas.Editing.Working[0].Kind == OverlayPieceKind.Bool && formulas.Editing.Working[0].Bool
        && dock.Vm.SwitchOn.Value == true && LineFunction(dock).Slots[OverlayFunctions.Test].Pieces.Length == 1,
        "true pressed in the empty test puts true there, lit, and on the line");
      Press(DockChip(dock, "Value make-list"));
      Settle();
      LinePieceViewModel listOnLine = LineFunction(dock).Slots[OverlayFunctions.Test].Pieces.Single();
      Assert(dock.Vm.Method.Value == DockMethod.Function && dock.Vm.Form.Key.Value == OverlayFunctions.All
        && dock.Vm.Form.Slots.Value.Length == 1 && dock.Vm.Form.Slot(0).IsComparison.Value && dock.Values.Tab.Value == ValueTab.Functions
        && listOnLine.Kind == LinePieceKind.Chip && listOnLine.IsFunction && listOnLine.Selected && listOnLine.Label.Length > 0
        && formulas.Editing.Working.Serialize() == "all({miss}=0)",
        "a comparison list from the functions takes true's place, filled with its example: one row; on the line, inside the condition, it is one pill: "
          + listOnLine.Label + " / " + formulas.Editing.Working.Serialize());
      SaveFrame(camera, texture, canvases, name + "-variable-list");
      Press(RowPart(dock, "left", 0));
      Settle();
      Assert(formulas.Editing.Kind == OverlayValueType.Comparable && dock.Vm.Folded.Value && dock.Vm.Fold.Key.Value == OverlayFunctions.All
        && dock.Vm.Fold.In.Value == 0 && dock.Vm.Method.Value != DockMethod.Function
        && formulas.Editing.LineStep == 2 && dock.Vm.Line.Name == L("비교", "Comparison")
        && dock.Vm.Line.Root.Pieces.Length == 1 && dock.Vm.Line.Root.Pieces[0].Kind == LinePieceKind.Function
        && dock.Vm.Line.Root.Pieces[0].Slots[OverlayFunctions.Left].Pieces.Any(piece => piece.Selected),
        "a row's left side is gone into straight away: the line holds the row, its comparison laid out with that side's value picked; the list folds over the input method, that row lit");
      Press(DockChip(dock, "Value combo"));
      Press(StripBack(dock));
      Settle();
      Assert(dock.Vm.Form.Key.Value == OverlayFunctions.All && dock.Vm.Form.Slot(0).LeftBrief.Value == L("콤보", "Combo"),
        "back at the list, the row says what it compares: " + dock.Vm.Form.Slot(0).LeftBrief.Value);
      Press(RowPart(dock, "sign", 0));
      Settle();
      CheckIconsFollowScale(text, dock);
      Assert(dock.Vm.Method.Value == DockMethod.Compare && dock.Vm.Signs.Value == SignSet.Numbers && dock.Vm.CompareOn.Value == '='
        && formulas.Editing.Kind == OverlayValueType.Compare,
        "the sign is chosen among the six for numbers; the example compares by =");
      Press(DockKey(dock, "Key ≥"));
      Settle();
      SaveFrame(camera, texture, canvases, name + "-variable-compare");
      Press(StripBack(dock));
      Press(RowPart(dock, "right", 0));
      Settle();
      Assert(formulas.Editing.Kind == OverlayValueType.Number && formulas.Editing.SelectedPiece?.Text == "0",
        "what it compares with follows what it compares: a number, the example's 0 picked");
      foreach (string key in new[] { "Key 1", "Key 0", "Key 0" })
        Press(DockKey(dock, key));
      Settle();
      SaveFrame(camera, texture, canvases, name + "-variable-strip-number");
      Press(StripBack(dock));
      Settle();
      Assert(formulas.Editing.Path.Count == 2 && !dock.Vm.Folded.Value && dock.Vm.Form.Key.Value == OverlayFunctions.All,
        "back on the strip is out of the list, the list picked again; the condition is on the line, nothing folds");
      Press(LineFunctionName(dock));
      Settle();
      Assert(formulas.Editing.Path.Count == 1 && dock.Vm.Form.Key.Value == OverlayFunctions.If && LineFunction(dock).Selected,
        "the condition's name on the line picks it again");
      // Each answer: its example taken out with its ×, then typed.
      Press(DockSlot(dock, OverlayFunctions.Then));
      Press(RemoveKey(dock));
      foreach (string key in new[] { "Key 6", "Key 0" })
        Press(DockKey(dock, key));
      Press(DockSlot(dock, OverlayFunctions.Otherwise));
      Press(RemoveKey(dock));
      foreach (string key in new[] { "Key 4", "Key 0" })
        Press(DockKey(dock, key));
      Settle();
      Assert(formulas.Editing.Problem == null && document.Document[0].SizeFormula == "if(all({combo}>=100);60;40)",
        "changed slot by slot, the size takes the condition: " + document.Document[0].SizeFormula);
      LinePieceViewModel filled = LineFunction(dock);
      Assert(formulas.Editing.Path.Count == 2 && !dock.Vm.Folded.Value && filled.Slots[OverlayFunctions.Then].Pieces.Single().Label == "60"
        && filled.Slots[OverlayFunctions.Otherwise].Pieces.Single().Label == "40" && filled.Slots[OverlayFunctions.Otherwise].Pieces[0].Selected,
        "each answer was reached on the line, which shows what they hold: " + dock.FormulaText);
      Press(LineFunctionName(dock));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Function && !dock.Vm.Alarmed.Value
        && dock.Vm.Form.Slots.Value.All(row => row.Look.Value != SlotLook.Empty && !row.Bad.Value),
        "back at the condition, all three slots show what they hold and none is outlined");
      FunctionSlotViewModel then = dock.Vm.Form.Slot(OverlayFunctions.Then), otherwise = dock.Vm.Form.Slot(OverlayFunctions.Otherwise);
      Assert(then.Look.Value == SlotLook.Big && then.Big.Value == "60" && otherwise.Big.Value == "40",
        "an answer that is one number shows as that number, large: " + then.Big.Value + " / " + otherwise.Big.Value);
      CheckForkMarks(dock, "a filled condition");
      Assert(dock.ResultText.Contains("60") && size.Result.Value.Contains("60"),
        "the example combo 120 is past 100: the dock and the size row show 60: " + dock.ResultText + " / " + size.Result.Value);
      SaveFrame(camera, texture, canvases, name + "-variable-size");
      SaveFrameLarge(camera, canvases, name + "-variable-size-2x");
      // Enter means the field is done, from however deep: inside a slot it doesn't step back, it finishes.
      Press(DockSlot(dock, OverlayFunctions.Then));
      Settle();
      Finish(text);
      Assert(dock.Owner == null && !dock.Vm.Folded.Value && document.Document[0].SizeFormula == "if(all({combo}>=100);60;40)",
        "Enter inside a slot finishes the field, which keeps the condition: " + document.Document[0].SizeFormula);
      // A condition in an answer: it is one pill in that answer on the line, its fork the whole input method.
      PressBar(text, size);
      Settle();
      Press(DockSlot(dock, OverlayFunctions.Otherwise));
      Press(DockChip(dock, "Value make-condition"));
      Settle();
      LinePieceViewModel nestedPill = LineFunction(dock).Slots[OverlayFunctions.Otherwise].Pieces.Single();
      Assert(!dock.Vm.Folded.Value && dock.Vm.Method.Value == DockMethod.Function && dock.Vm.Form.Key.Value == OverlayFunctions.If
        && formulas.Editing.Depth == 1 && nestedPill.Kind == LinePieceKind.Chip && nestedPill.IsFunction && nestedPill.Selected,
        "a condition put in an answer is picked there, one pill in the outer one laid out on the line; its fork has the input method's place");
      Rect methodPlace = ScreenRectOf(dock.MethodRoot);
      Rect[] inner = Enumerable.Range(0, 3).Select(i => SlotRect(dock, i)).ToArray();
      Assert(inner.All(row => row.yMin >= methodPlace.yMin - .5f && row.yMax <= methodPlace.yMax + .5f && row.xMin >= methodPlace.xMin - .5f && row.xMax <= methodPlace.xMax + .5f)
        && inner[OverlayFunctions.Then].yMax < inner[OverlayFunctions.Test].yMin && inner[OverlayFunctions.Then].xMax < inner[OverlayFunctions.Otherwise].xMin,
        "the inner fork fits the place: " + methodPlace + " / " + inner[0] + " / " + inner[2]);
      SaveFrame(camera, texture, canvases, name + "-variable-nested");
      Press(ForkSlot(dock, OverlayFunctions.Test));
      Settle();
      Assert(formulas.Editing.Depth == 2 && formulas.Editing.LineStep == 1 && dock.Vm.Folded.Value && dock.Vm.Fold.Key.Value == OverlayFunctions.If
        && dock.Vm.Fold.In.Value == OverlayFunctions.Otherwise && dock.Vm.Line.Name == L("아니면", "Otherwise")
        && LineFunction(dock).Slots[OverlayFunctions.Test].Pieces.Any(piece => piece.Selected) && dock.Vm.Method.Value == DockMethod.Function,
        "inside the inner condition the line holds the outer one's answer, the inner one laid out with its test's list picked; the outer one folds over the input method: " + dock.Vm.Line.Name);
      Press(RemoveKey(dock));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Switch && LineFunction(dock).Slots[OverlayFunctions.Test].Targeted,
        "the inner test emptied: its two keys, the empty test ringed on the line");
      CheckStrip(dock, OverlayFunctions.Otherwise, "the inner condition, in the outer one's answer");
      SaveFrame(camera, texture, canvases, name + "-variable-nested-strip");
      Press(StripBack(dock));
      Settle();
      Assert(formulas.Editing.Depth == 0 && !dock.Vm.Folded.Value && dock.Vm.Form.Key.Value == OverlayFunctions.If && LineFunction(dock).Selected,
        "back on the strip leaves the folded outer condition: out at the field, the outer one picked");
      int refusals = dock.Vm.Form.Shake.Asked;
      Finish(text);
      Settle();
      Assert(dock.Owner == "size" && dock.Vm.Alarmed.Value && dock.Vm.Form.Shake.Asked == refusals + 1 && formulas.Editing.Depth == 1
        && dock.Vm.Form.Slot(OverlayFunctions.Test).Bad.Value,
        "Enter is refused while the inner condition is unfinished: the dock goes to it, its empty slot outlined");
      Press(LineFunctionName(dock));
      Settle();
      Assert(formulas.Editing.Depth == 0 && !dock.Vm.Folded.Value, "and the outer one's name on the line is out at the field's own condition");
      Call(text, "CloseOpen");
      document.Undo();
      Call(text, "CloseOpen");
      Settle();

      CheckFunctions(text, dock, camera, texture, canvases, name);

      // The text color: a condition gives the highlight color, or a color picked by hand.
      PressBar(text, color.Button);
      Settle();
      UiColorPicker picker = color.Picker;
      Assert(picker.Visible && dock.Owner == ColorCases.Key && formulas.Editing.Kind == OverlayValueType.Color,
        "opening the color opens it in the dock as a color input space");
      Assert(dock.Vm.Method.Value == DockMethod.Color && dock.FormulaText.Contains("●"), "its one color piece is picked in the picker above: " + dock.FormulaText);
      Press(DockChip(dock, "Value make-condition"));
      Settle();
      Call(text, "Render");
      Assert(color.Cases.OnCase && dock.Vm.Method.Value == DockMethod.Function && picker.Root.GetComponent<CanvasGroup>() is { alpha: 0, blocksRaycasts: false },
        "with a condition picked the picker rests, clear, and the condition's fork has the place");
      Assert(document.Document[0].Color.Formula == "if(all({accuracy}=100);{highlight-color};#FFFFFF)",
        "a condition in a color comes with its example: the highlight color at X-Accuracy 100, white otherwise: " + document.Document[0].Color.Formula);
      Press(DockSlot(dock, OverlayFunctions.Then));
      Settle();
      Assert(formulas.Editing.Kind == OverlayValueType.Color && dock.Vm.Line.Type == OverlayValueType.Color
        && LineFunction(dock).Slots[OverlayFunctions.Then].Pieces.Any(piece => piece.Selected) && !DockListed(dock, "Value combo") && DockListed(dock, "Value make-mix"),
        "the answer's color is picked on the line; it lists colors and the functions that give one, not numbers: " + dock.FormulaText);
      Press(DockChip(dock, "Value highlight-color"));
      Settle();
      Call(text, "Render");
      Settle();
      Assert(color.Cases.OnCase && picker.Model.FollowsHighlight && color.Title == ColorCases.CaseTitle,
        "the picker shows the answer's color, the highlight color: " + color.Title);
      Press(DockSlot(dock, OverlayFunctions.Otherwise));
      Settle();
      Call(text, "Render");
      Settle();
      Assert(color.Cases.OnCase && !picker.Model.FollowsHighlight, "the example's white, picked, opens the picker on it");
      ColorPickerProbe.Hex(picker.Root).text = "#5AC8FA";
      picker.Commit();
      Settle();
      Call(text, "Render");
      Settle();
      const string colors = "if(all({accuracy}=100);{highlight-color};#5AC8FA)";
      Assert(document.Document[0].Color.Formula == colors && document.Document[document.Document.Count - 1].Color.Formula == colors,
        "the whole text's color is the condition: " + document.Document[0].Color.Formula);
      Assert(previewText.text.Contains("<color=#5AC8FA"), "the example 99.5 isn't 100: the preview shows the otherwise, sky blue");
      foreach (TextMeshProUGUI label in picker.Root.GetComponentsInChildren<TextMeshProUGUI>(false))
      {
        label.ForceMeshUpdate();
        Assert(!label.isTextTruncated, "picker label fits: " + label.text);
      }
      SaveFrame(camera, texture, canvases, name + "-variable-color");
      SaveFrameLarge(camera, canvases, name + "-variable-color-2x");
      CheckLineFunction(dock, OverlayFunctions.Otherwise, L("아니면", "Otherwise"), "the color's condition");
      Rect pickerPlace = ScreenRectOf(picker.Root), methodBottom = ScreenRectOf(dock.MethodRoot);
      Assert(picker.InCompactPlace && Mathf.Abs(pickerPlace.yMax - methodBottom.yMax) < 1 && pickerPlace.yMin >= methodBottom.yMin - .5f
        && Mathf.Abs(pickerPlace.height / methodBottom.height - 1) < .05f,
        "with the condition laid out on the line nothing folds: the color picker has the whole place: " + pickerPlace + " / " + methodBottom);
      Press(LineFunctionName(dock));
      Settle();
      Call(text, "Render");
      Assert(document.Document[0].Color.Formula == colors && !dock.Vm.Folded.Value, "the condition's name picks it again, and keeps it");
      Settle();
      FunctionSlotViewModel colorThen = dock.Vm.Form.Slot(OverlayFunctions.Then), colorElse = dock.Vm.Form.Slot(OverlayFunctions.Otherwise);
      Assert(dock.Vm.Method.Value == DockMethod.Function && colorThen.Look.Value == SlotLook.Color
        && colorElse.Look.Value == SlotLook.Color && colorElse.Caption.Value == "#5AC8FA",
        "an answer that is one color shows as that color over its name: " + colorThen.Caption.Value + " / " + colorElse.Caption.Value);
      CheckForkMarks(dock, "the color's condition");
      foreach (TextMeshProUGUI label in dock.MethodRoot.GetComponentsInChildren<TextMeshProUGUI>(false))
      {
        label.ForceMeshUpdate();
        Assert(!label.isTextTruncated, "the fork's words fit: " + label.text);
      }
      foreach (int slot in new[] { OverlayFunctions.Then, OverlayFunctions.Otherwise })
      {
        Transform tile = DockSlot(dock, slot).transform;
        Rect tileRect = ScreenRectOf((RectTransform)tile),
          swatch = ScreenRectOf(tile.GetComponentsInChildren<RectTransform>(false).Single(part => part.name == "Function swatch")),
          caption = ScreenRectOf(tile.GetComponentsInChildren<RectTransform>(false).Single(part => part.name == "Function caption"));
        Assert(Mathf.Abs(swatch.center.x - tileRect.center.x) < 1 && Mathf.Abs(caption.center.x - tileRect.center.x) < 1
          && Mathf.Abs(swatch.width - swatch.height) < .5f && caption.yMax <= swatch.yMin + .5f,
          "an answer's color and its name are centered on the tile: " + tileRect + " / " + swatch + " / " + caption);
      }
      SaveFrame(camera, texture, canvases, name + "-variable-fork");

      // A condition in the color's answer: inside its answer, the outer one folds over the input method and the picker stands under the strip.
      Press(ForkSlot(dock, OverlayFunctions.Otherwise));
      Settle();
      Assert(formulas.Editing.Depth == 1 && formulas.Editing.SelectedPiece?.Kind == OverlayPieceKind.Color,
        "into the otherwise, its sky blue picked: " + formulas.Editing.Depth + " " + formulas.Editing.SelectedPiece?.Kind + " " + dock.Vm.Method.Value);
      Press(DockChip(dock, "Value make-condition"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Function && formulas.Editing.SelectedPiece?.Kind == OverlayPieceKind.Function,
        "a condition takes the sky blue's place: " + dock.Vm.Method.Value + " " + formulas.Editing.SelectedPiece?.Kind + " " + formulas.Editing.Depth
          + " " + document.Document[0].Color.Formula + " owner=" + dock.Owner);
      Press(ForkSlot(dock, OverlayFunctions.Then));
      Settle();
      Call(text, "Render");
      Settle();
      Assert(formulas.Editing.Depth == 2 && dock.Vm.Folded.Value && dock.Vm.Fold.In.Value == OverlayFunctions.Otherwise && picker.Visible
        && formulas.Editing.Kind == OverlayValueType.Color,
        "inside the inner condition's answer the outer condition folds, and the color is picked under it");
      Rect colorStrip = ScreenRectOf(StripOf(dock));
      pickerPlace = ScreenRectOf(picker.Root);
      methodBottom = ScreenRectOf(dock.MethodRoot);
      Assert(picker.InCompactPlace && pickerPlace.yMax <= colorStrip.yMin - 1 && pickerPlace.yMin >= methodBottom.yMin - .5f
        && Mathf.Abs(pickerPlace.height / colorStrip.height - InputMethodView.FoldedHeight / FunctionStripView.Height) < .05f,
        "the color picker stands under the strip, in the rest of the place: " + colorStrip + " / " + pickerPlace + " / " + methodBottom);
      CheckStrip(dock, OverlayFunctions.Otherwise, "a condition in the color's answer");
      SaveFrame(camera, texture, canvases, name + "-variable-strip-color");
      // The sky blue goes back in its place: the inner condition taken out with its ×, the picker writes into the empty answer.
      Press(StripBack(dock));
      Press(ForkSlot(dock, OverlayFunctions.Otherwise));
      Press(RemoveKey(dock));
      Settle();
      Call(text, "Render");
      Settle();
      Assert(formulas.Editing.Working.Count == 0 && color.Cases.OnCase && picker.Visible && dock.Vm.Method.Value == DockMethod.Color,
        "an empty color answer has the picker as its input method, waiting on white");
      ColorPickerProbe.Hex(picker.Root).text = "#5AC8FA";
      picker.Commit();
      Settle();
      Call(text, "Render");
      Settle();
      Rect wholePlace = ScreenRectOf(picker.Root);
      Assert(document.Document[0].Color.Formula == colors && !dock.Vm.Folded.Value
        && Mathf.Abs(wholePlace.height / pickerPlace.height - KeypadView.MethodHeight / InputMethodView.FoldedHeight) < .05f,
        "back with sky blue in the answer, the condition is as it was and the picker has the whole place again: " + document.Document[0].Color.Formula);

      CheckDockKeyboard(text, dock, picker);
      CheckWordsAndEmptyValue(text, dock, camera, texture, canvases, name);
      CheckValueDigits(text, dock, camera, texture, canvases, name);

      // A color doesn't go in the text: at the caret none is listed.
      Call(text, "CloseOpen");
      if (picker.Visible)
        picker.Hide();
      Settle();
      Assert(!DockListed(dock, "Value highlight-color") && !DockListed(dock, "Value custom-color") && DockListed(dock, "Value combo")
        && !DockListed(dock, "Value make-mix") && DockListed(dock, "Value make-cut"),
        "at the caret the list holds no colors and no color functions; functions that write words are there");

      // Done saves it; the overlay draws the color.
      PressEditorButton(text, "Text editor done");
      Assert(!text.IsOpen && accuracy.Settings.Text.Runs.All(run => run.Color.Formula == colors), "Done saves the color's condition: " + string.Join(" | ", accuracy.Settings.Text.Runs.Select(run => run.Color.Formula)));
      TextMeshProUGUI game = Field<TextMeshProUGUI>(accuracy, "_text");
      Assert(game.text.Contains("<color=#5AC8FA"), "the overlay draws it: " + game.text);
      Call(editor, "Undo");
      Assert(accuracy.Settings.Text.Runs.All(run => string.IsNullOrEmpty(run.Color.Formula)), "it is one layout undo step");
    }

    /// <summary>
    /// Each function as the player makes it from the list: its own input
    /// method in the keypad's place, every part inside that place, its words
    /// whole, and a frame of it to look at beside the mock.
    /// </summary>
    private static void CheckFunctions(TextEditorScreen text, DockProbe dock, Camera camera, RenderTexture texture, Canvas[] canvases, string name)
    {
      TextDocumentEditing document = TextDocumentOf(text);
      TextFormulas formulas = TextFormulasOf(text);
      PropertyButtonViewModel size = Field<TextSize>(text, "_size").Button;
      foreach ((string maker, string key) in new[]
      {
        ("make-map", OverlayFunctions.Map),
        ("make-round", OverlayFunctions.Round),
        ("make-mod", OverlayFunctions.Mod),
        ("make-steps", OverlayFunctions.Steps),
      })
      {
        PressBar(text, size);
        Settle();
        Press(DockChip(dock, "Value " + maker));
        Settle();
        Assert(formulas.Editing.Problem == null, key + ": it comes filled with an example the size takes at once: " + document.Document[0].SizeFormula);
        CheckFunctionPlace(dock, key, name + "-fn-" + key, camera, texture, canvases);
        if (key == OverlayFunctions.Round)
        {
          // Four slots laid out: the line starts at the function, so its name stays in view.
          Rect line = ScreenRectOf(FormulaLine(dock));
          Rect title = ScreenRectOf((RectTransform)ByName<Pressable>(dock.Root, "Function name").transform);
          Assert(title.xMin >= line.xMin - .5f && title.xMax <= line.xMax + .5f,
            "a long function on the line keeps its name in view: " + title + " in " + line);
          SaveFrame(camera, texture, canvases, name + "-line-long-function");
        }
        Call(text, "CloseOpen");
        for (int step = 0; step < 4 && !string.IsNullOrEmpty(document.Document[0].SizeFormula); step++)
          document.Undo();
        Call(text, "CloseOpen");
        Settle();
        Assert(string.IsNullOrEmpty(document.Document[0].SizeFormula), key + ": undone, the size is a plain number again: " + document.Document[0].SizeFormula);
      }
      // The functions of colors, in the text's color.
      TextColor color = TextColorOf(text);
      Element.Configuration.Overlay.OverlayColorSettings own = document.Document[0].Color.Clone();
      foreach ((string maker, string key) in new[] { ("make-mix", OverlayFunctions.Mix), ("make-tone", OverlayFunctions.Tone) })
      {
        PressBar(text, color.Button);
        Settle();
        Press(DockChip(dock, "Value " + maker));
        Settle();
        Call(text, "Render");
        Settle();
        CheckFunctionPlace(dock, key, name + "-fn-" + key, camera, texture, canvases);
        Call(text, "CloseOpen");
        if (color.Picker.Visible)
          color.Picker.Hide();
        // The function came in filled, so the color took it; one undo takes it back, as the player's Cmd/Ctrl+Z does.
        Assert(!string.IsNullOrEmpty(document.Document[0].Color.Formula), key + ": the color took the function: " + document.Document[0].Color.Formula);
        document.Undo();
        Call(text, "CloseOpen");
        Settle();
        Assert(string.IsNullOrEmpty(document.Document[0].Color.Formula) && document.Document[0].Color.SameAs(own),
          key + ": one undo puts the color back as it was: " + document.Document[0].Color.Formula);
      }
      // A color picked by hand in a picker opened again: one undo takes it back too.
      {
        PressBar(text, color.Button);
        Settle();
        PickOwnColor(color.Picker);
        color.Picker.Model.PickSaturationValue(.6f, .7f);
        Settle();
        Call(text, "CloseOpen");
        if (color.Picker.Visible)
          color.Picker.Hide();
        Assert(!document.Document[0].Color.SameAs(own), "a color picked by hand changes the text's color");
        document.Undo();
        Call(text, "CloseOpen");
        Settle();
        Assert(document.Document[0].Color.SameAs(own), "one undo puts the color picked by hand back as it was: " + document.Document[0].Color.Hex);
      }
      // The functions of words, at the text's caret.
      foreach ((string maker, string key) in new[] { ("make-cut", OverlayFunctions.Cut) })
      {
        Call(text, "CloseOpen");
        document.Anchor = document.Caret = 0;
        Call(text, "Render");
        Settle();
        Press(DockChip(dock, "Value " + maker));
        Settle();
        Call(text, "Render");
        Settle();
        CheckFunctionPlace(dock, key, name + "-fn-" + key, camera, texture, canvases);
        // Its words taken out: an empty place for words has the keyboard's field at once, and what is typed goes in.
        Press(ForkSlot(dock, 0));
        Press(RemoveKey(dock));
        Settle();
        Call(text, "Render");
        Settle();
        Assert(dock.Vm.Method.Value == DockMethod.Words && formulas.Editing.Working.Count == 0 && formulas.Editing.Kind == OverlayValueType.Text,
          key + ": its words emptied, the words' field is its input method at once: " + dock.Vm.Method.Value);
        SaveFrame(camera, texture, canvases, name + "-empty-words");
        dock.Vm.Words = "Hello";
        Settle();
        Assert(formulas.Editing.Working.Count == 1 && formulas.Editing.Working[0].Kind == OverlayPieceKind.Text && formulas.Editing.Working[0].Text == "Hello",
          key + ": typing in the empty place puts the words in: " + formulas.Editing.Working.Serialize());
        Call(text, "CloseOpen");
        for (int step = 0; step < 4 && document.Document.Count > 0 && document.Document[0].IsValue; step++)
          document.Undo();
        Call(text, "CloseOpen");
        Settle();
      }
    }

    private static void CheckFunctionPlace(DockProbe dock, string key, string frame, Camera camera, RenderTexture texture, Canvas[] canvases)
    {
      Assert(dock.Vm.Method.Value == DockMethod.Function && dock.Vm.Form.Key.Value == key,
        key + ": made from the list, the function is picked with its own input method: " + dock.Vm.Form.Key.Value);
      Rect place = ScreenRectOf(dock.MethodRoot);
      foreach (Pressable part in dock.MethodRoot.GetComponentsInChildren<Pressable>(false))
      {
        Rect rect = ScreenRectOf((RectTransform)part.transform);
        Assert(rect.xMin >= place.xMin - 1 && rect.xMax <= place.xMax + 1 && rect.yMin >= place.yMin - 1 && rect.yMax <= place.yMax + 1,
          key + ": " + part.name + " is inside the input method's place: " + rect + " / " + place);
      }
      foreach (TextMeshProUGUI label in dock.MethodRoot.GetComponentsInChildren<TextMeshProUGUI>(false))
      {
        label.ForceMeshUpdate();
        Assert(!label.isTextTruncated, key + ": its words fit: " + label.text);
      }
      Assert(dock.Vm.Line.Root.Pieces.Length == 1 && dock.Vm.Line.Root.Pieces[0].IsFunction,
        key + ": on the line it is one pill with an f");
      SaveFrame(camera, texture, canvases, frame);
    }

    // The place of slot <paramref name="slot"/> on the function the dock shows unfolded.
    private static Rect SlotRect(DockProbe dock, int slot) => ScreenRectOf((RectTransform)ForkSlot(dock, slot).transform);

    /// <summary>
    /// Slot <paramref name="slot"/> of a function, as the player reaches it:
    /// on the picked function's input method, else on the function laid out
    /// on the line, whose slot the dock is in.
    /// </summary>
    private static Pressable DockSlot(DockProbe dock, int slot)
    {
      Settle();
      return dock.Vm.Method.Value == DockMethod.Function ? ForkSlot(dock, slot) : LineSlot(dock, slot);
    }

    /// <summary>
    /// The line's pieces as drawn now: the shown one of its two scrollers (from
    /// its start while a function leads it, else from its end).
    /// </summary>
    private static RectTransform FormulaLine(DockProbe dock)
    {
      Settle();
      return dock.Root.GetComponentsInChildren<RectTransform>(false).FirstOrDefault(rect => rect.name == "Formula line");
    }

    /// <summary>The function laid out on the line (the first, at its own level); null while none is.</summary>
    private static LinePieceViewModel LineFunction(DockProbe dock)
    {
      Settle();
      return dock.Vm.Line.Root.Pieces.FirstOrDefault(piece => piece.Kind == LinePieceKind.Function);
    }

    /// <summary>The name of the function laid out on the line: pressed, the function is picked, out of any slot of it.</summary>
    private static Pressable LineFunctionName(DockProbe dock)
    {
      Assert(LineFunction(dock) != null, "a function is laid out on the line: " + dock.FormulaText);
      return FormulaLine(dock).GetComponentsInChildren<Pressable>(false).First(button => button.name == "Function name");
    }

    /// <summary>Slot <paramref name="slot"/> of the function laid out on the line: an empty one itself, else its first piece.</summary>
    private static Pressable LineSlot(DockProbe dock, int slot)
    {
      LinePieceViewModel function = LineFunction(dock);
      Assert(function != null && slot < function.Slots.Length, "a function with slot " + slot + " is laid out on the line: " + dock.FormulaText);
      LineSlotViewModel place = function.Slots[slot];
      string name = place.Empty ? "Empty slot " + place.Key : "Piece " + place.Pieces[0].Key;
      Pressable found = FormulaLine(dock).GetComponentsInChildren<Pressable>(false).FirstOrDefault(button => button.name == name);
      Assert(found != null, "the line draws slot " + slot + " of its function as " + name);
      return found;
    }

    /// <summary>
    /// Inside slot <paramref name="slot"/> of the function in the field: the
    /// line still holds the field, that function laid out with its name and
    /// then its slots in a row, the slot the dock is in ringed (or the piece
    /// picked in it), an empty one saying its own name. Nothing folds over
    /// the input method.
    /// </summary>
    private static void CheckLineFunction(DockProbe dock, int slot, string slotName, string what)
    {
      LinePieceViewModel function = LineFunction(dock);
      Assert(function != null && function.IsFunction && slot < function.Slots.Length, what + ": the function is laid out on the line: " + dock.FormulaText);
      LineSlotViewModel place = function.Slots[slot];
      Assert(place.Targeted || place.Pieces.Any(piece => piece.Selected), what + ": the slot the dock is in is the one picked on the line");
      Assert(!place.Empty || place.Placeholder == slotName, what + ": an empty slot says its own name: " + place.Placeholder);
      Assert(!dock.Vm.Folded.Value && StripOf(dock) == null, what + ": nothing folds over the input method");
      RectTransform line = FormulaLine(dock);
      Rect name = ScreenRectOf((RectTransform)LineFunctionName(dock).transform);
      Rect[] slots = Enumerable.Range(0, function.Slots.Length).Select(i => ScreenRectOf((RectTransform)LineSlot(dock, i).transform)).ToArray();
      Assert(slots.All(box => box.xMin >= name.xMax - .5f && Mathf.Abs(box.center.y - name.center.y) < 2)
        && Enumerable.Range(0, slots.Length - 1).All(i => slots[i].xMax <= slots[i + 1].xMin + .5f),
        what + ": the function's name, then its slots in a row: " + name + " / " + string.Join(" ", slots.Select(box => box.ToString())));
      if (place.Empty)
        Assert(line.GetComponentsInChildren<TextMeshProUGUI>(false).Any(label => label.text == slotName), what + ": the empty slot's name is drawn on the line");
    }

    // How opaque a part is drawn: its groups' alphas multiplied.
    private static float DrawnOpacity(Transform part)
    {
      float alpha = 1;
      foreach (CanvasGroup group in part.GetComponentsInParent<CanvasGroup>(true))
      {
        alpha *= group.alpha;
        if (group.ignoreParentGroups)
          break;
      }
      return alpha;
    }

    private static Pressable ForkSlot(DockProbe dock, int slot)
    {
      Settle();
      return dock.MethodRoot.GetComponentsInChildren<Pressable>(false)
        .Single(row => row.name == "Condition slot " + slot || row.name == "Function slot " + slot);
    }

    private static Pressable StripSlot(DockProbe dock, int slot) =>
      dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(row => row.name == "Function strip slot " + slot);

    // A part of a comparison list's row: its left side, its sign or its right side.
    private static Pressable RowPart(DockProbe dock, string part, int row)
    {
      Settle();
      return dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(key => key.name == "Function row " + part + " " + row);
    }

    private static Pressable StripBack(DockProbe dock)
    {
      Settle();
      return dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(row => row.name == "Function back");
    }

    // The folded function's strip; null while none is folded.
    private static RectTransform StripOf(DockProbe dock) =>
      dock.MethodRoot.GetComponentsInChildren<RectTransform>(false).FirstOrDefault(part => part.name == "Function strip");

    /// <summary>
    /// Inside slot <paramref name="slot"/> of a function: that function is
    /// folded into a strip at the top of the input method's place, the back
    /// key first, then its slots in a row with only this one lit, and the
    /// slot's input method under it, none over another. A condition's
    /// answers carry ✓ and ✕.
    /// </summary>
    private static void CheckStrip(DockProbe dock, int slot, string what)
    {
      Settle();
      RectTransform strip = StripOf(dock);
      Assert(dock.Vm.Folded.Value && dock.Vm.Fold.In.Value == slot && strip != null, what + ": inside a slot the function is folded over the input method");
      int count = dock.Vm.Fold.Slots.Value.Length;
      Rect place = ScreenRectOf(dock.MethodRoot), bar = ScreenRectOf(strip), back = ScreenRectOf((RectTransform)StripBack(dock).transform);
      Rect[] slots = Enumerable.Range(0, count).Select(i => ScreenRectOf((RectTransform)StripSlot(dock, i).transform)).ToArray();
      float unit = bar.height / FunctionStripView.Height;
      Assert(Mathf.Abs(bar.yMax - place.yMax) < 1 && Mathf.Abs(bar.xMin - place.xMin) < 1 && Mathf.Abs(bar.xMax - place.xMax) < 1,
        what + ": the strip spans the top of the input method's place: " + bar + " / " + place);
      Assert(back.xMin >= bar.xMin && back.xMax <= slots[0].xMin + .5f && Mathf.Abs(back.width - back.height) < .5f
        && Enumerable.Range(0, count - 1).All(i => slots[i].xMax <= slots[i + 1].xMin + .5f) && slots[count - 1].xMax <= bar.xMax
        && slots.All(row => Mathf.Abs(row.center.y - bar.center.y) < 1 && row.yMin >= bar.yMin && row.yMax <= bar.yMax),
        what + ": on the strip, the back key and then the slots in a row: " + back + " / " + string.Join(" ", slots.Select(row => row.ToString())));
      if (dock.Vm.Fold.Key.Value == OverlayFunctions.If)
      {
        RectTransform stripYes = ByName<RectTransform>(strip, "Condition strip mark true"), stripNo = ByName<RectTransform>(strip, "Condition strip mark false");
        Rect yesMark = ScreenRectOf(stripYes), noMark = ScreenRectOf(stripNo);
        Assert(yesMark.xMax <= slots[OverlayFunctions.Then].xMin + .5f && yesMark.xMin >= slots[OverlayFunctions.Test].xMax
          && noMark.xMax <= slots[OverlayFunctions.Otherwise].xMin + .5f && noMark.xMin >= slots[OverlayFunctions.Then].xMax
          && Mathf.Abs(yesMark.center.y - slots[OverlayFunctions.Then].center.y) < 1,
          what + ": the strip's answers carry ✓ and ✕ just before them, as on the fork: " + yesMark + " / " + slots[OverlayFunctions.Then]);
      }
      bool marked = dock.Vm.Fold.Key.Value == OverlayFunctions.If && slot != OverlayFunctions.Test;
      Assert(Mathf.Abs(bar.xMin + FunctionStripView.CenterOf(slot, count, marked) * unit - slots[slot].center.x) < 1.5f,
        what + ": the slot's input method comes from where the slot stands: " + slots[slot] + " / " + (bar.xMin + FunctionStripView.CenterOf(slot, count, marked) * unit));
      foreach (Pressable key in dock.MethodRoot.GetComponentsInChildren<Pressable>(false))
      {
        if (key.name.StartsWith("Function strip") || key.name == "Function back")
          continue;
        Rect rect = ScreenRectOf((RectTransform)key.transform);
        Assert(rect.yMax <= bar.yMin - 1 && rect.yMin >= place.yMin - .5f, what + ": " + key.name + " is under the strip, inside the place: " + rect + " / " + bar);
      }
      foreach (TextMeshProUGUI label in strip.GetComponentsInChildren<TextMeshProUGUI>(false))
      {
        label.ForceMeshUpdate();
        Rect words = ScreenRectOf(label.rectTransform);
        Assert(words.xMin >= bar.xMin - .5f && words.xMax <= bar.xMax + .5f, what + ": the strip's words stay on it: " + label.text + " " + words);
      }
    }

    /// <summary>
    /// A hand-drawn icon's edge is a screen pixel at the scale it is drawn
    /// at. The input method grows into place from small: its icons are drawn
    /// again as it grows and once it is there, not left with the wide edge of
    /// the small one. (In this run the clock stands still, so an arrival
    /// stays at its start until it is told to rest.)
    /// </summary>
    private static void CheckIconsFollowScale(TextEditorScreen text, DockProbe dock)
    {
      InputDockPanel panel = Field<InputDockPanel>(text, "_dockPanel");
      // Out to the list and into the row's sign again, with motion on this once: the six keys are made while their place is small.
      SetField(dock.Vm, "_reduceMotion", false);
      Press(StripBack(dock));
      Settle();
      dock.Vm.Arrival.Play(0);
      Settle();
      Press(RowPart(dock, "sign", 0));
      Settle();
      UiIcon icon = dock.MethodRoot.GetComponentsInChildren<UiIcon>(false).First(part => part.Kind == UiIconKind.MoreOrSame && part.GetComponentInParent<Pressable>().name == "Key ≥");
      panel.Tick();
      Canvas.ForceUpdateCanvases();
      float small = icon.DrawnScale;
      Assert(dock.Vm.Arrival.Running && dock.Vm.Folded.Value && Mathf.Abs(small / Mathf.Abs(icon.transform.lossyScale.x) - 1) < .001f,
        "as its place starts to grow, an icon is drawn for the small scale it has: " + small + " / " + icon.transform.lossyScale.x);
      dock.Vm.Arrival.Play(0);
      Settle();
      float whole = Mathf.Abs(icon.transform.lossyScale.x);
      Assert(!dock.Vm.Arrival.Running && whole > small * 3, "then its place is as large as it stays: " + small + " / " + whole);
      panel.Tick();
      Canvas.ForceUpdateCanvases();
      Assert(Mathf.Abs(icon.DrawnScale / whole - 1) < .001f,
        "in place, the icon is drawn again for its full scale, its edge one pixel and not the small one's: " + icon.DrawnScale + " / " + whole);
      SetField(dock.Vm, "_reduceMotion", true);
    }

    /// <summary>
    /// The keyboard while the dock has a color open on a value picked in the
    /// text: its keys are the dock's. Digits and backspace type into the
    /// condition's slot, nothing types over or deletes the picked value, and
    /// Esc steps back out one level at a time.
    /// </summary>
    private static void CheckDockKeyboard(TextEditorScreen text, DockProbe dock, UiColorPicker picker)
    {
      TextDocumentEditing document = TextDocumentOf(text);
      TextFormulas formulas = TextFormulasOf(text);
      TextKeyboardInput keyboard = Field<TextKeyboardInput>(text, "_keyboard");
      int anchor = document.Anchor, caret = document.Caret;
      Call(text, "CloseOpen");
      if (picker.Visible)
        picker.Hide();
      Settle();
      int value = Enumerable.Range(0, document.Document.Count).First(i => document.Document[i].IsValue);
      string before = document.Document.PlainText(0, document.Document.Count, _ => "<v>");
      formulas.OpenChip(value);
      Settle();
      PressBar(text, TextColorOf(text).Button);
      Settle();
      Press(DockSlot(dock, OverlayFunctions.Test));
      Press(RowPart(dock, "right", 0));
      Settle();
      Assert(picker.Visible && dock.Owner == ColorCases.Key && dock.Vm.Method.Value == DockMethod.Keypad && document.SelectedValue(out int picked) && picked == value
        && formulas.Editing.Working.Count == 1 && formulas.Editing.Working[0].Text == "100",
        "the picked value's color is open on its condition's comparison, which compares with 100");
      Assert(keyboard.Key(KeyDown(KeyCode.Alpha5, '5')) && formulas.Editing.Working[0].Text == "1005"
        && document.Document.PlainText(0, document.Document.Count, _ => "<v>") == before && document.Document[value].IsValue,
        "a digit typed on the keyboard goes into the slot, not over the value picked in the text: " + formulas.Editing.Working[0].Text
          + " / " + document.Document.PlainText(0, document.Document.Count, _ => "<v>"));
      Assert(keyboard.Key(KeyDown(KeyCode.Backspace, '\0')) && formulas.Editing.Working[0].Text == "100"
        && document.Document.PlainText(0, document.Document.Count, _ => "<v>") == before && document.SelectedValue(out _),
        "backspace takes the digit back, and deletes nothing in the text");
      // Delete takes a digit back like backspace does, in the dock: never the value picked in the text.
      Assert(keyboard.Key(KeyDown(KeyCode.Delete, '\0')) && formulas.Editing.Working[0].Text == "10" && keyboard.Key(KeyDown(KeyCode.Alpha0, '0'))
        && formulas.Editing.Working[0].Text == "100" && document.Document.PlainText(0, document.Document.Count, _ => "<v>") == before,
        "Delete takes a digit of the slot's number too: " + formulas.Editing.Working[0].Text);
      foreach (Event key in new[] { KeyDown(KeyCode.A, 'a'), KeyDown(KeyCode.LeftArrow, '\0'), KeyDown(KeyCode.Space, ' ') })
        Assert(keyboard.Key(key), "the editor stays open");
      Assert(document.Document.PlainText(0, document.Document.Count, _ => "<v>") == before && document.SelectedValue(out picked) && picked == value
        && dock.Owner == ColorCases.Key && picker.Visible && formulas.Editing.Depth == 2,
        "a letter, an arrow or a space does nothing to the text while the color is open: "
          + document.Document.PlainText(0, document.Document.Count, _ => "<v>"));
      // Esc: one step back out at a time, then the color closes; the value stays picked.
      Assert(keyboard.Key(KeyDown(KeyCode.Escape, '\0')) && formulas.Editing.Depth == 1 && dock.Vm.Form.Key.Value == OverlayFunctions.All && picker.Visible && text.IsOpen,
        "Esc steps out of the row, back to the list");
      Assert(keyboard.Key(KeyDown(KeyCode.Escape, '\0')) && formulas.Editing.Depth == 0 && dock.Vm.Form.Key.Value == OverlayFunctions.If && picker.Visible && text.IsOpen,
        "Esc again steps out of the test, back to the condition");
      Assert(keyboard.Key(KeyDown(KeyCode.Escape, '\0')) && !picker.Visible && text.IsOpen && document.SelectedValue(out picked) && picked == value
        && document.Document.PlainText(0, document.Document.Count, _ => "<v>") == before,
        "Esc again closes the color; the text and what is picked in it are as they were");
      // With only the value picked and nothing open, typing is the text's again: it goes on behind an open value.
      formulas.OpenChip(value);
      Settle();
      int items = document.Document.Count;
      Assert(keyboard.Key(KeyDown(KeyCode.Z, 'z')) && document.Document.Count == items + 1 && document.Document[value].IsValue
        && !document.Document[value + 1].IsValue && dock.Owner == null,
        "with only a value of the text open, typing goes on behind it: " + document.Document.PlainText(0, document.Document.Count, _ => "<v>"));
      // Taken out again by hand: an undo here could take an earlier step with it.
      document.DeleteRange(value + 1, value + 2);
      Call(text, "CloseOpen");
      document.Anchor = anchor;
      document.Caret = caret;
      Call(text, "Render");
      Settle();
      Assert(document.Document.PlainText(0, document.Document.Count, _ => "<v>") == before, "the text is as it was: " + document.Document.PlainText(0, document.Document.Count, _ => "<v>"));
    }

    /// <summary>
    /// A condition made in the text, its answer some words. While it gives
    /// nothing the value shows nothing, and an empty slot stands in its place
    /// in the preview. The words' field reads as one (its mark, a ring, a
    /// caret asked for at once), words show on the line without quotes, and
    /// backspace on the keyboard takes them back a letter at a time, then the
    /// value itself.
    /// </summary>
    private static void CheckWordsAndEmptyValue(TextEditorScreen text, DockProbe dock, Camera camera, RenderTexture texture, Canvas[] canvases, string name)
    {
      TextDocumentEditing document = TextDocumentOf(text);
      TextFormulas formulas = TextFormulasOf(text);
      TextKeyboardInput keyboard = Field<TextKeyboardInput>(text, "_keyboard");
      TextPreview preview = TextPreviewOf(text);
      TextLayoutMap map = Field<TextLayoutMap>(text, "_map");
      List<RoundedRect> blanks = Field<List<RoundedRect>>(Field<TextUnderlines>(text, "_underlines"), "_blanks");
      int anchor = document.Anchor, caret = document.Caret;
      int at = Enumerable.Range(0, document.Document.Count).First(i => document.Document[i].IsValue);
      string before = document.Document.PlainText(0, document.Document.Count, _ => "<v>");
      Call(text, "CloseOpen");
      document.Anchor = document.Caret = at;
      Call(text, "Render");
      Settle();
      Assert(!blanks.Any(slot => slot.gameObject.activeSelf), "no value of the text shows nothing: no empty slot is drawn");
      Press(DockChip(dock, "Value make-condition"));
      Settle();
      Call(text, "Render");
      Settle();
      Assert(document.Document[at].IsValue && formulas.ChipOpen(out int open) && open == at && dock.Vm.Method.Value == DockMethod.Function
        && !preview.ShowsNothing(at),
        "a condition made at the caret is a value there, open in the dock; its example writes words, which show");
      // Its otherwise taken out: for the example X-Accuracy 99.5 it gives nothing.
      Press(DockSlot(dock, OverlayFunctions.Otherwise));
      Press(RemoveKey(dock));
      Press(LineFunctionName(dock));
      Settle();
      Call(text, "Render");
      Settle();
      // In the preview: it gives nothing now, so its place is kept open, an empty slot in it, between its neighbours.
      RoundedRect[] shown = blanks.Where(slot => slot.gameObject.activeSelf).ToArray();
      Assert(preview.ShowsNothing(at) && shown.Length == 1, "a value that shows nothing has one empty slot in the preview: " + shown.Length);
      Assert(map.ItemRect(at, out Rect place) & map.ItemRect(at + 1, out Rect next) & map.ItemRect(at - 1, out Rect last), "the value and its neighbours have places");
      Rect slotRect = ScreenRectOf(shown[0].rectTransform);
      float unit = preview.FrameScale / Mathf.Max(.01f, preview.Scale);
      Assert(place.width >= 12 * unit && place.xMin >= last.xMax - .5f && place.xMax <= next.xMin + .5f && slotRect.width > slotRect.height * .45f && slotRect.width > 6,
        "the empty slot has room of its own, between the letters before it and the value after: " + last + " / " + place + " / " + next + " / " + slotRect);
      Assert(map.TryValueAt(slotRect.center, out int clicked) && clicked == at, "a click on the empty slot lands on its value");
      SaveFrame(camera, texture, canvases, name + "-variable-empty");
      // Its test: combo ≥ 100, from the example's X-Accuracy = 100.
      Press(DockSlot(dock, OverlayFunctions.Test));
      Press(RowPart(dock, "left", 0));
      Press(DockChip(dock, "Value combo"));
      Press(StripBack(dock));
      Press(RowPart(dock, "sign", 0));
      Press(DockKey(dock, "Key ≥"));
      Press(StripBack(dock));
      Press(LineFunctionName(dock));
      // Its answer: the example's words taken out, the empty answer's input method is the words' field, the caret asked for at once.
      Press(DockSlot(dock, OverlayFunctions.Then));
      int asked = dock.Vm.WordsFocus.Value;
      Press(RemoveKey(dock));
      Settle();
      Call(text, "Render");
      Settle();
      LineSlotViewModel answer = LineFunction(dock).Slots[OverlayFunctions.Then];
      Assert(dock.Vm.Method.Value == DockMethod.Words && !dock.Vm.Folded.Value && answer.Empty && answer.Targeted && preview.ShowsNothing(at),
        "the answer emptied: its input method is the words' field, the empty answer ringed on the line; the value shows nothing");
      TMP_InputField field = dock.MethodRoot.GetComponentsInChildren<TMP_InputField>(false).Single(input => input.name == "Words field");
      RectTransform box = dock.MethodRoot.GetComponentsInChildren<RectTransform>(false).First(part => part.name == "Words box");
      Rect boxRect = ScreenRectOf(box), fieldRect = ScreenRectOf((RectTransform)field.transform), methodPlace = ScreenRectOf(dock.MethodRoot);
      Assert(dock.Vm.WordsFocus.Value == asked + 1 && field.customCaretColor && field.caretWidth >= 2 && !field.onFocusSelectAll && field.caretColor.a > .9f,
        "an empty place for words asks their field to take the keys, with a caret plain to see");
      Assert(Mathf.Abs(boxRect.xMin - methodPlace.xMin) < 1 && Mathf.Abs(boxRect.xMax - methodPlace.xMax) < 1 && Mathf.Abs(boxRect.yMax - methodPlace.yMax) < 1
        && fieldRect.xMin > boxRect.xMin + 20 && fieldRect.xMax <= boxRect.xMax && fieldRect.yMin >= boxRect.yMin - .5f && fieldRect.yMax <= boxRect.yMax + .5f,
        "the words' field is a box across the top of the place, its type's mark before what is typed: " + boxRect + " / " + fieldRect + " / " + methodPlace);
      SaveFrame(camera, texture, canvases, name + "-variable-words");
      // Typed words go in: they show on the line as they are, and in the preview in the value's place (the example combo is past 100).
      dock.Vm.Words = "Acc";
      Settle();
      Call(text, "Render");
      Settle();
      LinePieceViewModel typed = LineFunction(dock).Slots[OverlayFunctions.Then].Pieces.Single();
      Assert(typed.Label == "Acc" && typed.Selected && !preview.ShowsNothing(at) && !blanks.Any(slot => slot.gameObject.activeSelf),
        "typed words go into the empty answer, on the line without quotes, and the preview shows them, the empty slot gone: " + typed.Label
          + " shows-nothing=" + preview.ShowsNothing(at) + " blanks=" + blanks.Count(slot => slot.gameObject.activeSelf) + " / " + previewText(text));
      Assert(Blanks(FormulaLine(dock)) == 0, "with words typed, no hollow box is left");
      // Backspace on the keyboard: a letter at a time; never the text around the value.
      Assert(keyboard.Key(KeyDown(KeyCode.Backspace, '\0')) && dock.Vm.Words == "Ac" && keyboard.Key(KeyDown(KeyCode.Backspace, '\0')) && keyboard.Key(KeyDown(KeyCode.Backspace, '\0'))
        && dock.Vm.Words == "" && formulas.Editing.Working.Count == 1,
        "backspace takes the words back a letter at a time: " + dock.Vm.Words);
      Call(text, "Render");
      Settle();
      Assert(preview.ShowsNothing(at) && blanks.Count(slot => slot.gameObject.activeSelf) == 1, "with no letters left the value shows nothing again, the empty slot back in its place");
      // Words with no letters are one hollow box everywhere they are drawn: in the answer on the line, and on the fork's tile.
      Assert(Blanks(FormulaLine(dock)) == 1 && StripOf(dock) == null,
        "words with no letters are a hollow box in the condition's answer on the line, not an empty pill");
      Press(LineFunctionName(dock));
      Settle();
      Transform yesTile = ForkSlot(dock, OverlayFunctions.Then).transform;
      Assert(Blanks(yesTile) == 1 && !yesTile.GetComponentsInChildren<TextMeshProUGUI>(false).Any(label => label.text.Length == 0 && label.name != "Blank words"),
        "back on the fork, the answer's words with no letters are the same hollow box");
      SaveFrame(camera, texture, canvases, name + "-variable-blank-words");
      Press(ForkSlot(dock, OverlayFunctions.Then));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Words && !dock.Vm.Folded.Value, "back into the answer, its words' field again");
      Assert(keyboard.Key(KeyDown(KeyCode.Backspace, '\0')) && formulas.Editing.Working.Count == 0 && formulas.Editing.Depth == 1 && document.Document[at].IsValue,
        "once more and the empty words go from the answer; the dock stays in it and the value in the text");
      Press(DockChip(dock, "Value combo"));
      Settle();
      Assert(formulas.Editing.Working.Count == 1 && keyboard.Key(KeyDown(KeyCode.Backspace, '\0')) && formulas.Editing.Working.Count == 0,
        "a value picked from the list goes whole with one backspace");
      // The value made for this is taken out again, and the text is as it was.
      Call(text, "CloseOpen");
      document.DeleteRange(at, at + 1);
      document.Anchor = anchor;
      document.Caret = caret;
      Call(text, "Render");
      Settle();
      Assert(document.Document.PlainText(0, document.Document.Count, _ => "<v>") == before && !blanks.Any(slot => slot.gameObject.activeSelf),
        "the text is as it was: " + document.Document.PlainText(0, document.Document.Count, _ => "<v>"));
    }

    /// <summary>
    /// The fork says which answer is which without a word and whatever the
    /// values are now: "if" before what it tests, ✓ on the way to the
    /// answer for when it holds, ✕ on the way to the other, each mark on its
    /// way between the bar and its tile, over the tile's middle. Both tiles
    /// keep their words, "then" and "otherwise".
    /// </summary>
    private static void CheckForkMarks(DockProbe dock, string what)
    {
      Settle();
      RectTransform yesMark = ByName<RectTransform>(dock.MethodRoot, "Condition mark true"), noMark = ByName<RectTransform>(dock.MethodRoot, "Condition mark false");
      Assert(yesMark != null && noMark != null && yesMark.gameObject.activeInHierarchy && noMark.gameObject.activeInHierarchy,
        what + ": the fork's two ways are marked");
      Assert(yesMark.GetComponentInChildren<UiIcon>().Kind == UiIconKind.Check && noMark.GetComponentInChildren<UiIcon>().Kind == UiIconKind.Close,
        what + ": ✓ on the way to the answer for when it holds, ✕ on the other");
      Rect yes = ScreenRectOf((RectTransform)ForkSlot(dock, OverlayFunctions.Then).transform), no = ScreenRectOf((RectTransform)ForkSlot(dock, OverlayFunctions.Otherwise).transform),
        bar = ScreenRectOf((RectTransform)ForkSlot(dock, OverlayFunctions.Test).transform), check = ScreenRectOf(yesMark), cross = ScreenRectOf(noMark);
      Assert(Mathf.Abs(check.center.x - yes.center.x) < 1 && Mathf.Abs(cross.center.x - no.center.x) < 1
        && check.yMin >= yes.yMax + 1 && cross.yMin >= no.yMax + 1 && check.yMax <= bar.yMin && Mathf.Abs(check.width - check.height) < .5f,
        what + ": each mark is on its way, over its tile's middle, between the bar and the tile: " + check + " / " + yes + " / " + cross + " / " + no);
      string[] words = dock.MethodRoot.GetComponentsInChildren<TextMeshProUGUI>(false).Select(label => label.text).ToArray();
      OverlayVariableWords said = FormulaWords.Current;
      Assert(words.Contains(said.ConditionStart) && words.Contains(said.Then) && words.Contains(said.Otherwise),
        what + ": the fork still reads if, then and otherwise: " + string.Join(" | ", words));
    }

    private static string previewText(TextEditorScreen text) => TextPreviewOf(text).Text.text;

    // How many hollow boxes for words not typed yet are drawn under a part.
    private static int Blanks(Transform part) =>
      part == null ? 0 : part.GetComponentsInChildren<RectTransform>(false).Count(box => box.name == "Blank words");

    /// <summary>
    /// A value with decimals, picked, is its own input method: its number
    /// written out to four decimals in the middle of a card, solid as far as it
    /// is read and faint past it, the operators under it. A digit pressed is
    /// where it ends: what a condition compares and a text writes; on the line
    /// its pill says it quietly ("0.0").
    /// </summary>
    private static void CheckValueDigits(TextEditorScreen text, DockProbe dock, Camera camera, RenderTexture texture, Canvas[] canvases, string name)
    {
      TextDocumentEditing document = TextDocumentOf(text);
      TextFormulas formulas = TextFormulasOf(text);
      PropertyButtonViewModel size = Field<TextSize>(text, "_size").Button;
      TextMeshProUGUI previewText = TextPreviewOf(text).Text;
      Call(text, "CloseOpen");
      Settle();

      // In a condition: progress, compared with 0.
      PressBar(text, size);
      Settle();
      Press(DockChip(dock, "Value make-condition"));
      Press(DockSlot(dock, OverlayFunctions.Test));
      Press(DockChip(dock, "Value make-list"));
      Press(RowPart(dock, "left", 0));
      Press(DockChip(dock, "Value progress-current"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Digits && dock.Vm.Folded.Value && formulas.Editing.SelectedPiece?.Value == OverlayValueId.ProgressCurrent,
        "progress picked in what a row compares has its own input method: its number");
      Assert(Written(dock) == "48.0000" && Solid(dock) == "48" && dock.Vm.Digits.Read == 0,
        "its number written out to four decimals (the example 48), solid as far as it is read, whole as the game shows it: " + Written(dock) + " / " + Solid(dock));
      Rect card = ScreenRectOf(DigitsCard(dock)), strip = ScreenRectOf(StripOf(dock)), place = ScreenRectOf(dock.MethodRoot);
      Rect[] glyphs = DigitsGlyphs(dock).Select(glyph => ScreenRectOf((RectTransform)glyph.transform)).ToArray();
      Rect[] operators = new[] { "Key ÷", "Key ×", "Key −", "Key +" }.Select(key => ScreenRectOf((RectTransform)DockKey(dock, key).transform)).ToArray();
      Assert(card.yMax <= strip.yMin - 1 && Mathf.Abs(card.xMin - place.xMin) < 1 && Mathf.Abs(card.xMax - place.xMax) < 1
        && operators.All(op => op.yMax <= card.yMin + .5f && op.yMin >= place.yMin - .5f && Mathf.Abs(op.center.y - operators[0].center.y) < .5f),
        "the number's card spans the place under the strip, the operators under it at the bottom: " + card + " / " + strip);
      Assert(Enumerable.Range(0, glyphs.Length - 1).All(i => glyphs[i].xMax <= glyphs[i + 1].xMin + .5f)
        && glyphs.All(glyph => Mathf.Abs(glyph.height - card.height) < 1 && card.Contains(glyph.center)),
        "its parts stand in a row, each as tall as the card to be pressed: " + string.Join(" ", glyphs.Select(glyph => glyph.ToString())));
      TextMeshProUGUI[] inks = DigitsGlyphs(dock).Select(glyph => glyph.GetComponentInChildren<TextMeshProUGUI>()).ToArray();
      foreach (TextMeshProUGUI ink in inks)
        ink.ForceMeshUpdate();
      float left = inks.Min(ink => RectTransformUtility.WorldToScreenPoint(null, ink.rectTransform.TransformPoint(ink.textBounds.min)).x),
        right = inks.Max(ink => RectTransformUtility.WorldToScreenPoint(null, ink.rectTransform.TransformPoint(ink.textBounds.max)).x);
      float unit = card.height / (KeypadView.MethodHeight - FunctionStripView.Height - FunctionStripView.Gap - KeypadView.KeyHeightIn(InputMethodView.FoldedHeight) - KeypadView.Gap);
      Assert(Mathf.Abs((left + right) / 2 - card.center.x) < 2 && inks.All(ink => !ink.isTextTruncated && ink.fontSize <= 40),
        "the number stands in the middle of its card, smaller than the mock's: " + (left + right) / 2 + " / " + card.center.x + " · size " + inks[0].fontSize);
      Assert(inks.Skip(3).All(ink => ink.GetComponentInParent<CanvasGroup>() != null || true), "drawn");
      SaveFrame(camera, texture, canvases, name + "-variable-digits");
      // Under the pointer a digit turns the highlight color, with nothing drawn behind it.
      Pressable third = DigitsKey(dock, 3);
      third.OnPointerEnter(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current));
      Settle();
      UnityEngine.UI.Graphic[] behind = third.GetComponentsInChildren<UnityEngine.UI.Graphic>(false).Where(part => !(part is TMP_Text)).ToArray();
      Assert(behind.All(part => part.color.a < .01f),
        "a digit under the pointer has no fill behind it: " + string.Join(" ", behind.Select(part => part.name + " " + part.color.a)));
      third.OnPointerExit(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current));
      Settle();
      // One decimal: pressed where it stands; compared at it, so 0.1 is not 0; the pill says so.
      Press(DigitsKey(dock, 1));
      Settle();
      LinePieceViewModel progressPill = dock.Vm.Line.Root.Pieces[0].Slots[OverlayFunctions.Left].Pieces.Single();
      Assert(formulas.Editing.SelectedPiece.Digits == 1 && dock.Vm.Digits.Read == 1 && Solid(dock) == "48.0" && Written(dock) == "48.0000"
        && progressPill.Digits == "0.0" && dock.Vm.Method.Value == DockMethod.Digits,
        "the first decimal pressed: read to it, solid to it; its pill in the comparison on the line says 0.0: " + Solid(dock) + " / " + progressPill.Digits);
      Assert(dock.Root.GetComponentsInChildren<TextMeshProUGUI>(false).Any(label => label.name == "Digits" && label.text == "0.0"),
        "it is said quietly after the value's name on the line");
      // The point reads it whole again.
      Press(DigitsKey(dock, -1));
      Settle();
      Assert(formulas.Editing.SelectedPiece.Digits == -1 && Solid(dock) == "48", "the point pressed reads it whole, as it shows: back to its own");
      Press(DigitsKey(dock, 1));
      Press(StripBack(dock));
      Press(RowPart(dock, "sign", 0));
      Press(DockKey(dock, "Key ≠"));
      Press(StripBack(dock));
      Press(RowPart(dock, "right", 0));
      Press(DockKey(dock, "Key 0"));
      Press(StripBack(dock));
      Press(LineFunctionName(dock));
      Press(DockSlot(dock, OverlayFunctions.Then));
      Press(RemoveKey(dock));
      foreach (string key in new[] { "Key 6", "Key 0" })
        Press(DockKey(dock, key));
      Press(DockSlot(dock, OverlayFunctions.Otherwise));
      Press(RemoveKey(dock));
      foreach (string key in new[] { "Key 4", "Key 0" })
        Press(DockKey(dock, key));
      Settle();
      Assert(document.Document[0].SizeFormula == "if(all({progress-current:1}!=0);60;40)", "the size saves progress read at one decimal: " + document.Document[0].SizeFormula);
      Press(LineFunctionName(dock));
      Press(DockSlot(dock, OverlayFunctions.Test));
      Settle();
      Assert(dock.Vm.Form.Slot(0).LeftBrief.Value.Length > 0 && dock.Vm.Form.Key.Value == OverlayFunctions.All, "the list's row shows what it compares");
      Press(LineFunctionName(dock));
      Settle();
      SaveFrame(camera, texture, canvases, name + "-variable-digits-fork");
      Finish(text);
      document.Undo();
      Call(text, "CloseOpen");
      Settle();

      // In the text: X-Accuracy written at four decimals, zeros kept; back at its own two it is its name alone.
      int accuracy = Enumerable.Range(0, document.Document.Count).First(i => document.Document[i].IsValue && document.Document[i].Value == "accuracy");
      formulas.OpenChip(accuracy);
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Digits && !dock.Vm.Folded.Value && dock.Vm.Digits.Read == 2 && Solid(dock) == "99.50" && Written(dock) == "99.5000",
        "X-Accuracy picked in the text: read at its own two decimals, as the overlay shows it: " + Solid(dock));
      Rect wholeCard = ScreenRectOf(DigitsCard(dock));
      Assert(wholeCard.height > card.height && DigitsGlyphs(dock).All(glyph => glyph.GetComponentInChildren<TextMeshProUGUI>().fontSize <= 40),
        "with the whole place the card is taller; the number no larger than 40");
      SaveFrame(camera, texture, canvases, name + "-variable-digits-text");
      Press(DigitsKey(dock, 4));
      Settle();
      Call(text, "Render");
      Settle();
      Assert(document.Document[accuracy].Value == "{accuracy:4}" && previewText.text.Contains("99.5000"),
        "the fourth decimal pressed, the text writes it at four, zeros kept: " + document.Document[accuracy].Value);
      Press(DigitsKey(dock, 2));
      Settle();
      Call(text, "Render");
      Assert(document.Document[accuracy].Value == "accuracy" && previewText.text.Contains("99.5") && !previewText.text.Contains("99.50"),
        "back at its own count it is the value alone again: " + document.Document[accuracy].Value);
      // An operator carries on a calculation from it.
      Press(DockKey(dock, "Key ×"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Keypad && formulas.Editing.Working.Count == 3, "× joins a number to it, which the keypad types");
      document.Undo();
      Call(text, "CloseOpen");
      Settle();
      Assert(document.Document[accuracy].Value == "accuracy", "the text is as it was: " + document.Document[accuracy].Value);
    }

    // The digits input method's parts, in order: the whole part, the point, the four decimals.
    private static Pressable[] DigitsGlyphs(DockProbe dock)
    {
      Settle();
      return dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Where(key => key.name.StartsWith("Digits ")).ToArray();
    }

    // The part that reads the picked value at <paramref name="digits"/> decimals; -1 for the point.
    private static Pressable DigitsKey(DockProbe dock, int digits) =>
      DigitsGlyphs(dock).Single(key => key.name == (digits < 0 ? "Digits point" : "Digits " + digits));

    private static RectTransform DigitsCard(DockProbe dock) =>
      dock.MethodRoot.GetComponentsInChildren<RectTransform>(false).First(part => part.name == "Digits number");

    // The number as written, and its solid part.
    private static string Written(DockProbe dock) => string.Concat(dock.Vm.Digits.Glyphs.Select(glyph => glyph.Text.Value));

    private static string Solid(DockProbe dock) =>
      string.Concat(dock.Vm.Digits.Glyphs.Where(glyph => glyph.Solid.Value).Select(glyph => glyph.Text.Value));

    private static Event KeyDown(KeyCode code, char character) => new() { type = EventType.KeyDown, keyCode = code, character = character };

    // The same frame at twice the pixels, to look at closely.
    private static void SaveFrameLarge(Camera camera, Canvas[] canvases, string name)
    {
      _refresh?.Invoke();
      UiTidyAudit.Inspect(name);
      int width = Screen.width * 2,
        height = Screen.height * 2;
      RenderTexture large = new RenderTexture(width, height, 24);
      RenderTexture before = camera.targetTexture;
      camera.targetTexture = large;
      foreach (Canvas canvas in canvases)
      {
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1;
        canvas.scaleFactor = 2;
      }
      canvases[0].planeDistance = 2;
      Canvas.ForceUpdateCanvases();
      camera.Render();
      RenderTexture.active = large;
      Texture2D image = new Texture2D(width, height, TextureFormat.RGB24, false);
      image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
      image.Apply();
      File.WriteAllBytes(Path.Combine(_output, name + ".png"), image.EncodeToPNG());
      RenderTexture.active = null;
      Object.DestroyImmediate(image);
      camera.targetTexture = before;
      large.Release();
      Object.DestroyImmediate(large);
      foreach (Canvas canvas in canvases)
      {
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.scaleFactor = 1;
      }
      Canvas.ForceUpdateCanvases();
    }
  }
}
