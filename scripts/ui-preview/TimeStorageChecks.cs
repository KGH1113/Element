using System.Collections.Generic;
using System.Linq;
using Element.Presentation.Localization;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Text;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor;
using Element.Presentation.OverlayEditor.Canvas;
using Element.Presentation.OverlayEditor.Canvas.Storage;
using Element.Presentation.OverlayEditor.Kinds;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.Storage;
using Element.Presentation.OverlayEditor.TextEditor;
using Element.Presentation.Ui.ColorPicker;
using ElementUI.Ugui;
using TMPro;
using UnityEngine;

namespace Element.Editor
{
  // Shared storage, including the layout panel, its dock and references from the text editor.
  public static partial class SettingsPreview
  {
    private static void CheckTimeStorage(OverlayEditorScreen editor, OverlayCanvasHost host, Camera camera, RenderTexture texture,
      Canvas[] canvases, string name)
    {
      TextOverlayElement accuracy = host.LayoutTargets.OfType<TextOverlayElement>().Single(target => target.Id == "accuracy");
      int before = host.Storages.Settings.Count;
      ICanvasActions canvas = editor;
      canvas.Storage();
      Settle();
      StoragePanel floating = Field<StoragePanel>(editor, "_storage");
      StorageEntries storages = Field<StorageEntries>(floating, "_entries");
      StoragePanelViewModel panel = Field<StoragePanelViewModel>(floating, "_model");
      Transform frame = floating.Root;
      StorageFormulaEditor field = floating.Editor;
      List<OverlayStorageSettings> draft() => host.Storages.Settings.Skip(before).ToList();
      StorageCardViewModel card(int index) => panel.Cards.Value[before + index];
      void Done(bool save = true)
      {
        field.Close(save);
        Assert(!field.IsOpen, "the completed storage field closes");
        canvas.UpdateFrames();
        Settle();
      }
      DockProbe Probe()
      {
        Assert(field.IsOpen, "the storage formula editor is open");
        canvas.UpdateFrames();
        Settle();
        return DockOf(field);
      }
      Pressable add = ByName<Pressable>(frame, "Storage add");
      Assert(floating.Visible && add != null && panel.Cards.Value.Length == before && InsideScreen(ScreenRectOf(floating.Root)),
        "the layout panel shows the preset's storages and an add button");
      Rect start = floating.Bounds;
      floating.BeginDrag(start.position + Vector2.one * 5);
      floating.Move(start.position + new Vector2(80, 30), false);
      Settle();
      Assert(floating.Bounds.x > start.x && Mathf.Abs(floating.Bounds.width - start.width) < 1,
        "the panel moves by its header and keeps its width");
      // + lists what a storage can hold; a number makes a card whose first value opens in the dock.
      Press(add);
      Settle();
      Pressable[] types = frame.GetComponentsInChildren<Pressable>(false).Where(key => key.name.StartsWith("Storage types ")).ToArray();
      Assert(panel.AddMenuOpen.Value && types.Length == 7 && types.All(key => InsideScreen(ScreenRectOf((RectTransform)key.transform))),
        "+ lists the seven types: " + types.Length);
      SaveFrame(camera, texture, canvases, name + "-storage-types");
      Press(types.Single(key => key.name == "Storage types number"));
      DockProbe dock = Probe();
      Assert(!panel.AddMenuOpen.Value && draft().Count == 1 && draft()[0].Type == "number" && draft()[0].Initial == "0"
        && dock.Vm.Method.Value == DockMethod.Keypad && dock.Vm.Line.Name == Strings.Storage.Line.First(draft()[0].Name),
        "a number storage starts at 0, its first value open on the keypad: " + dock.Vm.Line.Name);
      string first = draft()[0].Key;
      Done();

      // A condition: 만약 true → 5. The card's head shows what it holds now.
      Press(ByName<Pressable>(frame, "Storage " + first + " add rule"));
      dock = Probe();
      Assert(draft()[0].Rules.Count == 0 && dock.Vm.Method.Value == DockMethod.Switch && dock.Vm.Line.Name == Strings.Storage.Line.Condition(draft()[0].Name, 1),
        "a condition opens its 만약 with true and false: " + dock.Vm.Line.Name);
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(part => part.name == "Switch true"));
      Done();
      Press(ByName<Pressable>(frame, "Storage storage:" + first + ";value;0"));
      dock = Probe();
      Assert(dock.Vm.Method.Value == DockMethod.Keypad, "its → takes the storage's type, a number: " + dock.Vm.Method.Value);
      Press(DockKey(dock, "Key 5"));
      Done();
      host.Tick();
      storages.FollowNow(host.Values);
      Settle();
      TextMeshProUGUI now = ByName<TextMeshProUGUI>(frame, "Storage " + first + " now");
      Assert(card(0).Now.Value == "5" && now != null && now.text == "5", "the card's head shows what it holds after its condition: 5");

