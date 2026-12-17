using System;
using System.Linq;
using Element.Application.Input;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Images;
using Element.Presentation.OverlayEditor.KeyViewerEditor;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Element.Editor
{
  // The key viewer editor's canvas on the viewer's first-run hand 16K: a key
  // picked, an area being dragged, a row stretched together, guides while a
  // key is dragged, zoomed in, and keys lit while pressed; the pick's one frame
  // and its eight handles at every zoom, small boxes and the area's edges; keys
  // and stat boxes picked together; the navigation card and its overview; and
  // the testing mode. The checks have no mouse, so the canvas is handed a
  // pointer of their own.
  public static partial class SettingsPreview
  {
    private static void CheckKeyViewerCanvas()
    {
      foreach (SystemLanguage language in new[] { SystemLanguage.Korean, SystemLanguage.English })
      {
        RDString.language = language;
        RenderKeyViewerCanvas("key-viewer-canvas-" + (language == SystemLanguage.Korean ? "ko" : "en"));
      }
      CheckKeyViewerHandleGeometry();
    }

    // The handles' geometry alone: where they sit, who hits what, how small frames and the grid's fade behave.
    private static void CheckKeyViewerHandleGeometry()
    {
      Assert(KeyViewerHandles.Cursor(LayoutHandle.Right, 90) == LayoutHandle.Bottom
        && KeyViewerHandles.Cursor(LayoutHandle.Top, -45) == LayoutHandle.TopLeft
        && KeyViewerHandles.Cursor(LayoutHandle.BottomRight, 31) == LayoutHandle.Bottom
        && KeyViewerHandles.Cursor(LayoutHandle.TopLeft, -360) == LayoutHandle.TopLeft,
        "turned handles show the resize direction on screen");
      Rect frame = KeyViewerHandles.Frame(new Rect(100.2f, 50.7f, 200, 120));
      Assert(frame.xMin == Mathf.Round(frame.xMin) && frame.yMax == Mathf.Round(frame.yMax), "the frame sits on whole pixels");
      Assert(frame.xMin < 100.2f && frame.xMax > 300.2f, "the frame is just outside the box");
      int shown = 0;
      for (int i = 0; i < KeyViewerHandles.Count; i++)
      {
        LayoutHandle handle = KeyViewerHandles.At(i);
        if (!KeyViewerHandles.Shown(frame, handle))
          continue;
        shown++;
        Vector2 center = KeyViewerHandles.Center(frame, handle);
        float reach = KeyViewerHandles.Reach(frame);
        Assert(KeyViewerHandles.HitTest(frame, center) == handle, "a handle is hit at its center: " + handle);
        Assert(KeyViewerHandles.HitTest(frame, center + new Vector2(reach - .5f, -(reach - .5f))) == handle, "and anywhere in its square: " + handle);
        Assert(KeyViewerHandles.HitTest(frame, center + new Vector2(reach + 2, 0)) != handle, "but not past it: " + handle);
      }
      Assert(shown == 8, "a big frame has all eight handles, the top left too: " + shown);
      Assert(KeyViewerHandles.HitTest(frame, frame.center) == LayoutHandle.None, "the middle of a box is no handle");

      // A small frame keeps its corners, loses the sides' handles, and keeps a middle that is no handle.
      Rect small = KeyViewerHandles.Frame(new Rect(10, 10, 10, 10));
      Assert(KeyViewerHandles.Shown(small, LayoutHandle.TopLeft) && !KeyViewerHandles.Shown(small, LayoutHandle.Top), "a small frame keeps only its corners");
      Assert(KeyViewerHandles.HitTest(small, KeyViewerHandles.Center(small, LayoutHandle.TopLeft)) == LayoutHandle.TopLeft, "a small frame's top left is hit");
      Assert(KeyViewerHandles.HitTest(small, small.center) == LayoutHandle.None, "a small frame's middle is left to move it");
      Rect smallest = KeyViewerHandles.Frame(new Rect(10, 10, 3, 3));
      Assert(KeyViewerHandles.HitTest(smallest, smallest.center) == LayoutHandle.None
        && KeyViewerHandles.HitTest(smallest, smallest.min) == LayoutHandle.TopLeft,
        "a minimum size key at minimum zoom keeps its center and handle");
      Assert(KeyViewerHandles.Size(small) <= 8 && KeyViewerHandles.Size(small) >= 4, "a small frame's handles stay small");

      // Corner marks of a picked box: outside it, short, and never joined into an outline, even on a tiny box.
      foreach (Rect member in new[] { new Rect(100, 50, 65, 65), new Rect(10, 10, 20, 14), new Rect(10, 10, 8, 8), new Rect(10, 10, 3, 3) })
      {
        Rect[] across = new Rect[4], down = new Rect[4];
        for (int corner = 0; corner < 4; corner++)
        {
          KeyViewerHandles.Mark(member, corner, out across[corner], out down[corner]);
          Assert(!across[corner].Overlaps(member) && !down[corner].Overlaps(member), "a corner mark stays outside its box: " + member.width + " corner " + corner);
          Assert(across[corner].width <= KeyViewerHandles.MaxMarkArm + KeyViewerHandles.MarkGap + KeyViewerHandles.MarkStroke + .01f
            && down[corner].height <= KeyViewerHandles.MaxMarkArm + KeyViewerHandles.MarkGap + KeyViewerHandles.MarkStroke + .01f, "and is short: " + member.width);
        }
        Assert(across[0].xMax < across[1].xMin && across[3].xMax < across[2].xMin, "the marks of two corners along a side never join: " + member.width);
        Assert(down[0].yMax < down[3].yMin && down[1].yMax < down[2].yMin, "nor along an edge: " + member.width);
      }

      // The grid: fine lines fade out as the zoom falls.
      Assert(KeyViewerGridGraphic.FineStrength(2) == 0 && KeyViewerGridGraphic.FineStrength(12) == 1, "fine grid lines fade out when zoomed away");
      Assert(KeyViewerGridGraphic.FineStrength(5) > 0 && KeyViewerGridGraphic.FineStrength(5) < 1, "and are partway between");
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
        RectTransform area = Field<RectTransform>(panel, "_area");

        void PointerArea(Vector2 at, bool held, bool down)
        {
          panel.MouseOverride = at;
          panel.ButtonOverride = button => button == 10 ? down : button == 0 && held;
          clock += 1 / 60d;
          panel.Tick();
        }
        void Pointer(Vector2 world, bool held, bool down) => PointerArea(panel.ToArea(world), held, down);
        void Release(Vector2 world) => Pointer(world, false, false);
        void ReleaseArea(Vector2 at) => PointerArea(at, false, false);
        // A middle-button drag, which pans (also while testing).
        void PanBy(Vector2 by)
        {
          Vector2 grabbedAt = new Vector2(area.rect.width * .5f, area.rect.height * .3f);
          panel.MouseOverride = grabbedAt;
          panel.ButtonOverride = button => button == 12 || button == 2;
          panel.Tick();
          panel.ButtonOverride = button => button == 2;
          panel.MouseOverride = grabbedAt + by;
          panel.Tick();
          panel.ButtonOverride = button => false;
          panel.Tick();
        }
        Vector2 Middle(int key) => new Vector2(tab.Keys[key].X + tab.Keys[key].Width / 2, tab.Keys[key].Y + tab.Keys[key].Height / 2);
        Vector2 StatMiddle(int stat) => new Vector2(tab.Stats[stat].X + tab.Stats[stat].Width / 2, tab.Stats[stat].Y + tab.Stats[stat].Height / 2);
        // The first-run viewer stacks a graph box behind its KPS box: by kind, the KPS is the topmost, what a click reaches.
        int kpsAt = tab.Stats.FindIndex(s => s.Visual?.Kind == KeyViewerVisualKind.Statistic),
          graphAt = tab.Stats.FindIndex(s => s.Visual?.Kind == KeyViewerVisualKind.Graph);
        Assert(graphAt >= 0 && kpsAt > graphAt && Rect.MinMaxRect(tab.Stats[graphAt].X, tab.Stats[graphAt].Y, tab.Stats[graphAt].X + tab.Stats[graphAt].Width, tab.Stats[graphAt].Y + tab.Stats[graphAt].Height)
          .Overlaps(new Rect(tab.Stats[kpsAt].X, tab.Stats[kpsAt].Y, tab.Stats[kpsAt].Width, tab.Stats[kpsAt].Height)), "a graph box lies behind the KPS box: " + graphAt + "/" + kpsAt);
        void Frame(string state)
        {
          panel.Tick();
          Settle();
          SaveFrame(camera, texture, width, height, name + "-" + state);
        }
        void Click(Vector2 world, bool adds = false)
        {
          panel.AddOverride = adds;
          Pointer(world, true, true);
          Release(world);
          panel.AddOverride = false;
        }
        void SelectArea(Vector2 corner, Vector2 opposite)
        {
          Pointer(corner, true, true);
          Pointer(Vector2.Lerp(corner, opposite, .5f), true, false);
          Pointer(opposite, true, false);
          Release(opposite);
        }
        Event KeyEvent(KeyCode code, bool command = false) =>
          new() { type = EventType.KeyDown, keyCode = code, modifiers = command ? EventModifiers.Command | EventModifiers.Control : EventModifiers.None };
        bool Bright(Texture2D image, RectTransform part, float threshold, int most)
        {
          var corners = new Vector3[4];
          part.GetWorldCorners(corners);
          Vector3 low = camera.WorldToScreenPoint(corners[0]), high = camera.WorldToScreenPoint(corners[2]);
          int count = 0;
          for (int y = Mathf.FloorToInt(low.y); y <= Mathf.CeilToInt(high.y); y++)
          for (int x = Mathf.FloorToInt(low.x); x <= Mathf.CeilToInt(high.x); x++)
            if (image.GetPixel(x, y).grayscale > threshold && ++count >= most)
              return true;
          return false;
        }
        Texture2D Capture()
        {
          panel.Tick();
          Settle();
          camera.Render();
          RenderTexture.active = texture;
          var image = new Texture2D(width, height, TextureFormat.RGB24, false);
          image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
          image.Apply();
          RenderTexture.active = null;
          return image;
        }

        // A rotated box is picked by its visible footprint and resized along its own axes.
        {
          var original = tab.Keys[0];
          var sample = original.Clone();
          tab.Keys[0] = sample;
          sample.X -= 10;
          sample.Y -= 102;
          sample.Width = 100;
          sample.Height = 46;
          sample.Rotation = 90;
          screen.Select();
          PointerArea(new Vector2(-50, -50), false, false);
          Vector2 middle = Middle(0);
          Click(middle + new Vector2(38, 0));
          Assert(screen.Keys.Count == 0, "the rotated-away end is now empty space");
          Click(middle + new Vector2(0, 37));
          Assert(screen.Keys.SequenceEqual(new[] { 0 }), "the visible extension of a rotated key is clickable");
          Assert(panel.SelectionFrame(out Rect localFrame), "the rotated key has a frame");
          var turned = KeyViewerBox.Of(sample).Project(panel.ToArea(Vector2.zero), panel.Zoom);
          Assert(KeyViewerHandles.Shown(localFrame, LayoutHandle.Right), "the turned edge has a resize handle");
          Vector2 rotatedHandle = turned.Rotate(KeyViewerHandles.Center(localFrame, LayoutHandle.Right));
          PointerArea(rotatedHandle, true, true);
          PointerArea(rotatedHandle + new Vector2(0, 24 * panel.Zoom), true, false);
          Assert(Mathf.Abs(sample.Width - 124) < .5f && sample.Height == 46 && Mathf.Abs(sample.Y - (original.Y - 90)) < .5f,
            "dragging the turned right edge down grows width, keeping the opposite edge fixed: " + KeyViewerBox.Of(sample).Rect);
          Assert(panel.Escape() && sample.Width == 100 && sample.Y == original.Y - 102, "cancel restores a rotated resize");
          ReleaseArea(rotatedHandle);
          screen.Select();
          SelectArea(middle + new Vector2(-40, 28), middle + new Vector2(0, 44));
          Assert(screen.Keys.SequenceEqual(new[] { 0 }), "drag selection reaches the rotated edge");
          sample.Rotation = 31;
          screen.Select(new[] { 0 });
          Frame("rotated");
          Transform caption = panel.Drawing.Root.Find("Boxes/Key 0/Content");
          var nameGraphic = caption.Find("Label").GetComponent<TextMeshProUGUI>();
          var countGraphic = caption.Find("Count").GetComponent<TextMeshProUGUI>();
          Rect viewport = ViewerPixels(area, camera);
          var shown = SettingsPreview.Capture(camera, texture, null);
          foreach (var text in new[] { nameGraphic, countGraphic })
          {
            text.enabled = false;
            Settle();
            var without = SettingsPreview.Capture(camera, texture, null);
            int changed = Changed(shown, without, width, viewport, out _);
            Assert(changed > 18, "rotated " + text.name + " remains visible: " + changed + " pixels");
            text.enabled = true;
            Settle();
          }
          Click(Middle(2), true);
          Assert(panel.SelectionFrame(out Rect mixedTurn) && mixedTurn.yMin <= panel.ToArea(new Vector2(0, KeyViewerBox.Of(sample).Bounds.Y)).y,
            "a group frame includes the high corner of a rotated key");
          Frame("rotated-group");
          tab.Keys[0] = original;
          screen.Select();
          panel.Tick();
        }

        // ---- A pick of several: nothing tinted, marks outside each picked box only ----
        {
          PointerArea(new Vector2(-50, -50), false, false);
          // Fit opens it a little under 100%; the pixel checks below count on the whole-pixel gaps of 100%, so set it.
          panel.ZoomAt(new Vector2(area.rect.width * .5f, area.rect.height * .5f), 1);
          panel.Tick();
          Assert(Mathf.Abs(panel.Zoom - 1) < .001f, "the pixel checks are made at 100%: " + panel.Zoom);
          Rect SelKey(int index) =>
            new Rect(panel.ToArea(new Vector2(tab.Keys[index].X, tab.Keys[index].Y)), new Vector2(tab.Keys[index].Width, tab.Keys[index].Height) * panel.Zoom);
          Vector2 SelScreen(Vector2 selAt)
          {
            var selCorners = new Vector3[4];
            area.GetWorldCorners(selCorners);
            Vector3 selTop = camera.WorldToScreenPoint(selCorners[1]), selBottom = camera.WorldToScreenPoint(selCorners[3]);
            float selPixels = (selBottom.x - selTop.x) / area.rect.width;
            return new Vector2(selTop.x + selAt.x * selPixels, selTop.y - selAt.y * selPixels);
          }
          // How many whole pixels inside a rect of the area changed between two captures, and how many it holds.
          int SelDiff(Color32[] selBefore, Color32[] selAfter, Rect inArea, out int selHeld)
          {
            Vector2 selOne = SelScreen(inArea.min), selOther = SelScreen(inArea.max);
            int selLeft = Mathf.CeilToInt(Mathf.Min(selOne.x, selOther.x)), selRight = Mathf.FloorToInt(Mathf.Max(selOne.x, selOther.x));
            int selLow = Mathf.CeilToInt(Mathf.Min(selOne.y, selOther.y)), selHigh = Mathf.FloorToInt(Mathf.Max(selOne.y, selOther.y));
            int selChanged = 0;
            selHeld = 0;
            for (int selY = selLow; selY < selHigh; selY++)
            for (int selX = selLeft; selX < selRight; selX++)
            {
              selHeld++;
              Color32 selWas = selBefore[selY * width + selX], selNow = selAfter[selY * width + selX];
              if (Mathf.Max(Mathf.Abs(selWas.r - selNow.r), Mathf.Max(Mathf.Abs(selWas.g - selNow.g), Mathf.Abs(selWas.b - selNow.b))) > 8)
                selChanged++;
            }
            return selChanged;
          }
          Rect SelShrink(Rect selRect, float selBy) => Rect.MinMaxRect(selRect.xMin + selBy, selRect.yMin + selBy, selRect.xMax - selBy, selRect.yMax - selBy);
          Color32[] SelShot()
          {
            Texture2D selImage = Capture();
            Color32[] selPixels = selImage.GetPixels32();
            UnityEngine.Object.DestroyImmediate(selImage);
            return selPixels;
          }
          KeyViewerSelectionGraphic selMarks = Field<KeyViewerSelectionGraphic>(panel, "_selection");

          screen.Select();
          Color32[] pickedNone = SelShot();
          // The first and the third of the row, with the second inside the group but not picked.
          screen.Select(new[] { 0, 2 });
          Color32[] pickedTwo = SelShot();
          Rect firstBox = SelKey(0), middleBox = SelKey(1), thirdBox = SelKey(2);
          Assert(panel.SelectionFrame(out Rect pickGroup) && pickGroup.xMin < firstBox.xMin && pickGroup.xMax > thirdBox.xMax && pickGroup.Contains(middleBox.center), "one frame holds the picked boxes and the one between");
          Assert(selMarks.Visible && selMarks.Marked == 2, "only the two picked boxes carry marks: " + selMarks.Marked);
          foreach (Rect selBox in new[] { firstBox, middleBox, thirdBox })
          {
            int selChanged = SelDiff(pickedNone, pickedTwo, SelShrink(selBox, 7), out int selHeld);
            Assert(selHeld > 400 && selChanged == 0, "no fill or tint inside a box, picked or not: " + selChanged + " of " + selHeld + " pixels changed");
          }
          // Compare the two vertical arms in the same gutter, clear of the shared top frame.
          KeyViewerHandles.Mark(firstBox, 1, out _, out Rect firstMark);
          KeyViewerHandles.Mark(middleBox, 0, out _, out Rect middleMark);
          Assert(firstMark.xMax < middleMark.xMin, "neighboring marks are separated at normal zoom");
          Rect Arm(Rect band, Rect item) => Rect.MinMaxRect(band.xMin - KeyViewerHandles.MarkHalo, item.yMin + 3,
            band.xMax + KeyViewerHandles.MarkHalo, band.yMax);
          Rect firstInk = Arm(firstMark, firstBox);
          Rect middleInk = Arm(middleMark, middleBox);
          Assert(!firstInk.Overlaps(middleInk), "the samples in the common gutter must be independent");
          int firstChanged = SelDiff(pickedNone, pickedTwo, firstInk, out int firstHeld);
          int middleChanged = SelDiff(pickedNone, pickedTwo, middleInk, out int middleHeld);
          Assert(firstHeld >= 3 && firstChanged >= 3, "a picked box has its corner mark: " + firstChanged + " of " + firstHeld);
          Assert(middleHeld >= 3 && middleChanged == 0, "the box between has none: " + middleChanged + " of " + middleHeld);
          Frame("picked-with-gap");

          // One box alone: no marks and no tint either, just the frame and its handles.
          screen.Select(new[] { 0 });
          Color32[] pickedOne = SelShot();
          Assert(selMarks.Visible && selMarks.Marked == 0, "a single pick has no corner marks: " + selMarks.Marked);
          int selLone = SelDiff(pickedNone, pickedOne, SelShrink(firstBox, 7), out int selLoneHeld);
          Assert(selLoneHeld > 400 && selLone == 0, "and no fill inside it: " + selLone + " of " + selLoneHeld);
          screen.Select();
          panel.Tick();
        }

        // A click picks a key; the one frame with its handles shows around it.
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
        Assert(panel.SelectionFrame(out Rect groupFrame), "the group has one frame");
        Frame("group");

        // The four are stretched from the group's right-hand handle together.
        float right = tab.Keys[3].X + tab.Keys[3].Width;
        float oldWidth = tab.Keys[0].Width;
        Vector2 edge = KeyViewerHandles.Center(groupFrame, LayoutHandle.Right);
        PointerArea(edge, true, true);
        PointerArea(edge + new Vector2(60, 0), true, false);
        PointerArea(edge + new Vector2(141, 0), true, false);
        Assert(tab.Keys[0].Width > oldWidth && tab.Keys[3].X + tab.Keys[3].Width > right + 100, "the picked keys stretch together: " + tab.Keys[0].Width);
        Frame("group-resize");
        ReleaseArea(edge + new Vector2(141, 0));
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

        // ---- The frame and its eight handles ----
        panel.Navigation.Fit.onClick.Invoke();
        panel.Tick();
        Click(Middle(5));
        Assert(screen.Keys.Count == 1 && screen.Keys[0] == 5, "a key is picked for its handles");
        Assert(panel.SelectionFrame(out Rect single), "one box has one frame");
        int handles = 0;
        foreach (float zoom in new[] { .3f, 1, 4 })
        {
          panel.ZoomAt(panel.ToArea(Middle(5)), zoom);
          panel.Tick();
          Assert(panel.SelectionFrame(out single), "the frame is there at " + zoom);
          handles = 0;
          for (int i = 0; i < KeyViewerHandles.Count; i++)
          {
            LayoutHandle handle = KeyViewerHandles.At(i);
            if (!KeyViewerHandles.Shown(single, handle))
              continue;
            handles++;
            Assert(KeyViewerHandles.HitTest(single, KeyViewerHandles.Center(single, handle)) == handle, "each handle is hit at its center at " + zoom + ": " + handle);
          }
          Assert(handles >= 4 && (zoom < 1 || handles == 8), "the corners always show, and all eight when the box is big enough: " + handles + " at " + zoom);
          Assert(Mathf.Abs(KeyViewerHandles.Size(single) - Mathf.Clamp(KeyViewerHandles.Size(single), 4, 8)) < .001f, "handles stay between 4 and 8 units at " + zoom);
        }
        panel.ZoomAt(panel.ToArea(Middle(5)), 1);
        panel.Tick();
        Assert(panel.SelectionFrame(out single), "the frame at 100%");
        Assert(KeyViewerHandles.HitTest(single, KeyViewerHandles.Center(single, LayoutHandle.TopLeft)) == LayoutHandle.TopLeft, "the top left handle is where it is drawn");
        Frame("handles");

        // Its top left handle stretches the key up and left and leaves the bottom right where it was.
        KeyViewerKey key = tab.Keys[5];
        float x0 = key.X, y0 = key.Y, w0 = key.Width, h0 = key.Height;
        Vector2 topLeft = KeyViewerHandles.Center(single, LayoutHandle.TopLeft);
        PointerArea(topLeft, true, true);
        PointerArea(topLeft + new Vector2(-12, -9), true, false);
        PointerArea(topLeft + new Vector2(-24, -18), true, false);
        ReleaseArea(topLeft + new Vector2(-24, -18));
        Assert(key.X < x0 && key.Y < y0 && key.Width > w0 && key.Height > h0, "the top left handle of one key stretches it: " + key.X + "," + key.Y + " " + key.Width + "x" + key.Height);
        Assert(Mathf.Abs(key.X + key.Width - (x0 + w0)) <= 1 && Mathf.Abs(key.Y + key.Height - (y0 + h0)) <= 1, "with the far corner held still");

        // The same top left handle of a group.
        SelectArea(new Vector2(tab.Keys[0].X - 20, tab.Keys[0].Y - 20), new Vector2(tab.Keys[3].X + 30, tab.Keys[3].Y + 30));
        Assert(screen.Keys.Count >= 4, "the area picks a group again: " + screen.Keys.Count);
        Assert(KeyViewerLayoutEdit.BoundsOf(tab, screen.Keys, screen.Stats, out LayoutBounds before), "the group has bounds");
        Assert(panel.SelectionFrame(out Rect group), "the group's frame");
        Vector2 groupTopLeft = KeyViewerHandles.Center(group, LayoutHandle.TopLeft);
        PointerArea(groupTopLeft, true, true);
        PointerArea(groupTopLeft + new Vector2(-15, -12), true, false);
        PointerArea(groupTopLeft + new Vector2(-30, -24), true, false);
        ReleaseArea(groupTopLeft + new Vector2(-30, -24));
        KeyViewerLayoutEdit.BoundsOf(tab, screen.Keys, screen.Stats, out LayoutBounds after);
        Assert(after.X < before.X - 10 && after.Y < before.Y - 8 && Mathf.Abs(after.Right - before.Right) <= 1, "the top left handle of a group stretches all of it: " + before.X + " -> " + after.X);

        // At 30% the corners of a small box still take hold.
        Assert(panel.Escape(), "let go of the group");
        panel.ZoomAt(panel.ToArea(Middle(6)), .3f);
        panel.Tick();
        Click(Middle(6));
        Assert(screen.Keys.Count == 1 && screen.Keys[0] == 6, "a key is picked at 30%");
        KeyViewerKey far = tab.Keys[6];
        float farWidth = far.Width, farX = far.X;
        Assert(panel.SelectionFrame(out single), "the frame at 30%");
        Vector2 farTopLeft = KeyViewerHandles.Center(single, LayoutHandle.TopLeft);
        PointerArea(farTopLeft, true, true);
        PointerArea(farTopLeft + new Vector2(-3, 0), true, false);
        PointerArea(farTopLeft + new Vector2(-6, 0), true, false);
        ReleaseArea(farTopLeft + new Vector2(-6, 0));
        Assert(far.X < farX && far.Width > farWidth, "a handle takes hold at 30% too: " + far.X + " from " + farX);

        // A tiny box: the corners work and its middle is left for moving it.
        panel.ZoomAt(panel.ToArea(Middle(7)), 1);
        float sizeWas = tab.Keys[7].Width, heightWas = tab.Keys[7].Height;
        tab.Keys[7].Width = tab.Keys[7].Height = 10;
        panel.Refresh(false);
        screen.Select(new[] { 7 });
        panel.Tick();
        Assert(panel.SelectionFrame(out single), "a tiny box has a frame");
        Assert(!KeyViewerHandles.Shown(single, LayoutHandle.Top) && KeyViewerHandles.Shown(single, LayoutHandle.BottomRight), "which keeps only its corners");
        Assert(KeyViewerHandles.HitTest(single, single.center) == LayoutHandle.None, "and its middle moves it");
        Vector2 tinyMiddle = Middle(7);
        float tinyX = tab.Keys[7].X;
        Pointer(tinyMiddle, true, true);
        Pointer(tinyMiddle + new Vector2(20, 0), true, false);
        Release(tinyMiddle + new Vector2(20, 0));
        Assert(tab.Keys[7].X > tinyX && tab.Keys[7].Width == 10, "a tiny box is moved by its middle, not stretched: " + tab.Keys[7].X);
        tab.Keys[7].Width = sizeWas;
        tab.Keys[7].Height = heightWas;
        panel.Refresh(false);

        // At the area's edge a handle still takes hold, half of it out of sight.
        Click(Middle(5));
        panel.ZoomAt(panel.ToArea(Middle(5)), 1);
        panel.Tick();
        Assert(panel.SelectionFrame(out single), "a frame to bring to the edge");
        PanBy(new Vector2(-single.xMin, -single.yMin));
        Assert(panel.SelectionFrame(out single) && Mathf.Abs(single.xMin) <= 1 && Mathf.Abs(single.yMin) <= 1, "the frame sits in the area's corner: " + single);
        KeyViewerKey edgeKey = tab.Keys[5];
        float edgeX = edgeKey.X, edgeY = edgeKey.Y;
        Vector2 cornerHandle = KeyViewerHandles.Center(single, LayoutHandle.TopLeft);
        // The frame's line sits a pixel outside the area, so the press is on the half of the handle in view.
        Vector2 pressedAt = Vector2.Max(cornerHandle, Vector2.zero);
        PointerArea(pressedAt, true, true);
        PointerArea(pressedAt + new Vector2(-10, -10), true, false);
        ReleaseArea(pressedAt + new Vector2(-10, -10));
        Assert(edgeKey.X < edgeX && edgeKey.Y < edgeY, "the top left handle at the corner of the area takes hold: " + edgeKey.X);
        panel.Navigation.Fit.onClick.Invoke();
        panel.Tick();

        // ---- Keys and stat boxes picked together ----
        Assert(panel.Escape() || screen.Keys.Count == 0, "let go before the mixed pick");
        // The key moved onto the readout by the earlier alignment test is in front.
        Click(StatMiddle(kpsAt));
        Assert(screen.Keys.SequenceEqual(new[] { 9 }) && screen.Stats.Count == 0, "a foreground key wins over both the stat and graph under it");
        dragged.X = start.x - dragged.Width / 2;
        dragged.Y = start.y - dragged.Height / 2;
        panel.Refresh(false);
        panel.Tick();
        Click(Middle(0));
        Click(StatMiddle(kpsAt), true);
        Assert(screen.Keys.SequenceEqual(new[] { 0 }) && screen.Stats.SequenceEqual(new[] { kpsAt }), "a key and the topmost stat box, not the graph behind it, are picked together: " + string.Join(",", screen.Keys) + " / " + string.Join(",", screen.Stats));
        Assert(panel.SelectionFrame(out Rect mixed) && mixed.height > tab.Keys[0].Height * panel.Zoom, "one frame holds both");
        Frame("mixed");
        Click(Middle(0), true);
        Assert(screen.Keys.Count == 0 && screen.Stats.Count == 1, "a click with Cmd/Ctrl or Shift takes a key out, across types");
        Click(Middle(0), true);
        float keyX = tab.Keys[0].X, statX = tab.Stats[kpsAt].X, graphX = tab.Stats[graphAt].X;
        Vector2 grabbed = StatMiddle(kpsAt) + new Vector2(-150, 0);
        Pointer(grabbed, true, true);
        Pointer(grabbed + new Vector2(20, 0), true, false);
        Pointer(grabbed + new Vector2(40, 0), true, false);
        Release(grabbed + new Vector2(40, 0));
        Assert(tab.Keys[0].X > keyX && Mathf.Abs((tab.Keys[0].X - keyX) - (tab.Stats[kpsAt].X - statX)) <= 1 && tab.Stats[graphAt].X == graphX, "dragging moves the key and the KPS box together and leaves the graph behind: " + (tab.Keys[0].X - keyX) + " and " + (tab.Stats[kpsAt].X - statX));
        Assert(screen.Keys.Count == 1 && screen.Stats.Count == 1, "and they stay picked together");
        float keyDragged = tab.Keys[0].X, statDragged = tab.Stats[kpsAt].X;
        panel.Key(KeyEvent(KeyCode.RightArrow));
        Assert(tab.Keys[0].X == keyDragged + 1 && tab.Stats[kpsAt].X == statDragged + 1 && tab.Stats[graphAt].X == graphX, "the arrows move the picked two only");

        // Select all takes every visible key and stat box.
        Assert(panel.Escape(), "let go");
        panel.Key(KeyEvent(KeyCode.A, true));
        int visibleKeys = tab.Keys.Count(k => !k.Hidden), visibleStats = tab.Stats.Count(s => !s.Hidden);
        Assert(screen.Keys.Count == visibleKeys && screen.Stats.Count == visibleStats, "Cmd/Ctrl+A picks every visible key and stat box: " + screen.Keys.Count + "/" + screen.Stats.Count);
        Assert(panel.Escape(), "let go of all");

        // An area over both picks both.
        SelectArea(new Vector2(tab.Keys[0].X - 20, tab.Keys[0].Y - 20), new Vector2(tab.Keys[3].X + 30, tab.Stats[kpsAt].Y + 10));
        Assert(screen.Keys.Count >= 4 && screen.Stats.SequenceEqual(new[] { graphAt, kpsAt }), "an area picks the keys and both stacked boxes it reaches: " + screen.Keys.Count + "/" + string.Join(",", screen.Stats));

        // Copy and paste keep both, the order panel's keys too, and Delete takes both.
        int keysBefore = tab.Keys.Count, statsBefore = tab.Stats.Count, pickedKeys = screen.Keys.Count;
        panel.Key(KeyEvent(KeyCode.C, true));
        panel.Key(KeyEvent(KeyCode.V, true));
        Assert(tab.Keys.Count == keysBefore + pickedKeys && tab.Stats.Count == statsBefore + 2, "paste adds both kinds, both stacked boxes: " + tab.Keys.Count + "/" + tab.Stats.Count);
        Assert(screen.Keys.Count == pickedKeys && screen.Stats.SequenceEqual(new[] { statsBefore, statsBefore + 1 }), "and picks all the copies");
        var frontId = tab.Keys[keysBefore - 1].Id;
        panel.Key(KeyEvent(KeyCode.LeftBracket));
        Assert(tab.Keys.Last().Id == frontId && screen.Keys.Count == pickedKeys && screen.Stats.SequenceEqual(new[] { statsBefore, statsBefore + 1 }), "stepping back in the drawing order keeps both: " + string.Join(",", screen.Keys) + " / " + string.Join(",", screen.Stats));
        panel.Key(KeyEvent(KeyCode.Delete));
        Assert(tab.Keys.Count == keysBefore && tab.Stats.Count == statsBefore && screen.Keys.Count == 0 && screen.Stats.Count == 0, "Delete removes both: " + tab.Keys.Count + "/" + tab.Stats.Count);

        // ---- The navigation card ----
        KeyViewerNavigation card = panel.Navigation;
        ITrackpadViewport trackpad = InputGate.TrackpadViewport;
        Assert(trackpad == panel, "the viewer canvas owns native gestures while it is open");
        Vector2 ToWindow(Vector2 p) => new Vector2((p.x + area.anchoredPosition.x) / screen.Frame.Width,
          1 - (p.y - area.anchoredPosition.y) / screen.Frame.Height);
        var local = new Vector2(area.rect.width * .64f, area.rect.height * .27f);
        Vector2 native = ToWindow(local);
        Assert(trackpad.Accepts(native) && !trackpad.Accepts(ToWindow(card.Card(area.rect.height).center)) &&
          !trackpad.Accepts(new Vector2(.02f,.5f)) && !trackpad.Accepts(new Vector2(.95f,.5f)) &&
          !trackpad.Accepts(new Vector2(.5f,.99f)), "the header, side columns and minimap retain their own gestures");
        panel.ZoomAt(local, 1);
        Vector2 old = panel.Pan;
        trackpad.SuppressWheel();
        trackpad.Scroll(new Vector2(32 / screen.Frame.Width, -46 / screen.Frame.Height));
        Assert(Vector2.Distance(panel.Pan - old, new Vector2(32, 46)) < .001f &&
          Field<int>(panel, "_nativeFrame") == Time.frameCount, "precise pan is in scaled view units and suppresses Unity's duplicate wheel");
        Vector2 fixedPoint = panel.ToWorld(local);
        trackpad.Magnify(.25f, native);
        Assert(Mathf.Abs(panel.Zoom - 1.25f) < .001f && Vector2.Distance(fixedPoint, panel.ToWorld(local)) < .001f,
          "pinch uses the native point including the header and left column");
        trackpad.Magnify(10, native);
        Assert(panel.Zoom == KeyViewerCanvasPanel.MaxZoom, "pinch stays within zoom limits");
        trackpad.Magnify(-.99f, native);
        Assert(panel.Zoom == KeyViewerCanvasPanel.MinZoom, "reverse pinch moves immediately off the limit");
        trackpad.Magnify(float.NaN, native);
        trackpad.Rotate(60);
        Assert(panel.Zoom == KeyViewerCanvasPanel.MinZoom && screen.Keys.Count == 0, "invalid pinch and rotate do not edit a key");
        old = panel.Pan;
        var picker = Field<ViewerGalleryPanel>(screen, "_gallery");
        picker.Show();
        trackpad.Scroll(Vector2.one);
        trackpad.Magnify(.5f, native);
        Assert(!trackpad.Accepts(native) && panel.Pan == old && panel.Zoom == KeyViewerCanvasPanel.MinZoom,
          "an open picker blocks both new gestures and residual momentum");
        picker.Hide();
        Assert(card.ZoomOutIcon != null && card.ZoomOutIcon.Kind == UiIconKind.Minus && card.ZoomOutIcon.gameObject.activeInHierarchy, "the zoom out button has its own minus");
        panel.Navigation.Fit.onClick.Invoke();
        panel.Tick();
        float level = panel.Zoom;
        card.ZoomIn.onClick.Invoke();
        Assert(panel.Zoom > level, "plus zooms in");
        card.ZoomOut.onClick.Invoke();
        card.ZoomOut.onClick.Invoke();
        Assert(panel.Zoom < level, "minus zooms out");
        panel.Tick();
        Assert(card.Percent.GetComponentInChildren<TextMeshProUGUI>().text == Mathf.RoundToInt(panel.Zoom * 100) + "%", "the zoom is read out: " + card.Percent.GetComponentInChildren<TextMeshProUGUI>().text);
        card.Percent.onClick.Invoke();
        Assert(Mathf.Abs(panel.Zoom - 1) < .001f, "the zoom reading sets 100%");
        card.ZoomOut.onClick.Invoke();
        card.Fit.onClick.Invoke();
        panel.Tick();
        Assert(panel.Zoom <= 1 && panel.Zoom >= KeyViewerCanvasPanel.MinZoom, "fit puts the viewer in view");
        Rect viewer = panel.ViewWorld();
        Assert(viewer.width > 0 && viewer.Overlaps(new Rect(tab.Keys[0].X, tab.Keys[0].Y, tab.Keys[0].Width, tab.Keys[0].Height)), "fit shows the keys");

        Texture2D shot = Capture();
        Assert(Bright(shot, card.ZoomOutIcon.rectTransform, .25f, 4), "the minus is drawn");
        Assert(Bright(shot, card.ZoomIn.GetComponentInChildren<UiIcon>().rectTransform, .25f, 4), "the plus is drawn");
        Assert(Bright(shot, card.Fit.GetComponentInChildren<KeyViewerFitGraphic>().rectTransform, .25f, 4), "the fit mark is drawn");
        Assert(Bright(shot, card.Grid.GetComponentInChildren<UiIcon>().rectTransform, .25f, 4), "the grid mark is drawn");
        UnityEngine.Object.DestroyImmediate(shot);

        // The grid's switch turns the grid and the snapping off and on.
        Assert(panel.GridOn && Field<KeyViewerGridGraphic>(panel, "_grid").gameObject.activeSelf, "the grid starts on");
        card.Grid.onClick.Invoke();
        Assert(!panel.GridOn && !Field<KeyViewerGridGraphic>(panel, "_grid").gameObject.activeSelf, "the grid's switch turns it off");
        card.Grid.onClick.Invoke();
        Assert(panel.GridOn, "and on");
        Frame("card");

        // A press on the card is the card's: the pick stays, and nothing behind it moves.
        Click(Middle(2));
        Vector2 inCard = card.Card(area.rect.height).position + new Vector2(2, 2);
        Vector2 panWas = panel.Pan;
        PointerArea(inCard, true, true);
        ReleaseArea(inCard);
        Assert(screen.Keys.Count == 1 && screen.Keys[0] == 2, "a press on the card doesn't let go of the pick");
        Vector2 onButton = card.Card(area.rect.height).position + new Vector2(30, 14);
        PointerArea(onButton, true, true);
        PointerArea(onButton + new Vector2(30, 0), true, false);
        ReleaseArea(onButton + new Vector2(30, 0));
        Assert(screen.Keys.Count == 1 && panel.Pan == panWas, "a drag from the card's controls pans and picks nothing");
        Vector2 beside = card.Card(area.rect.height).position + new Vector2(card.Card(area.rect.height).width + 40, 20);
        PointerArea(beside, true, true);
        ReleaseArea(beside);
        Assert(screen.Keys.Count == 0, "while empty canvas right beside the card lets go of it");

        // The overview: a click centers the view there, a drag pans it, the frame shows the view.
        Rect over = card.OverviewRect(area.rect.height);
        Rect all = new Rect(tab.Keys[0].X, tab.Keys[0].Y, tab.Keys[0].Width, tab.Keys[0].Height);
        foreach (KeyViewerKey each in tab.Keys.Where(k => !k.Hidden))
          all = Rect.MinMaxRect(Mathf.Min(all.xMin, each.X), Mathf.Min(all.yMin, each.Y), Mathf.Max(all.xMax, each.X + each.Width), Mathf.Max(all.yMax, each.Y + each.Height));
        foreach (KeyViewerStat each in tab.Stats.Where(s => !s.Hidden))
          all = Rect.MinMaxRect(Mathf.Min(all.xMin, each.X), Mathf.Min(all.yMin, each.Y), Mathf.Max(all.xMax, each.X + each.Width), Mathf.Max(all.yMax, each.Y + each.Height));
        KeyViewerOverviewMap map = KeyViewerOverviewMap.Fit(all, true, panel.ViewWorld(), card.OverviewSize, 6);
        Assert(map.Valid, "the overview has a map");
        Vector2 click = over.position + new Vector2(over.width * .25f, over.height * .7f);
        Vector2 aimed = map.ToWorld(click - over.position);
        PointerArea(click, true, true);
        ReleaseArea(click);
        Assert(Vector2.Distance(panel.ViewWorld().center, aimed) < 1.5f, "a click on the overview centers the view there: " + panel.ViewWorld().center + " vs " + aimed);
        Assert(screen.Keys.Count == 0, "and picks nothing");
        // A drag follows the hand: the view moves as far as the hand did on the overview.
        KeyViewerOverviewMap now = KeyViewerOverviewMap.Fit(all, true, panel.ViewWorld(), card.OverviewSize, 6);
        float scale = now.ToOverview(new Vector2(1, 0)).x - now.ToOverview(Vector2.zero).x;
        Assert(scale > 0, "the overview has a scale");
        Vector2 grab = over.position + over.size * .5f;
        PointerArea(grab, true, true);
        Vector2 held = panel.ViewWorld().center;
        PointerArea(grab + new Vector2(10, 0), true, false);
        ReleaseArea(grab + new Vector2(10, 0));
        Assert(Mathf.Abs((panel.ViewWorld().center.x - held.x) - 10 / scale) < 2, "dragging on the overview pans the view with the hand: " + (panel.ViewWorld().center.x - held.x) + " for " + 10 / scale);
        panel.Navigation.Fit.onClick.Invoke();
        Frame("overview");

        // Nothing is redrawn while nothing happens.
        PointerArea(new Vector2(area.rect.width * .5f, area.rect.height * .2f), false, false);
        panel.Tick();
        Assert(!Field<bool>(panel, "_dirty"), "an idle canvas draws nothing again");
        PointerArea(new Vector2(area.rect.width * .5f + 5, area.rect.height * .2f + 5), false, false);
        Assert(!Field<bool>(panel, "_dirty"), "and a hand moving over it draws nothing either");

        // ---- Testing ----
        Click(Middle(2));
        Assert(screen.Keys.Count == 1 && panel.SelectionFrame(out _), "a pick before testing");
        int tabIndex = tab.Keys.FindIndex(k => k.Binding == "TAB");
        Assert(tabIndex >= 0, "the first-run viewer has a Tab key");
        KeyViewerPlay editing = panel.Play;
        panel.OnKey(new OverlayKeyEvent("TAB", "TAB", true, clock));
        Assert(panel.Play.Count(tabIndex) == 0 && !panel.Play.IsDown(tabIndex), "keys play nothing while editing");
        panel.Play.Press("TAB", clock - .1);
        panel.SetTesting(true);
        Assert(panel.Testing && panel.Play != editing && panel.Play.Count(tabIndex) == 0, "testing starts a play of its own, from nothing");
        panel.Tick();
        Assert(!panel.SelectionFrame(out _) && !Field<KeyViewerSelectionGraphic>(panel, "_selection").Visible, "no frame or handle while testing");
        Assert(!Field<Image>(panel, "_guideX").gameObject.activeSelf && !Field<Image>(panel, "_guideY").gameObject.activeSelf, "no guides either");
        Assert(screen.Keys.Count == 1, "the pick itself is left alone");
        panel.OnKey(new OverlayKeyEvent("TAB", "TAB", true, clock));
        clock += .05;
        panel.Tick();
        Assert(panel.Play.IsDown(tabIndex), "a key pressed while testing plays the viewer");
        panel.OnKey(new OverlayKeyEvent("TAB", "TAB", false, clock));
        clock += .05;
        panel.Tick();
        Assert(!panel.Play.IsDown(tabIndex) && panel.Play.Now >= clock - .1, "and the play follows the clock");
        Frame("testing");

        float testX = tab.Keys[5].X;
        Click(Middle(5));
        Assert(screen.Keys.Count == 1 && screen.Keys[0] == 2, "a click while testing picks nothing");
        panel.Key(KeyEvent(KeyCode.RightArrow));
        panel.Key(KeyEvent(KeyCode.Delete));
        Assert(tab.Keys[5].X == testX && tab.Keys.Count == keysBefore, "editing keys do nothing while testing");
        Assert(!panel.Escape(), "Esc isn't the canvas's while testing");
        Vector2 testPan = panel.Pan;
        PanBy(new Vector2(30, 10));
        Assert(panel.Pan != testPan, "the view still pans while testing");
        panel.ZoomAt(panel.ToArea(Middle(4)), 1.5f);
        Assert(Mathf.Abs(panel.Zoom - 1.5f) < .001f, "and zooms");

        KeyViewerPlay testing = panel.Play;
        panel.SetTesting(false);
        Assert(!panel.Testing && panel.Play != testing && panel.Play.Count(tabIndex) == 0, "leaving testing starts a clean play again");
        panel.Tick();
        Assert(panel.SelectionFrame(out _), "and the pick's frame is back");
        panel.OnKey(new OverlayKeyEvent("TAB", "TAB", true, clock));
        Assert(!panel.Play.IsDown(tabIndex), "keys play nothing again");

        // How notes rain changes the play.
        KeyViewerPlay rain = panel.Play;
        screen.Notes.Speed += 40;
        panel.Refresh(false);
        Assert(panel.Play != rain, "a change in how the notes rain starts the play again");
        screen.Notes.Speed -= 40;
        panel.Refresh(false);
        panel.Navigation.Fit.onClick.Invoke();
        panel.Escape();

        // Zoomed in around the middle of the keys.
        panel.ZoomAt(panel.ToArea(Middle(4)), 2.5f);
        Assert(Mathf.Abs(panel.Zoom - 2.5f) < .001f, "zoom follows");
        Frame("zoomed");
        panel.ZoomAt(panel.ToArea(Middle(4)), 99);
        Assert(panel.Zoom == KeyViewerCanvasPanel.MaxZoom, "zoom stops at 400%");
        panel.ZoomAt(panel.ToArea(Middle(4)), 1);

        // Keys pressed while testing light up and drop notes.
        panel.SetTesting(true);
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
        panel.SetTesting(false);
        screen.Dispose();
        Assert(InputGate.TrackpadViewport == null, "closing the editor releases native gestures");
      }
      finally
      {
        fonts.Dispose();
        images.Dispose();
        UnityEngine.Object.DestroyImmediate(root);
        UnityEngine.Object.DestroyImmediate(cameraRoot);
        Call(events.GetComponent<EventSystem>(), "OnDisable");
        UnityEngine.Object.DestroyImmediate(events);
        UnityEngine.Object.DestroyImmediate(texture);
      }
    }
  }
}
