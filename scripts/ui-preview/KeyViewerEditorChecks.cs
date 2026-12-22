using System.Linq;
using Element.Application.Input;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.Overlay.KeyViewer;
using Element.Presentation.OverlayEditor;
using Element.Presentation.OverlayEditor.KeyViewerEditor;
using Element.Presentation.OverlayEditor.Kinds;
using Element.Presentation.Ui.Theme;
using ElementUI.Ugui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Element.Editor
{
  public static partial class SettingsPreview
  {
    private static void CheckPlacedViewerEditor(OverlayEditorScreen editor, ViewerOverlayElement first,
      ViewerOverlayElement selected, Camera camera, RenderTexture texture, Canvas[] canvases, string name)
    {
      var session = Session(editor);
      var screen = (KeyViewerEditorScreen)Kind<ViewerKind>(editor).ViewerEditor;
      int version = session.History.Version;
      var tab = session.Preferences.KeyViewers.Find(selected.TabId);
      var live = Field<KeyViewerPlay>(selected, "_play");
      Assert(live.NoteCount == 0 && live.Count(0) == 0, "opening placement does not simulate any presses");
      string binding = tab.Keys[0].Binding;
      double now = session.Host.Clock.Now;
      session.Host.Keys.Accept(new OverlayKeyEvent(binding, binding, true, now));
      selected.Tick(-101, now + .05);
      Assert(live.Count(0) == 1 && live.IsDown(0), "a real press reaches the placed viewer in the editor");
      session.Host.Keys.Accept(new OverlayKeyEvent(binding, binding, false, now + .07));
      selected.Tick(-100, now + .1);
      Assert(!live.IsDown(0), "the editor also advances live releases");

      void Click(string button)
      {
        Settle();
        Press(ByName<Pressable>(screen.Frame.Root.transform, button));
        Settle();
      }

      void Rename(string title)
      {
        Frames(() => Call(editor, "UpdateFrames"), 3);
        Assert(ElementBar(editor).Model.Target == selected, "the selected viewer has its toolbar");
        Press(ByName<Pressable>(ElementBar(editor).Root, "Edit viewer"));
        Assert(screen.IsOpen && screen.Tab.Id == "foot-4k", "the toolbar edits the selected foot viewer");
        Click("Viewer chooser");
        Click("More foot-4k");
        Assert(ByName<Pressable>(screen.Frame.Root.transform, "Delete viewer") == null &&
          Shown(ByName<TextMeshProUGUI>(screen.Frame.Root.transform, "Viewer status")),
          "a placed viewer shows its in-use status instead of a delete action");
        SaveFrame(camera, texture, canvases, name + "-viewer-actions-used");
        Click("Clear counts");
        Click("Viewer chooser");
        Click("More foot-4k");
        Click("Rename viewer");
        var gallery = Field<ViewerGalleryPanel>(screen, "_gallery");
        var model = Field<ViewerGalleryViewModel>(gallery, "_model");
        model.Name = title;
        model.End(false);
        screen.Escape();
        Assert(live.Count(0) == 1, "the pending reset waits for Done");
      }

      void CheckChip(string title)
      {
        Frames(() => Call(editor, "UpdateFrames"), 3);
        string label = title;
        Assert(!screen.IsOpen && first.Label == label && selected.Label == label, "both placements show " + label);
        Assert(ByName<Pressable>(ElementBar(editor).Root, "Choose viewer")
          .GetComponentsInChildren<TextMeshProUGUI>().Any(text => text.text == label), "the chip shows " + label);
        Assert(session.History.Version == version, "the editor adds one history step only on Done");
      }

      Rename("Discard");
      Click("Key viewer editor cancel");
      Assert(screen.Frame.Asking, "Cancel asks whether to discard");
      Click("Confirm");
      CheckChip("4K");
      Assert(live.Count(0) == 1, "discard keeps the counts");
      SaveFrame(camera, texture, canvases, name + "-viewer-cancelled");
      Rename("Practice");
      SaveFrame(camera, texture, canvases, name + "-viewer-edit");
      Click("Key viewer editor done");
      version++;
      CheckChip("Practice");
      Call(editor, "Undo");
      version++;
      CheckChip("4K");
      Assert(session.ViewerDraft.Count(tab.Id, tab.Keys[0].Id) == 1, "outer undo restores the pending counts too");
      Call(editor, "Redo");
      version++;
      CheckChip("Practice");
      Assert(live.Count(0) == 1, "viewer Done leaves saved counts untouched until the overlay is saved");
      Press(ByName<Pressable>(ElementBar(editor).Root, "Edit viewer"));
      Assert(screen.CountOf(0) == 0, "a new edit sees the pending reset");
      Click("Key viewer editor cancel");
      Frames(() => Call(editor, "UpdateFrames"), 3);
      Press(ByName<Pressable>(ElementBar(editor).Root, "Edit viewer"));
      Click("Viewer chooser");
      Click("More foot-4k");
      Click("Duplicate viewer");
      string id = screen.Tab.Id;
      var gallery = Field<ViewerGalleryPanel>(screen, "_gallery");
      var model = Field<ViewerGalleryViewModel>(gallery, "_model");
      model.Name = "Solo";
      model.End(false);
      screen.Escape();
      Click("Key viewer editor done");
      Frames(() => Call(editor, "UpdateFrames"), 3);
      Assert(selected.TabId == id && first.TabId == "foot-4k" && selected.Label == "Solo" && first.Label == "Practice",
        "editing a copy replaces this placement only");
      Call(editor, "Undo");
      Frames(() => Call(editor, "UpdateFrames"), 3);
      Assert(selected.TabId == first.TabId && selected.Label == "Practice", "one overlay undo restores the original placement");
      Assert(session.Preferences.KeyViewers.Find(id) == null, "the copy and placement revert together");
      Call(editor, "Redo");
      Assert(selected.TabId == id && selected.Label == "Solo" && session.Preferences.KeyViewers.Find(id) != null,
        "redo brings back the copy before displaying it");
      Call(editor, "Undo");
      Frames(() => Call(editor, "UpdateFrames"), 3);
      SaveFrame(camera, texture, canvases, name + "-viewer-done");
    }

    private static void CheckKeyViewerEditor()
    {
      foreach (SystemLanguage language in new[] { SystemLanguage.Korean, SystemLanguage.English })
      {
        RDString.language = language;
        string prefix = "key-viewer-" + (language == SystemLanguage.Korean ? "ko-" : "en-");
        RenderKeyViewer(1920, 1080, prefix + "1080");
        RenderKeyViewer(760, 720, prefix + "narrow");
      }
    }

    private static void RenderKeyViewer(int width, int height, string name)
    {
      TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MAPLESTORY_OTF_BOLD SDF.asset");
      var settings = new ElementSettings { ReduceUiMotion = true, KeyViewers = KeyViewerFirstRun.Settings() };
      UiTheme.SetHighlight(settings.HighlightColor);
      var events = new GameObject("Viewer events", typeof(EventSystem));
      Call(events.GetComponent<EventSystem>(), "OnEnable");
      var root = new GameObject("Viewer editor fixture", typeof(Canvas));
      var cameraRoot = new GameObject("Viewer camera", typeof(Camera));
      Camera camera = cameraRoot.GetComponent<Camera>();
      camera.orthographic = true;
      camera.clearFlags = CameraClearFlags.SolidColor;
      camera.backgroundColor = new Color(.04f, .05f, .07f);
      var texture = new RenderTexture(width, height, 24);
      camera.targetTexture = texture;
      Canvas canvas = root.GetComponent<Canvas>();
      canvas.renderMode = RenderMode.ScreenSpaceCamera;
      canvas.worldCamera = camera;
      canvas.planeDistance = 1;
      try
      {
        using var screen = new KeyViewerEditorScreen(root.transform, font, settings, _ => {})
          { Viewport = new Vector2Int(width, height) };
        bool? committed = null;
        Assert(screen.Open(KeyViewerFirstRun.HandTab, value => committed = value), "open the hand viewer directly");
        void Click(string button)
        {
          Settle();
          Press(ByName<Pressable>(screen.Frame.Root.transform, button));
          Settle();
        }
        void Frame(string state)
        {
          Settle();
          SaveFrame(camera, texture, width, height, name + "-" + state);
        }
        Frame("empty");
        Click("Viewer chooser");
        Frame("gallery");
        Click("More hand-16k");
        Frame("menu");
        Click("Rename viewer");
        Frame("rename");
        var gallery = Field<ViewerGalleryPanel>(screen, "_gallery");
        var model = Field<ViewerGalleryViewModel>(gallery, "_model");
        model.Name = "Practice";
        model.End(false);
        Assert(screen.Tab.Name == "Practice" && settings.KeyViewers.Tabs[0].Name == "16K", "rename stays in the edit");
        screen.Escape();
        screen.Frame.Cancel();
        Assert(screen.Frame.Asking, "Cancel asks before discarding a renamed viewer");
        Click("Confirm");
        Assert(committed == false && settings.KeyViewers.Tabs[0].Name == "16K", "discard leaves viewers untouched");

        screen.Open(KeyViewerFirstRun.HandTab, value => committed = value);
        screen.Select(new[] { 1, 2, 2, -1 });
        Assert(screen.Keys.Count == 2 && screen.Stats.Count == 0, "select only valid distinct keys");
        screen.Select(stats: new[] { 0 });
        Assert(screen.Keys.Count == 0 && screen.Stats.Count == 1, "stat selection replaces keys");
        screen.Select(new[] { 0, 2 }, new[] { 0 });
        Assert(screen.Keys.Count == 2 && screen.Stats.Count == 1, "one selection spans keys and stats");
        Click("Viewer chooser");
        var list = ByName<UnityEngine.UI.ScrollRect>(screen.Frame.Root.transform, "Viewer list");
        Assert(list.content.rect.height > list.viewport.rect.height, "layouts scroll inside the picker");
        list.verticalNormalizedPosition = 0;
        Frame("gallery-end");
        Click("Choose foot-2k");
        Assert(screen.Tab.Id == "foot-2k", "the chosen row changes the viewer");
        Click("Viewer chooser");
        list = ByName<UnityEngine.UI.ScrollRect>(screen.Frame.Root.transform, "Viewer list");
        Assert(list.content.anchoredPosition.y > 1, "opening the picker reveals the edited foot layout");
        Click("New viewer");
        gallery = Field<ViewerGalleryPanel>(screen, "_gallery");
        Assert(screen.Tab.Limb == KeyViewerLimb.Foot, "a new layout stays with the chosen feet");
        Assert(gallery.Typing && screen.Stats.Count == 0 && screen.Keys.Count == 0, "new viewer opens for naming");
        Assert(screen.Tab.Name == "", "a new viewer saves no words of any language");
        model = Field<ViewerGalleryViewModel>(gallery, "_model");
        model.Name = "Practice";
        model.End(false);
        string extra = screen.Tab.Id;
        Click("More foot-2k");
        Click("Delete viewer");
        Assert(gallery.Asking && settings.KeyViewers.Find("foot-2k") != null, "deletion asks first");
        Click("Confirm");
        Click("Key viewer editor done");
        Assert(committed == true && settings.KeyViewers.Find("foot-2k") == null
          && settings.KeyViewers.Find(extra)?.Name == "Practice", "Done saves changes across viewers");
      }
      finally
      {
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(cameraRoot);
        Object.DestroyImmediate(texture);
        Call(events.GetComponent<EventSystem>(), "OnDisable");
        Object.DestroyImmediate(events);
      }
    }
  }
}
