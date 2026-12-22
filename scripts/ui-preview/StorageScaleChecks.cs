using System;
using System.Linq;
using Element.Presentation.Localization;
using Element.Application.Settings;
using Element.Configuration;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Infrastructure.Storage;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Text;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor;
using Element.Presentation.OverlayEditor.Canvas;
using Element.Presentation.OverlayEditor.Canvas.Layers;
using Element.Presentation.OverlayEditor.Canvas.Storage;
using Element.Presentation.OverlayEditor.Kinds;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.Storage;
using Element.Presentation.OverlayEditor.ShapeEditor;
using Element.Presentation.Ui.Theme;
using ElementUI.Ugui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Element.Editor
{
  // The storage panel as a player at 1920×1080 sees it: beside the order panel,
  // over the toolbar, its words as big as theirs.
  public static partial class SettingsPreview
  {
    private static void RenderStorageScale(SystemLanguage language, string name)
    {
      RenderNewPlayerStorage(language, name);
      WithStorageEditor(language, false, (editor, host, camera, texture, canvases) =>
        CheckStorageScale(editor, host, camera, texture, canvases, name));
    }

    // What a new player finds in the panel: the storage Element made for the combo's animation,
    // called by what it does in the language shown. A player once saw its Korean name in English.
    private static void RenderNewPlayerStorage(SystemLanguage language, string name) =>
      WithStorageEditor(language, true, (editor, host, camera, texture, canvases) =>
      {
        ((ICanvasActions)editor).Storage();
        Settle();
        StoragePanel storage = Field<StoragePanel>(editor, "_storage");
        string expected = Strings.Storage.WhenChanged(ValueNames.Of(OverlayValueCatalog.Get(OverlayValueId.Combo)));
        TextMeshProUGUI[] words = storage.Root.GetComponentsInChildren<TextMeshProUGUI>(false);
        Assert(host.Storages.Settings.Single().Name == "" && words.Any(text => text.text == expected),
          "the storage made for the combo is called \"" + expected + "\", and no name is saved");
        Assert(language == SystemLanguage.Korean || words.All(text => !text.text.Any(letter => letter >= '가' && letter <= '힣')),
          "no Korean in the English storage panel: " + string.Join(" / ", words.Select(text => text.text)));
        SaveFrame(camera, texture, canvases, name + "-storage-new-player");
      });

    private delegate void StorageCheck(OverlayEditorScreen editor, OverlayCanvasHost host, Camera camera, RenderTexture texture, Canvas[] canvases);

    private static void WithStorageEditor(SystemLanguage language, bool storages, StorageCheck check)
    {
      const int width = 1920, height = 1080;
      RDString.language = language;
      TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MAPLESTORY_OTF_BOLD SDF.asset");
      var settings = new ElementSettings { ReduceUiMotion = true };
      SettingsMigrator.Migrate(settings);
      UiTheme.SetHighlight(settings.HighlightColor);
      var host = new OverlayCanvasHost();
      var catalog = new OverlayFontCatalog(_fonts, new PreviewFontPicker(VerdanaFile), Debug.LogWarning,
        (action, exception) => Debug.LogException(exception));
      host.SetFonts(new OverlayFonts(font, font.material, catalog, catalog));
      UseImages(host);
      host.ConfigureLayouts(settings.OverlayLayouts, storages ? settings.OverlayStorages : null);
      var editor = new OverlayEditorScreen(host, font, _ => {}, settings);
      var eventsRoot = new GameObject("Fixture events", typeof(EventSystem));
      Call(eventsRoot.GetComponent<EventSystem>(), "OnEnable");
      editor.Open();
      GameObject root = Session(editor).Root; root.SetActive(true);
      var cameraRoot = new GameObject("Storage scale camera", typeof(Camera));
      Camera camera = cameraRoot.GetComponent<Camera>();
      camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.04f, .05f, .07f);
      var texture = new RenderTexture(width, height, 24); camera.targetTexture = texture;
      var canvases = new[] { host.Root.GetComponent<Canvas>(), root.GetComponent<Canvas>() };
      Action previous = _refresh;
      _refresh = () =>
      {
        Call(editor, "UpdateFrames");
        Settle();
      };
      try
      {
        editor.Resize(width, height);
        Canvas.ForceUpdateCanvases();
        check(editor, host, camera, texture, canvases);
      }
      finally
      {
        _refresh = previous;
        Cleanup(editor, root, eventsRoot, cameraRoot, texture, host);
      }
    }

    private static void CheckStorageScale(OverlayEditorScreen editor, OverlayCanvasHost host, Camera camera, RenderTexture texture,
      Canvas[] canvases, string name)
    {
      ICanvasActions canvas = editor;
      canvas.Layers();
      canvas.Storage();
      Settle();
      StoragePanel storage = Field<StoragePanel>(editor, "_storage");
      LayersPanel layers = Field<LayersPanel>(editor, "_layersPanel");
      StoragePanelViewModel panel = Field<StoragePanelViewModel>(storage, "_model");
      StorageFormulaEditor field = storage.Editor;
      Transform frame = storage.Root;
      Assert(storage.Visible && layers.Visible, "at 1920×1080 the storage and order panels open side by side");
      void Done()
      {
        field.Close(true);
        canvas.UpdateFrames();
        Settle();
      }
      DockProbe Probe()
      {
        canvas.UpdateFrames();
        Settle();
        return DockOf(field);
      }

      // + lists the types over the empty panel, as a player first sees it.
      int before = panel.Cards.Value.Length;
      Press(ByName<Pressable>(frame, "Storage add"));
      Settle();
      Assert(before == 0 && panel.AddMenuOpen.Value, "+ lists the types over the empty panel at 1080p: " + before);
      SaveFrame(camera, texture, canvases, name + "-storage-types-1080");

      // A number from 0 that turns 5 under a condition, as a player makes one.
      Press(ByName<Pressable>(frame, "Storage types number"));
      Probe();
      Done();
      string key = panel.Cards.Value[before].Key;
      Press(ByName<Pressable>(frame, "Storage " + key + " add rule"));
      DockProbe dock = Probe();
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(part => part.name == "Switch true"));
      Done();
      Press(ByName<Pressable>(frame, "Storage storage:" + key + ";value;0"));
      dock = Probe();
      Press(DockKey(dock, "Key 5"));
      Done();
      Assert(panel.Cards.Value.Length == before + 1 && panel.Cards.Value[before].Rules.Length == 1,
        "a number storage with one condition stands in the panel");

      // Both panels are drawn at the canvas's scale, so the same size of words reads the same on screen.
      Assert(Mathf.Abs(storage.Root.localScale.x - layers.Root.localScale.x) < .001f,
        "the storage and order panels are drawn at one scale: " + storage.Root.localScale.x + " / " + layers.Root.localScale.x);
      TextMeshProUGUI storageTitle = frame.GetComponentsInChildren<TextMeshProUGUI>(false)
        .Single(text => text.text == Strings.Common.Storage);
      TextMeshProUGUI orderTitle = ByName<TextMeshProUGUI>(layers.Root, "Title");
      Assert(orderTitle != null && Mathf.Abs(storageTitle.fontSize - orderTitle.fontSize) < .01f,
        "the storage panel's name is as big as the order panel's: " + storageTitle.fontSize + " / " + orderTitle?.fontSize);
      // Words, not marks: a type's letter on its tile and a condition's number on its round mark are drawn smaller.
      TextMeshProUGUI small = frame.GetComponentsInChildren<TextMeshProUGUI>(false)
        .Where(text => text.text.Length >= 2 && !text.text.All(char.IsDigit))
        .FirstOrDefault(text => text.fontSize < 14);
      Assert(small == null, "the storage panel has no words under 14: " + small?.text + " " + small?.fontSize);
      SaveFrame(camera, texture, canvases, name + "-storage-1080");

      // A color storage picked for a square's fill is that storage, not the highlight color.
      Press(ByName<Pressable>(frame, "Storage add"));
      Settle();
      Press(ByName<Pressable>(frame, "Storage types color"));
      Probe();
      Done();
      string colorKey = panel.Cards.Value.Last().Key;
      Kind<ShapeKind>(editor).Add(OverlayShapeKind.Square);
      ShapeEditorScreen shapes = (ShapeEditorScreen)Kind<ShapeKind>(editor).Editor;
      OverlayShapeSettings working = Field<OverlayShapeSettings>(shapes, "_shape");
      PressBar(shapes, ShapeColorsOf(shapes).FillButton);
      DockProbe fill = DockOf(shapes);
      Assert(fill.Owner == "color" && DockListed(fill, "Value " + colorKey), "the fill lists the color storage among its values");
      Press(DockChip(fill, "Value " + colorKey));
      Settle();
      Call(shapes, "Render");
      Settle();
      OverlayVariable picked = OverlayFormulaText.Compile(working.Fill.Formula);
      Assert(picked != null && picked.Count == 1 && picked[0].Kind == OverlayPieceKind.Value
        && OverlayValueCatalog.Get(picked[0].Value).Key == colorKey,
        "a color storage picked for the fill is kept as that storage: " + working.Fill.Highlight + " / " + working.Fill.Formula);
      SaveFrame(camera, texture, canvases, name + "-storage-fill");

      // A color storage picked in another storage's color: it stays, the color picker doesn't write over it.
      shapes.Close(true, false);
      Settle();
      Press(ByName<Pressable>(frame, "Storage add"));
      Settle();
      Press(ByName<Pressable>(frame, "Storage types color"));
      Probe();
      Done();
      string otherKey = panel.Cards.Value.Last().Key;
      Press(ByName<Pressable>(frame, "Storage storage:" + otherKey + ";initial"));
      dock = Probe();
      Press(DockChip(dock, "Value " + colorKey));
      dock = Probe();
      Assert(dock.Vm.Method.Value != DockMethod.Color, "a picked storage opens no color picker: " + dock.Vm.Method.Value);
      Done();
      OverlayVariable first = OverlayFormulaText.Compile(host.Storages.Settings.Single(item => item.Key == otherKey).Initial);
      Assert(first != null && first.Count == 1 && first[0].Kind == OverlayPieceKind.Value
        && OverlayValueCatalog.Get(first[0].Value).Key == colorKey,
        "a color storage picked for another's first color stays that storage: "
        + host.Storages.Settings.Single(item => item.Key == otherKey).Initial);
    }
  }
}
