using System;
using System.Linq;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Images;
using Element.Presentation.OverlayEditor.KeyViewerEditor;
using Element.Presentation.Ui.Theme;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Element.Editor
{
  // The key viewer editor's canvas on ElementNote's first-run hand 16K: a key
  // picked, an area being dragged, a row stretched together, guides while a
  // key is dragged, zoomed in, and keys lit while pressed. The checks have no
  // mouse, so the canvas is handed a pointer of their own.
  public static partial class SettingsPreview
  {
    private static void CheckKeyViewerCanvas()
    {
      foreach (SystemLanguage language in new[] { SystemLanguage.Korean, SystemLanguage.English })
      {
        RDString.language = language;
        RenderKeyViewerCanvas("key-viewer-canvas-" + (language == SystemLanguage.Korean ? "ko" : "en"));
      }
    }

    private static void RenderKeyViewerCanvas(string name)
    {
      const int width = 1920, height = 1080;
      TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MAPLESTORY_OTF_BOLD SDF.asset");
      var settings = new ElementSettings { ReduceUiMotion = true, KeyViewers = KeyViewerFirstRun.Settings() };
      UiTheme.SetHighlight(settings.HighlightColor);
      var events = new GameObject("Canvas events", typeof(EventSystem));
      Call(events.GetComponent<EventSystem>(), "OnEnable");
      var root = new GameObject("Viewer canvas fixture", typeof(Canvas));
      var cameraRoot = new GameObject("Viewer canvas camera", typeof(Camera));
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
      var fonts = new OverlayFonts(font, font.material, null, null);
      var images = new OverlayImages();
      double clock = 0;
      KeyViewerCanvasPanel panel = null;
      try
      {
        using var screen = new KeyViewerEditorScreen(
          root.transform,
          font,
          settings,
          _ => { },
          () => panel = new KeyViewerCanvasPanel(fonts, images, null, () => clock)
        ) { Viewport = new Vector2Int(width, height) };
        Assert(screen.Open(KeyViewerFirstRun.HandTab, _ => { }), "open the hand viewer");
        Assert(panel != null && panel.Drawing != null, "the editor mounts the canvas");
        KeyViewerTab tab = screen.Tab;

        void Pointer(Vector2 world, bool held, bool down)
        {
          panel.MouseOverride = panel.ToArea(world);
          panel.ButtonOverride = button => button == 10 ? down : button == 0 && held;
          clock += 1 / 60d;
          panel.Tick();
        }
        void Release(Vector2 world) => Pointer(world, false, false);
        Vector2 Middle(int key) => new Vector2(tab.Keys[key].X + tab.Keys[key].Width / 2, tab.Keys[key].Y + tab.Keys[key].Height / 2);
        void Frame(string state)
        {
          panel.Tick();
          Settle();
          SaveFrame(camera, texture, width, height, name + "-" + state);
        }

        // A click picks a key; the outline with handles shows around it.
        Pointer(Middle(3), true, true);
        Release(Middle(3));
        Assert(screen.Keys.Count == 1 && screen.Keys[0] == 3, "a click picks the key under it: " + string.Join(",", screen.Keys));
        Frame("selected");

        // An area over empty space picks what it touches.
        Vector2 from = new Vector2(tab.Keys[0].X - 20, tab.Keys[0].Y - 20);
        Vector2 to = new Vector2(tab.Keys[3].X + 30, tab.Keys[3].Y + 30);
        Pointer(from, true, true);
        Pointer(Vector2.Lerp(from, to, .5f), true, false);
        Pointer(to, true, false);
        Assert(screen.Keys.Count == 4 && screen.Keys.SequenceEqual(new[] { 0, 1, 2, 3 }), "the area picks the keys it touches: " + string.Join(",", screen.Keys));
        Frame("marquee");
        Release(to);
        Assert(screen.Keys.Count == 4, "and they stay picked");

        // The four are stretched from the group's right edge together.
        float right = tab.Keys[3].X + tab.Keys[3].Width;
        float middleY = tab.Keys[0].Y + tab.Keys[0].Height / 2;
        float oldWidth = tab.Keys[0].Width;
        Vector2 edge = new Vector2(right, middleY);
        Pointer(edge, true, true);
        Pointer(edge + new Vector2(60, 0), true, false);
        Pointer(edge + new Vector2(141, 0), true, false);
        Assert(tab.Keys[0].Width > oldWidth && tab.Keys[3].X + tab.Keys[3].Width > right + 100, "the picked keys stretch together: " + tab.Keys[0].Width);
        Frame("group-resize");
        Release(edge + new Vector2(141, 0));
        Assert(screen.Tab.Keys[0].Width > oldWidth, "the stretch is an edit");

        // A bottom-row key dragged near a top-row key's left edge lines up, with a guide.
        Pointer(Middle(9), true, true);
        Release(Middle(9));
        Vector2 start = Middle(9);
        float target = tab.Keys[2].X;
        Pointer(start, true, true);
        Pointer(start + new Vector2(10, 40), true, false);
        Pointer(new Vector2(target + 2 + tab.Keys[9].Width / 2, start.y + 82), true, false);
        float guide = Field<float>(panel, "_guideAtX");
        KeyViewerKey dragged = tab.Keys[9];
        Assert(!float.IsNaN(guide), "a guide shows while dragging near another key's edge");
        // Boxes keep whole pixels, so a guide through a half pixel is met within one.
        float nearest = Mathf.Min(Mathf.Abs(dragged.X - guide),
          Mathf.Min(Mathf.Abs(dragged.X + dragged.Width - guide), Mathf.Abs(dragged.X + dragged.Width / 2 - guide)));
        Assert(nearest <= 1, "the dragged key lines up on its guide: " + dragged.X + " guide " + guide);
        Frame("guides");
        Release(start);
        Assert(float.IsNaN(Field<float>(panel, "_guideAtX")), "and goes when the drag ends");

        // Esc lets go; the arrows move by a pixel.
        Assert(panel.Escape() && screen.Keys.Count == 0, "Esc lets go of the pick");
        Assert(!panel.Escape(), "with nothing picked Esc is the screen's");

        // Zoomed in around the middle of the keys.
        panel.ZoomAt(panel.ToArea(Middle(4)), 2.5f);
        Assert(Mathf.Abs(panel.Zoom - 2.5f) < .001f, "zoom follows");
        Frame("zoomed");
        panel.ZoomAt(panel.ToArea(Middle(4)), 99);
        Assert(panel.Zoom == KeyViewerCanvasPanel.MaxZoom, "zoom stops at 400%");
        panel.ZoomAt(panel.ToArea(Middle(4)), 1);

        // Keys pressed while the editor is open light up and drop notes.
        panel.Play.Press("TAB", clock - .5);
        panel.Play.Release("TAB", clock - .3);
        panel.Play.Press("SPACE", clock - .4);
        panel.Play.Press("2", clock - .2);
        panel.ShowPressed(5, true);
        clock += .05;
        panel.Tick();
        Assert(panel.Drawing.NotesDrawn >= 2, "pressed keys drop notes in the editor: " + panel.Drawing.NotesDrawn);
        Frame("pressed");
        panel.ShowPressed(5, false);
      }
      finally
      {
        fonts.Dispose();
        images.Dispose();
        UnityEngine.Object.DestroyImmediate(root);
        UnityEngine.Object.DestroyImmediate(cameraRoot);
        UnityEngine.Object.DestroyImmediate(events);
        UnityEngine.Object.DestroyImmediate(texture);
      }
    }
  }
}