      // 방금 바뀜 and 포함 in two more conditions' 만약; 개수 and 다른 저장공간 in a →.
      Press(ByName<Pressable>(frame, "Storage " + first + " add rule"));
      dock = Probe();
      Press(DockChip(dock, "Value make-changed"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Function && dock.Vm.Form.Key.Value == OverlayFunctions.Changed
        && ByName<RectTransform>(dock.MethodRoot, "Changed lamp") != null,
        "방금 바뀜 goes in a condition, its lamp and moments in the dock: " + dock.Vm.Form.Key.Value);
      SaveFrame(camera, texture, canvases, name + "-storage-fn-changed");
      // It comes in empty: what it watches is picked into its slot, and then it is done.
      Press(ForkSlot(dock, 0));
      Press(DockChip(dock, "Value combo"));
      Done();
      Assert(draft()[0].Rules[1].When.StartsWith("changed("), "Just changed can trigger a storage update");
      Press(ByName<Pressable>(frame, "Storage " + first + " add rule"));
      dock = Probe();
      Press(DockChip(dock, "Value make-has"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Function && dock.Vm.Form.Key.Value == OverlayFunctions.Has
        && ByName<RectTransform>(dock.MethodRoot, "Holds answer") != null && ByName<RectTransform>(dock.MethodRoot, "List open") != null,
        "포함 shows the list in [ ] and its answer: " + dock.Vm.Form.Key.Value);
      SaveFrame(camera, texture, canvases, name + "-storage-fn-has");
      // Left unfilled, Enter is refused and the condition keeps what it had: nothing yet.
      field.Close(true);
      Assert(dock.Owner != null && dock.Vm.Alarmed.Value && draft()[0].Rules.Count == 2,
        "an unfilled 포함 doesn't add a condition");
      Done(false);
      Assert(draft()[0].Rules.Count == 2 && card(0).Rules.Length == 2, "cancelling a condition leaves no blank row");
      Press(ByName<Pressable>(frame, "Storage storage:" + first + ";value;1"));
      dock = Probe();
      Press(DockChip(dock, "Value make-count"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Function && dock.Vm.Form.Key.Value == OverlayFunctions.Count
        && ByName<TextMeshProUGUI>(dock.MethodRoot, "Count result") != null,
        "개수 shows the list numbered and how many: " + dock.Vm.Form.Key.Value);
      SaveFrame(camera, texture, canvases, name + "-storage-fn-count");
      Done(false);
      // 이전 값 in the same →: what the watched value was before it changed.
      Press(ByName<Pressable>(frame, "Storage storage:" + first + ";value;1"));
      dock = Probe();
      Press(DockChip(dock, "Value make-previous"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Function && dock.Vm.Form.Key.Value == OverlayFunctions.Previous
        && ByName<TextMeshProUGUI>(dock.MethodRoot, "Previous result") != null,
        "이전 값 shows what it watches and what it gives: " + dock.Vm.Form.Key.Value);
      Press(ForkSlot(dock, 0));
      Press(DockChip(dock, "Value combo"));
      SaveFrame(camera, texture, canvases, name + "-storage-fn-previous");
      Done();
      Assert(draft()[0].Rules[1].Value == "prev({combo})", "이전 값 puts what the value was: " + draft()[0].Rules[1].Value);
      Press(ByName<Pressable>(frame, "Storage " + first + " add rule"));
      dock = Probe();
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(part => part.name == "Switch false"));
      Done();
      Press(ByName<Pressable>(frame, "Storage storage:" + first + ";value;2"));
      dock = Probe();
      Assert(DockListed(dock, "Value " + first) && !DockListed(dock, "Value make-storage-ref"),
        "a storage is in Values directly");
      Press(DockChip(dock, "Value " + first));
      Done();
      Assert(draft()[0].Rules[2].Value.Contains(first), "a card can read its own stored value");
      SaveFrame(camera, texture, canvases, name + "-storage-card");

      // Pointed at, the card and a condition show their ✕; a condition's number carries it to another place.
      card(0).Hovered.Value = true;
      card(0).Rules[0].Hovered.Value = true;
      Settle();
      Pressable cardRemove = ByName<Pressable>(frame, "Storage " + first + " remove");
      Pressable ruleRemove = ByName<Pressable>(frame, "Storage rule " + first + ":0 remove");
      Assert(cardRemove != null && cardRemove.gameObject.activeInHierarchy && ruleRemove != null && ruleRemove.gameObject.activeInHierarchy,
        "pointed at, the card and the condition show their ✕");
      SaveFrame(camera, texture, canvases, name + "-storage-hover");
      string runsFirst = draft()[0].Rules[0].When, runsSecond = draft()[0].Rules[1].When, runsThird = draft()[0].Rules[2].When;
      card(0).Rules[0].Drop(card(0).Rules[2].Drag());
      Settle();
      Assert(draft()[0].Rules.Count == 3 && draft()[0].Rules[0].When == runsThird && draft()[0].Rules[1].When == runsFirst
        && draft()[0].Rules[2].When == runsSecond,
        "the third condition carried onto the first runs first: " + string.Join(" | ", draft()[0].Rules.Select(rule => rule.When)));
      card(0).Rules[0].Hovered.Value = true;
      Settle();
      Press(ByName<Pressable>(frame, "Storage rule " + first + ":0 remove"));
      Settle();
      Assert(draft()[0].Rules.Count == 2 && draft()[0].Rules[0].When == runsFirst, "its ✕ takes a condition away");

      // The name is typed where it is.
      Press(ByName<Pressable>(frame, "Storage " + first + " name"));
      Settle();
      Assert(card(0).Renaming.Value && ByName<RectTransform>(frame, "Storage " + first + " rename") != null, "a press on the name makes it a field");
      card(0).RenameText = L("최고 콤보", "Best combo");
      card(0).EndRename(false);
      Settle();
      Assert(draft()[0].Name == L("최고 콤보", "Best combo") && card(0).Name == draft()[0].Name, "Enter keeps the new name: " + draft()[0].Name);

      // A text storage starts with a real, editable Text value.
      Press(add);
      Settle();
      Press(ByName<Pressable>(frame, "Storage types text"));
      dock = Probe();
      Assert(draft().Count == 2 && dock.Vm.Method.Value == DockMethod.Words, "a Text storage opens its literal");
      dock.Vm.Words = "Hello";
      Done();
      Assert(draft()[1].Initial == "\"Hello\"", "the text is saved as a literal");
      // The mark lists the types to change to: a text storage becomes a key, starting from a key to press.
      string second = draft()[1].Key;
      Press(ByName<Pressable>(frame, "Storage " + second + " type"));
      Settle();
      Assert(card(1).TypeMenuOpen.Value && ByName<Pressable>(frame, "Storage " + second + " types key") != null, "the mark lists the types");
      SaveFrame(camera, texture, canvases, name + "-storage-change-type");
      Press(ByName<Pressable>(frame, "Storage " + second + " types key"));
      Settle();
      Assert(draft()[1].Type == "key" && draft()[1].Initial.Length == 0, "the storage holds a key now, from a key still to press: " + draft()[1].Initial);
      Press(ByName<Pressable>(frame, "Storage storage:" + second + ";initial"));
      dock = Probe();
      Assert(dock.Vm.Method.Value == DockMethod.Key && dock.Vm.KeyShown.Value.Length == 0,
        "a key's first value waits on its key cap: " + dock.Vm.Method.Value);
      field.Key("K");
      Settle();
      Assert(dock.Vm.KeyShown.Value == "K", "the key pressed shows on the cap: " + dock.Vm.KeyShown.Value);
      SaveFrame(camera, texture, canvases, name + "-storage-key");
      Done();
      Assert(draft()[1].Initial.Contains("K"), "the storage keeps the key: " + draft()[1].Initial);

      // A list storage starts with nothing; its first value is picked from the values that are lists.
      Press(add);
      Settle();
      Press(ByName<Pressable>(frame, "Storage types list"));
      dock = Probe();
      Assert(draft().Count == 3 && draft()[2].Initial == "list()" && DockListed(dock, "Value pressed-keys"),
        "a list storage offers a list of pressed keys: " + draft()[2].Initial);
      SaveFrame(camera, texture, canvases, name + "-storage-list");
      // 이전 값 takes a list as well: what the keys held were before they changed.
      Assert(DockListed(dock, "Value make-previous"), "a list's place offers 이전 값");
      Press(DockChip(dock, "Value make-previous"));
      Settle();
      Press(ForkSlot(dock, 0));
      Assert(DockListed(dock, "Value pressed-keys"), "이전 값's slot in a list's place offers the keys held");
      Press(DockChip(dock, "Value pressed-keys"));
      SaveFrame(camera, texture, canvases, name + "-storage-list-previous");
      Done();
      Assert(draft()[2].Initial == "prev({pressed-keys})", "a list goes into 이전 값: " + draft()[2].Initial);

      // A time storage opens the keypad with its colon.
      Press(add);
      Settle();
      Press(ByName<Pressable>(frame, "Storage types time"));
      dock = Probe();
      Assert(draft().Count == 4 && dock.Vm.Method.Value == DockMethod.Time && DockKey(dock, "Key colon") != null,
        "a time storage opens the keypad with a colon: " + dock.Vm.Method.Value);
      SaveFrame(camera, texture, canvases, name + "-storage-time");
      Done();
      SaveFrame(camera, texture, canvases, name + "-storage-panel");

      // The card's ✕ takes the storage away.
      card(3).Hovered.Value = true;
      Settle();
      Press(ByName<Pressable>(frame, "Storage " + draft()[3].Key + " remove"));
      Settle();
      Assert(draft().Count == 3 && panel.Cards.Value.Length == before + 3, "the remove button takes its storage away");
      canvas.Undo();
      Settle();
      Assert(draft().Count == 4, "undo restores the storage");
      canvas.Redo();
      Settle();
      Assert(draft().Count == 3, "redo removes the storage again");

      Press(add);
      Settle();
      Press(ByName<Pressable>(frame, "Storage types color"));
      dock = Probe();
      UiColorPicker picker = Field<UiColorPicker>(field, "_picker");
      Assert(dock.Vm.Method.Value == DockMethod.Color && picker.Visible && InsideScreen(ScreenRectOf(picker.Root)),
        "a shared color opens the regular color picker inside the screen");
      ColorPickerProbe.Hex(picker.Root).text = "#5AC8FA";
      picker.Commit();
      Settle();
      SaveFrame(camera, texture, canvases, name + "-storage-color");
      Done();
      Assert(draft()[3].Initial == "#5AC8FA" && draft()[3].Current.Text == "#5AC8FA",
        "the color picker updates both the initial and the live color: " + draft()[3].Initial);
      storages.Remove(draft()[3].Key);
      Select(editor, IndexOf(editor, accuracy));
      PressEdit(editor);
      TextEditorScreen text = (TextEditorScreen)Kind<TextKind>(editor).Editor;
      Settle();
      dock = DockOf(text);
      var document = TextDocumentOf(text);
      document.Caret = document.Anchor = 0;
      Call(text, "Render");
      Settle();
      Press(DockChip(dock, "Value " + first));
      Settle();
      Assert(document.SelectedValue(out int index) && index == 0 && document.Document[index].Value.Contains(first),
        "an inserted storage is immediately selected");
      Press(DockChip(dock, "Value combo"));
      Settle();
      Assert(document.SelectedValue(out index) && index == 1 && document.Document[0].Value.Contains(first) && document.Document[1].Value == "combo",
        "a second value is selected beside the storage");
      Press(DockChip(dock, "Value make-text"));
      Settle();
      Assert(document.SelectedValue(out index) && index == 2 && dock.Vm.Method.Value == DockMethod.Words,
        "Text creates a separate selected value and opens its input");
      dock.Vm.Words = " pts";
      Settle();
      Assert(document.Document[2].Value == "\" pts\"", "the Text value keeps its leading space");
      TextFormulasOf(text).OpenChip(1);
      Press(DockKey(dock, "Key %"));
      Press(DockKey(dock, "Key 7"));
      Settle();
      Assert(document.Document[1].Value == "{combo}%7" && document.Document[0].Value.Contains(first),
        "remainder calculates inside the selected value");
      SaveFrame(camera, texture, canvases, name + "-storage-siblings");
      Call(text, "CloseOpen");
      document.Anchor = 2;
      document.Caret = 1;
      Call(text, "Render");
      Settle();
      Press(DockChip(dock, "Value miss"));
      Settle();
      Assert(document.SelectedValue(out index) && index == 2 && document.Document[1].Value == "{combo}%7"
        && document.Document[2].Value == "miss" && document.Document[3].Value == "\" pts\"",
        "a backwards selection with the formula closed still inserts and selects a sibling to its right");
      text.Close(false, true);
      canvas.UpdateFrames();
      Settle();
      string previous = accuracy.Settings.MoveXFormula;
      accuracy.Settings.MoveXFormula = "{" + first + "}";
      storages.Remove(first);
      Settle();
      Assert(draft().Count == 3 && panel.Notice.Value.Contains(Kind<TextKind>(editor).Label(accuracy)),
        "deletion identifies the element using the storage: " + panel.Notice.Value);
      SaveFrame(camera, texture, canvases, name + "-storage-in-use");
      accuracy.Settings.MoveXFormula = previous;
      foreach (var storage in draft())
        storages.Remove(storage.Key);
      Assert(host.Storages.Settings.Count == before, "all temporary storages are removed");
      canvas.Storage();
      Settle();
    }
  }
}
