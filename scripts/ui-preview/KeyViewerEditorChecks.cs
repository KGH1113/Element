using System.Linq;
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
      var counts = session.Host.ViewerCounts;
      var tab = session.Preferences.KeyViewers.Find(selected.TabId);
      var live = counts.Create(tab, session.Preferences.KeyViewers.Notes);
      live.Press(tab.Keys[0].Binding, 1);
      live.Advance(2);
      Assert(live.Count(0) == 1, "the viewer has a press to reset");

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
        string label = L("발 ", "Foot ") + title;
        Assert(!screen.IsOpen && first.Label == label && selected.Label == label, "both placements show " + label);
        Assert(ByName<Pressable>(ElementBar(editor).Root, "Choose viewer")
          .GetComponentsInChildren<TextMeshProUGUI>().Any(text => text.text == label), "the chip shows " + label);
        Assert(session.History.Version == version, "editing a shared viewer adds no placement step");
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
      CheckChip("Practice");
      Assert(live.Count(0) == 0, "Done clears live counts");
      counts.Release(live);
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
        Click("Viewer Foot");
        Assert(screen.Tab.Limb == KeyViewerLimb.Foot && screen.Stats.Count == 0, "feet get a fresh selection");
        Click("Viewer chooser");
        Click("View foot-2k");
        Assert(screen.Tab.Id == "foot-2k", "a gallery card changes viewer");
        Click("Viewer chooser");
        Click("New viewer");
        gallery = Field<ViewerGalleryPanel>(screen, "_gallery");
        Assert(gallery.Typing && screen.Tab.Limb == KeyViewerLimb.Foot, "new viewer opens for naming");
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
        Object.DestroyImmediate(events);
      }
    }
  }
}
