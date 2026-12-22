using System.Linq;
using Element.Application.ElementNoteMod;
using Element.Application.Settings;
using Element.Configuration;
using Element.Domain.Layout;
using Element.Infrastructure.Storage;
using Element.Presentation.ElementNoteMod;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Text;
using Element.Presentation.OverlayEditor;
using Element.Presentation.OverlayEditor.Canvas;
using Element.Presentation.OverlayEditor.Canvas.Layers;
using Element.Presentation.OverlayEditor.Canvas.Storage;
using Element.Presentation.Settings;
using Element.Presentation.Settings.Window;
using Element.Presentation.Ui.Theme;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

namespace Element.Editor
{
  // The game's language changes while Element is open: every screen that stays is
  // drawn again in the new one, where the player left it.
  public static partial class SettingsPreview
  {
    private static void CheckLanguageChange()
    {
      TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MAPLESTORY_OTF_BOLD SDF.asset");
      CheckSettingsFollowLanguage(font);
      CheckEditorFollowsLanguage(font);
      CheckMoveFollowsLanguage(font);
      RDString.language = SystemLanguage.Korean;
    }

    private static void CheckSettingsFollowLanguage(TMP_FontAsset font)
    {
      RDString.language = SystemLanguage.Korean;
      var settings = new ElementSettings { ReduceUiMotion = true };
      UiTheme.SetHighlight(settings.HighlightColor);
      var panel = new SettingsWindowScreen(settings, font, () => {}, () => true, () => {}, _ => {},
        new SettingsFeatures { Updates = new PreviewUpdates() });
      GameObject root = Field<GameObject>(panel, "_root");
      try
      {
        panel.Open();
        foreach (string page in new[] { "_general", "_effects", "_editorTweaks", "_presetEditor" })
        {
          RDString.language = SystemLanguage.Korean;
          Call(panel, "FollowLook");
          Settle();
          SettingsWindowViewModel model = Field<SettingsWindowViewModel>(panel, "_model");
          if (page == "_presetEditor")
          {
            model.PresetEditor.Edit(null);
            model.PresetEditor.Name = "Draft";
          }
          else
            model.Show((SettingsPageViewModel)typeof(SettingsWindowViewModel).GetField(PageFields[page]).GetValue(model));
          Settle();
          Assert(HasHangul(root), page + " is in Korean before the change");
          RDString.language = SystemLanguage.English;
          Call(panel, "FollowLook");
          Settle();
          SettingsWindowViewModel next = Field<SettingsWindowViewModel>(panel, "_model");
          Assert(next != model && next.Current == (SettingsPageViewModel)typeof(SettingsWindowViewModel).GetField(PageFields[page]).GetValue(next),
            page + " stays open after the language changes");
          if (page == "_presetEditor")
            Assert(next.PresetEditor.Name == "Draft" && next.PresetEditor.IsNew, "the preset being made is kept");
          AssertNoHangul(root, "settings " + page);
          Call(panel, "FollowLook");
          Assert(Field<SettingsWindowViewModel>(panel, "_model") == next, page + " is built once for one change");
        }
      }
      finally
      {
        panel.Dispose();
        Object.DestroyImmediate(root);
      }
    }

    private static void CheckEditorFollowsLanguage(TMP_FontAsset font)
    {
      RDString.language = SystemLanguage.Korean;
      var settings = new ElementSettings { ReduceUiMotion = true };
      SettingsMigrator.Migrate(settings);
      UiTheme.SetHighlight(settings.HighlightColor);
      var host = new OverlayCanvasHost();
      var catalog = new OverlayFontCatalog(_fonts, new PreviewFontPicker(VerdanaFile), Debug.LogWarning,
        (action, exception) => Debug.LogException(exception));
      host.SetFonts(new OverlayFonts(font, font.material, catalog, catalog));
      UseImages(host);
      host.ConfigureLayouts(settings.OverlayLayouts);
      var editor = new OverlayEditorScreen(host, font, _ => {}, settings);
      var eventsRoot = new GameObject("Fixture events", typeof(EventSystem));
      Call(eventsRoot.GetComponent<EventSystem>(), "OnEnable");
      var cameraRoot = new GameObject("Language camera", typeof(Camera));
      var texture = new RenderTexture(Screen.width, Screen.height, 24);
      cameraRoot.GetComponent<Camera>().targetTexture = texture;
      editor.Open();
      GameObject root = Session(editor).Root; root.SetActive(true);
      try
      {
        ICanvasActions canvas = editor;
        void Frame()
        {
          // What Tick does before and after it reads the keyboard, which this project has not.
          Call(editor, "FollowLanguage");
          host.TickLayoutPreview();
          Call(editor, "UpdateFrames");
          Settle();
        }
        Frame();
        canvas.Layers();
        canvas.Storage();
        Select(editor, IndexOf(editor, host.LayoutTargets.OfType<TextOverlayElement>().First(text => text.Id == "fps")));
        Frame();
        LayersPanel layers = Field<LayersPanel>(editor, "_layersPanel");
        StoragePanel storage = Field<StoragePanel>(editor, "_storage");
        Assert(layers.Visible && storage.Visible && HasHangul(Toolbar(editor).Root.gameObject)
          && HasHangul(layers.Root.gameObject) && HasHangul(storage.Root.gameObject), "the editor's panels are in Korean before the change");
        canvas.Color();
        Frame();

        RDString.language = SystemLanguage.English;
        Frame();
        Frame();
        Assert(layers.Visible && storage.Visible, "the order and storage panels stay open after the language changes");
        AssertNoHangul(Toolbar(editor).Root.gameObject, "the toolbar");
        AssertNoHangul(layers.Root.gameObject, "the order panel");
        AssertNoHangul(storage.Root.gameObject, "the storage panel");
        canvas.Color();
        Frame();
        AssertNoHangul(Field<CanvasPopovers>(editor, "_popovers").Color.Root.gameObject, "the highlight color picker");
      }
      finally
      {
        Cleanup(editor, root, eventsRoot, cameraRoot, texture, host);
      }
    }

    private static void CheckMoveFollowsLanguage(TMP_FontAsset font)
    {
      RDString.language = SystemLanguage.Korean;
      var screen = new MoveScreen(new PreviewInstall { Step = ElementNoteModStep.Ask }, font, () => true, "Element (ui-check)", true);
      try
      {
        screen.Open();
        ElementUI.Runtime.Flush();
        MoveViewModel model = screen.Model;
        RDString.language = SystemLanguage.English;
        Call(screen, "FollowLook");
        Settle();
        Assert(screen.Model == model, "the move window keeps its moment");
        AssertNoHangul(screen.Card.gameObject, "the move window");
      }
      finally
      {
        screen.Close();
      }
    }

    private static bool HasHangul(GameObject root) =>
      root.GetComponentsInChildren<TMP_Text>(false).Any(text => IsHangul(text.text));

    private static bool IsHangul(string words) => words != null && words.Any(letter => letter >= '\uac00' && letter <= '\ud7a3');

    private static void AssertNoHangul(GameObject root, string what)
    {
      string[] left = root.GetComponentsInChildren<TMP_Text>(false).Select(text => text.text).Where(IsHangul).ToArray();
      Assert(left.Length == 0, what + " shows no Korean after the change to English: " + string.Join(" | ", left.Take(8)));
    }
  }
}
