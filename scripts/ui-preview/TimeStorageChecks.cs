using System.Collections.Generic;
using System.Linq;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Text;
using Element.Presentation.OverlayEditor;
using Element.Presentation.OverlayEditor.Kinds;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.Inspector;
using Element.Presentation.OverlayEditor.Parts.Place;
using Element.Presentation.OverlayEditor.TextEditor;
using ElementUI.Ugui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Editor
{
  // Storages as the player makes them in the panel left of the preview: a
  // type picked for the first value, a condition and its new value, what it
  // holds now; a key registered by pressing it, a time on the keypad with its
  // colon, and 잔상 in the column's Element group. Cancel leaves the element
  // as it was.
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

      // The panel stands left of the preview, its rows like the column's; with none yet, one row adds a storage.
      RectTransform panelRows = ByName<RectTransform>(frame, "Storage rows");
      Pressable add = ByName<Pressable>(frame, "Storage add");
      Assert(panelRows != null && add != null, "the storage panel has its rows and one to add a storage");
      Rect panelRect = ScreenRectOf(panelRows), previewRect = ScreenRectOf(TextPreviewOf(text).Text.rectTransform);
      Assert(panelRect.xMax <= previewRect.xMin && InsideScreen(panelRect),
        "the storage panel stands left of the preview, on the screen: " + panelRect + " / " + previewRect);
      Assert(!dock.Contains(ScreenRectOf((RectTransform)add.transform).center), "the panel keeps clear of the dock");

      // A new storage asks what type its first value is: a key for each type.
      Press(add);
      Settle();
      List<OverlayStorageSettings> made = Field<List<OverlayStorageSettings>>(storages, "_draft");
      Assert(made.Count == 1 && dock.Vm.Method.Value == DockMethod.Kinds,
        "adding a storage opens its first value with a key for each type: " + dock.Vm.Method.Value);
      Pressable[] kinds = dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Where(key => key.name.StartsWith("Kind ")).ToArray();
      Assert(kinds.Length == InputDockViewModel.KindKeys.Length && kinds.All(key => InsideScreen(ScreenRectOf((RectTransform)key.transform))),
        "every type has its key in the dock: " + kinds.Length);
      SaveFrame(camera, texture, canvases, name + "-storage-kinds");

      // A number, typed on the keypad: the storage starts at 0.
      Press(kinds.Single(key => key.name == "Kind make-number"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Keypad, "a number's key opens the keypad: " + dock.Vm.Method.Value);
      Press(DockKey(dock, "Key 0"));
      Finish(text);
      string key = made[0].Key;
      Assert(OverlayVariable.Parse(made[0].Initial).TryNumber(null, out double first, out _) && first == 0,
        "the storage starts at the number typed: " + made[0].Initial);

      // A condition: 만약 true → 5. The storage holds 5 now, and its 지금 row says so.
      Press(ByName<Pressable>(frame, "Storage " + key + " add rule"));
      Settle();
      Assert(made[0].Rules.Count == 1 && dock.Vm.Method.Value == DockMethod.Switch,
        "a condition opens its 만약 with true and false: " + dock.Vm.Method.Value);
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(part => part.name == "Switch true"));
      Finish(text);
      Press(ByName<Pressable>(frame, "Storage storage:" + key + ":value:0"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Keypad, "its new value takes the storage's type, a number: " + dock.Vm.Method.Value);
      Press(DockKey(dock, "Key 5"));
      Finish(text);
      // A frame of the overlay runs the rules; the editor's next frame shows what they left (its Tick reads the
      // mouse, which the batch editor can't, so only the part that follows the storages runs here).
      host.Tick();
      storages.FollowNow(Field<Element.Presentation.Overlay.Values.OverlayValues>(text, "_values"));
      Settle();
      Pressable now = ByName<Pressable>(frame, "Storage " + key + " now");
      string[] shown = now == null ? new string[0] : now.GetComponentsInChildren<TextMeshProUGUI>(false).Select(label => label.text).ToArray();
      Assert(shown.Contains("5"),
        "지금 shows what the storage holds after its condition: 5; shows " + string.Join(" | ", shown)
          + " / rule " + (made[0].Rules.Count > 0 ? made[0].Rules[0].When + " → " + made[0].Rules[0].Value : "none"));
      SaveFrame(camera, texture, canvases, name + "-storage-rule");

      // A key: the next key pressed on the keyboard is the one.
      Press(ByName<Pressable>(frame, "Storage add"));
      Settle();
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(part => part.name == "Kind make-key"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Key && dock.Vm.KeyShown.Value.Length == 0 && Field<TextFormulas>(text, "_formulas").Editing.TakesKey,
        "a key opens its empty key cap, waiting for a key: " + dock.Vm.Method.Value);
      ((IInputDockActions)text).Key("K");
      Settle();
      RectTransform cap = ByName<RectTransform>(dock.MethodRoot, "Key cap");
      Assert(dock.Vm.KeyShown.Value == "K" && cap.GetComponentsInChildren<TextMeshProUGUI>(false).Any(label => label.text == "K"),
        "the key pressed shows on the cap: " + dock.Vm.KeyShown.Value);
      SaveFrame(camera, texture, canvases, name + "-storage-key");
      Finish(text);
      Assert(made.Count == 2 && made[1].Initial.Contains("K"), "the storage keeps the key: " + made[1].Initial);

      // A time: the keypad with its colon.
      Press(ByName<Pressable>(frame, "Storage add"));
      Settle();
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(part => part.name == "Kind make-time"));
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Time, "a time opens the keypad with a colon: " + dock.Vm.Method.Value);
      foreach (string press in new[] { "Key 1", "Key colon", "Key 3", "Key 0" })
        Press(DockKey(dock, press));
      Settle();
      Assert(dock.FormulaText.Contains("1:30"), "the colon types into the time: " + dock.FormulaText);
      SaveFrame(camera, texture, canvases, name + "-storage-time");
      Finish(text);
      Assert(made.Count == 3 && made[2].Initial.Contains("1:30"), "the storage keeps the time: " + made[2].Initial);

      // 잔상: seconds on the keypad, in the column's Element group.
      ElementPlace place = Field<ElementPlace>(text, "_place");
      InspectorPanel inspector = EditorInspector(text);
      Pressable afterimage = ByName<Pressable>(inspector.Root, "Afterimage");
      Assert(afterimage != null && place.AfterimageButton.Chips.Value.Length == 1, "the column has 잔상, holding no time");
      Press(afterimage);
      Settle();
      Assert(dock.Vm.Line.Name == L("잔상", "Afterimage") && dock.Vm.Method.Value == DockMethod.Keypad,
        "잔상 opens in the dock as a number: " + dock.Vm.Line.Name);
      Press(DockKey(dock, "Key 1"));
      Settle();
      Assert(place.Afterimage.Read().TryNumber(null, out double seconds, out _) && seconds == 1
        && dock.ResultText.Contains(L("초", " s")), "the keypad types the seconds: " + dock.ResultText);
      Finish(text);

      // Cancel throws it all away.
      text.Close(false, true);
      Settle();
      Assert(!text.IsOpen && accuracy.Settings.Storages.Count == storagesBefore && accuracy.Settings.AfterimageFormula.Length == 0,
        "cancel leaves the element without the storages and the 잔상");
    }
  }
}
