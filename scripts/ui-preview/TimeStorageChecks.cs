using System.Collections.Generic;
using System.Linq;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Text;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor;
using Element.Presentation.OverlayEditor.Kinds;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.Storage;
using Element.Presentation.OverlayEditor.TextEditor;
using ElementUI.Ugui;
using TMPro;
using UnityEngine;

namespace Element.Editor
{
  // Storages as the player makes them in the panel left of the preview, a
  // card each: a type picked from "+", the first value opened in the dock,
  // numbered conditions added, moved and taken away, a name typed in place,
  // the type changed from the card's mark; and the new functions' input
  // methods (시각 쓰기, 포함, 개수, 방금 바뀜, 리스트, 다른 저장공간), a
  // key registered by pressing it, and a time's keypad. Cancel leaves the
  // element as it was.
  public static partial class SettingsPreview
  {
    private static void CheckTimeStorage(OverlayEditorScreen editor, OverlayCanvasHost host, Camera camera, RenderTexture texture,
      Canvas[] canvases, string name)
    {
      TextOverlayElement accuracy = host.LayoutTargets.OfType<TextOverlayElement>().Single(target => target.Id == "accuracy");
      int storagesBefore = accuracy.Settings.Storages.Count;
      Select(editor, IndexOf(editor, accuracy));
      PressEdit(editor);
      TextEditorScreen text = (TextEditorScreen)Kind<TextKind>(editor).Editor;
      Assert(text.IsOpen, "the X-Accuracy text opens in the editor");
      Settle();
      Transform frame = EditorScreen(text).Frame;
      DockProbe dock = DockOf(text);
      ElementStorages storages = Field<ElementStorages>(text, "_storages");
      StoragePanelViewModel panel = Field<StoragePanel>(text, "_storagePanel").Model;
      List<OverlayStorageSettings> draft() => Field<List<OverlayStorageSettings>>(storages, "_draft");
      StorageCardViewModel card(int index) => panel.Cards.Value[index];
      OverlayValues values = Field<OverlayValues>(text, "_values");

      // The panel stands left of the preview, as wide as the column on the right; with none yet, only its head.
      RectTransform rows = ByName<RectTransform>(frame, "Storage rows");
      Pressable add = ByName<Pressable>(frame, "Storage add");
      Assert(rows != null && add != null && panel.Cards.Value.Length == 0, "the storage panel has its head with + and no cards");
      Rect panelRect = ScreenRectOf(rows), previewRect = ScreenRectOf(TextPreviewOf(text).Text.rectTransform);
      Rect column = ScreenRectOf(EditorInspector(text).Root);
      Assert(panelRect.xMax <= previewRect.xMin && InsideScreen(panelRect) && Mathf.Abs(panelRect.width - column.width) < 2,
        "the panel stands left of the preview, as wide as the property column: " + panelRect + " / " + column);

      // + lists what a storage can hold; a number makes a card whose first value opens in the dock.
      Press(add);
      Settle();
      Pressable[] types = frame.GetComponentsInChildren<Pressable>(false).Where(key => key.name.StartsWith("Storage types ")).ToArray();
      Assert(panel.AddMenuOpen.Value && types.Length == 7 && types.All(key => InsideScreen(ScreenRectOf((RectTransform)key.transform))),
        "+ lists the seven types: " + types.Length);
      SaveFrame(camera, texture, canvases, name + "-storage-types");
      Press(types.Single(key => key.name == "Storage types number"));
      Settle();
      Assert(!panel.AddMenuOpen.Value && draft().Count == 1 && draft()[0].Type == "number" && draft()[0].Initial == "0"
        && dock.Vm.Method.Value == DockMethod.Keypad && dock.Vm.Line.Name.EndsWith(L("처음", "First")),
        "a number storage starts at 0, its first value open on the keypad: " + dock.Vm.Line.Name);
      string first = draft()[0].Key;
      Finish(text);

      // A condition: 만약 true → 5. The card's head shows what it holds now.
      Press(ByName<Pressable>(frame, "Storage " + first + " add rule"));
      Settle();
      Assert(draft()[0].Rules.Count == 1 && dock.Vm.Method.Value == DockMethod.Switch && dock.Vm.Line.Name.EndsWith("1 " + L("만약", "If")),
        "a condition opens its 만약 with true and false: " + dock.Vm.Line.Name);
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(part => part.name == "Switch true"));
      Finish(text);
      Press(ByName<Pressable>(frame, "Storage storage:" + first + ":value:0"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Keypad, "its → takes the storage's type, a number: " + dock.Vm.Method.Value);
      Press(DockKey(dock, "Key 5"));
      Finish(text);
      // A frame of the overlay runs the rules; the editor's next frame shows what they left (its Tick reads the
      // mouse, which the batch editor can't, so only the part that follows the storages runs here).
      host.Tick();
      storages.FollowNow(values);
      Settle();
      TextMeshProUGUI now = ByName<TextMeshProUGUI>(frame, "Storage " + first + " now");
      Assert(card(0).Now.Value == "5" && now != null && now.text == "5", "the card's head shows what it holds after its condition: 5");

      // 방금 바뀜 and 포함 in two more conditions' 만약; 개수 and 다른 저장공간 in a →.
      Press(ByName<Pressable>(frame, "Storage " + first + " add rule"));
      Settle();
      Press(DockChip(dock, "Value make-changed"));
      Settle();
      FromFirstEmpty(text, dock, OverlayFunctions.Changed, 0);
      Assert(dock.Vm.Method.Value == DockMethod.Function && dock.Vm.Form.Key.Value == OverlayFunctions.Changed
        && ByName<RectTransform>(dock.MethodRoot, "Changed lamp") != null,
        "방금 바뀜 goes in a condition, its lamp and moments in the dock: " + dock.Vm.Form.Key.Value);
      SaveFrame(camera, texture, canvases, name + "-storage-fn-changed");
      MorphFrames(text, dock, OverlayFunctions.Changed, new[] { 0 }, name, camera, texture, canvases);
      // It comes in empty: what it watches is picked into its slot, and then it is done.
      Press(ForkSlot(dock, 0));
      Press(DockChip(dock, "Value combo"));
      Finish(text);
      Assert(dock.Owner == null && draft()[0].Rules[1].When.StartsWith("changed("), "filled, 방금 바뀜 is the condition: " + draft()[0].Rules[1].When);
      Press(ByName<Pressable>(frame, "Storage " + first + " add rule"));
      Settle();
      Press(DockChip(dock, "Value make-has"));
      Settle();
      FromFirstEmpty(text, dock, OverlayFunctions.Has, 0);
      Assert(dock.Vm.Method.Value == DockMethod.Function && dock.Vm.Form.Key.Value == OverlayFunctions.Has
        && ByName<RectTransform>(dock.MethodRoot, "Holds answer") != null && ByName<RectTransform>(dock.MethodRoot, "List open") != null,
        "포함 shows the list in [ ] and its answer: " + dock.Vm.Form.Key.Value);
      SaveFrame(camera, texture, canvases, name + "-storage-fn-has");
      MorphFrames(text, dock, OverlayFunctions.Has, new[] { 0, 1 }, name, camera, texture, canvases);
      // Left unfilled, Enter is refused and the condition keeps what it had: nothing yet.
      Finish(text);
      Assert(dock.Owner != null && dock.Vm.Alarmed.Value && draft()[0].Rules[2].When.Length == 0,
        "an unfilled 포함 isn't taken: " + draft()[0].Rules[2].When);
      Call(text, "CloseOpen");
      Press(ByName<Pressable>(frame, "Storage storage:" + first + ":value:1"));
      Settle();
      Press(DockChip(dock, "Value make-count"));
      Settle();
      FromFirstEmpty(text, dock, OverlayFunctions.Count, 0);
      Assert(dock.Vm.Method.Value == DockMethod.Function && dock.Vm.Form.Key.Value == OverlayFunctions.Count
        && ByName<TextMeshProUGUI>(dock.MethodRoot, "Count result") != null,
        "개수 shows the list numbered and how many: " + dock.Vm.Form.Key.Value);
      SaveFrame(camera, texture, canvases, name + "-storage-fn-count");
      MorphFrames(text, dock, OverlayFunctions.Count, new[] { 0 }, name, camera, texture, canvases);
      Call(text, "CloseOpen");
      Press(ByName<Pressable>(frame, "Storage storage:" + first + ":value:2"));
      Settle();
      Press(DockChip(dock, "Value make-storage-ref"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Storages && ByName<RectTransform>(dock.MethodRoot, "Storage list") != null,
        "다른 저장공간 lists the other elements' storages: " + dock.Vm.Method.Value);
      SaveFrame(camera, texture, canvases, name + "-storage-fn-ref");
      Finish(text);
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

      // 시각 쓰기 in a text storage's first value.
      Press(add);
      Settle();
      Press(ByName<Pressable>(frame, "Storage types text"));
      Settle();
      Assert(draft().Count == 2 && draft()[1].Type == "text" && dock.Vm.Method.Value == DockMethod.Words, "a text storage opens its words: " + dock.Vm.Method.Value);
      Press(DockChip(dock, "Value make-time-text"));
      Settle();
      FromFirstEmpty(text, dock, OverlayFunctions.TimeText, 0);
      Assert(dock.Vm.Method.Value == DockMethod.Function && dock.Vm.Form.Key.Value == OverlayFunctions.TimeText
        && dock.Vm.Form.Clock.Value.Length == 3 && ByName<TextMeshProUGUI>(dock.MethodRoot, "Time part 0") != null,
        "시각 쓰기 shows the hours, minutes and seconds it writes: " + string.Join(":", dock.Vm.Form.Clock.Value));
      SaveFrame(camera, texture, canvases, name + "-storage-fn-timetext");
      MorphFrames(text, dock, OverlayFunctions.TimeText, new[] { 0 }, name, camera, texture, canvases);
      Call(text, "CloseOpen");

      // The mark lists the types to change to: a text storage becomes a key, starting from a key to press.
      string second = draft()[1].Key;
      Press(ByName<Pressable>(frame, "Storage " + second + " type"));
      Settle();
      Assert(card(1).TypeMenuOpen.Value && ByName<Pressable>(frame, "Storage " + second + " types key") != null, "the mark lists the types");
      SaveFrame(camera, texture, canvases, name + "-storage-change-type");
      Press(ByName<Pressable>(frame, "Storage " + second + " types key"));
      Settle();
      Assert(draft()[1].Type == "key" && draft()[1].Initial.Length == 0, "the storage holds a key now, from a key still to press: " + draft()[1].Initial);
      Press(ByName<Pressable>(frame, "Storage storage:" + second + ":initial"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Key && dock.Vm.KeyShown.Value.Length == 0 && Field<TextFormulas>(text, "_formulas").Editing.TakesKey,
        "a key's first value waits on its key cap: " + dock.Vm.Method.Value);
      ((IInputDockActions)text).Key("K");
      Settle();
      Assert(dock.Vm.KeyShown.Value == "K", "the key pressed shows on the cap: " + dock.Vm.KeyShown.Value);
      SaveFrame(camera, texture, canvases, name + "-storage-key");
      Finish(text);
      Assert(draft()[1].Initial.Contains("K"), "the storage keeps the key: " + draft()[1].Initial);

      // A list storage starts as an empty 리스트, its input method open.
      Press(add);
      Settle();
      Press(ByName<Pressable>(frame, "Storage types list"));
      Settle();
      Assert(draft().Count == 3 && dock.Vm.Method.Value == DockMethod.Function && dock.Vm.Form.Key.Value == OverlayFunctions.Items
        && ByName<RectTransform>(dock.MethodRoot, "List open") != null && ByName<Pressable>(dock.MethodRoot, "Function add") != null,
        "a list storage opens its items in [ ] with a key to add one: " + dock.Vm.Method.Value + " " + dock.Vm.Form.Key.Value);
      SaveFrame(camera, texture, canvases, name + "-storage-fn-items");
      Finish(text);

      // A time storage opens the keypad with its colon.
      Press(add);
      Settle();
      Press(ByName<Pressable>(frame, "Storage types time"));
      Settle();
      Assert(draft().Count == 4 && dock.Vm.Method.Value == DockMethod.Time && DockKey(dock, "Key colon") != null,
        "a time storage opens the keypad with a colon: " + dock.Vm.Method.Value);
      SaveFrame(camera, texture, canvases, name + "-storage-time");
      Finish(text);
      SaveFrame(camera, texture, canvases, name + "-storage-panel");

      // The card's ✕ takes the storage away.
      card(3).Hovered.Value = true;
      Settle();
      Press(ByName<Pressable>(frame, "Storage " + draft()[3].Key + " remove"));
      Settle();
      Assert(draft().Count == 3 && panel.Cards.Value.Length == 3, "the card's ✕ takes its storage away");

      // Cancel throws it all away.
      text.Close(false, true);
      Settle();
      Assert(!text.IsOpen && accuracy.Settings.Storages.Count == storagesBefore, "cancel leaves the element without the storages");
    }
  }
}
