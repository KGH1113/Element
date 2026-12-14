using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.OverlayEditor.KeyViewerEditor;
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
