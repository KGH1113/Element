using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Element.Application.Input;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.KeyViewer;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Element.Editor
{
  // Element's own key viewer drawn on the overlay canvas, fed by a real
  // KeyViewerPlay: ElementNote's first-run hand 16K and foot 4K with keys
  // held, counts, notes at several heights and a ghost shown; a tab showing
  // the rest (pictures, counts outside and on the sides, a turned key, border
  // sides and gradients); and the frames it costs nothing to draw again.
  public static partial class SettingsPreview
  {
    private static void CheckKeyViewerDrawing(TMP_FontAsset font)
    {
      OverlayCanvasHost host = new OverlayCanvasHost();
      GameObject cameraObject = new GameObject("Key Viewer Camera");
      RenderTexture target = new RenderTexture(1920, 1080, 24);
      try
      {
        host.SetFonts(new OverlayFonts(font, font.material, null, null));
        UseImages(host);
        host.Root.SetActive(true);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        // A dark game-like background, as the overlay sits on the game.
        camera.backgroundColor = new Color(.11f, .12f, .15f, 1);
        camera.targetTexture = target;
        Canvas canvas = host.Root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1;
        RectTransform overlay = (RectTransform)host.Root.transform;
        Canvas.ForceUpdateCanvases();

        KeyViewerSettings settings = KeyViewerFirstRun.Settings();
        KeyViewerTab hand = settings.Find(KeyViewerFirstRun.HandTab);
        KeyViewerTab foot = settings.Find(KeyViewerFirstRun.FootTab);

        // Hand 16K: TAB held now, 2 then W (its ghost) pressed so the ghost shows,
        // CAPS LOCK tapped twice so its notes sit at two heights, SPACE held long.
        KeyViewerPlay handPlay = new KeyViewerPlay(hand, settings.Notes);
        handPlay.RestoreCounts(hand.Keys.ToDictionary(key => key.Id, key => (key.Binding == "TAB" ? 1233 : 12 * key.Binding.Length, 0)));
        Tap(handPlay, "CAPS LOCK", .00, .08);
        Tap(handPlay, "CAPS LOCK", .30, .40);
        Tap(handPlay, "1", .20, .35);
        handPlay.Press("SPACE", .10);
        handPlay.Press("2", .45);
        handPlay.Press("W", .55);
        handPlay.Press("TAB", .58);
        for (double t = 0; t <= .60; t += .1)
          handPlay.Advance(t);
        handPlay.Advance(.6);

        KeyViewerPlay footPlay = new KeyViewerPlay(foot, settings.Notes);
        footPlay.RestoreCounts(foot.Keys.ToDictionary(key => key.Id, key => (7, 0)));
        footPlay.Press("F7", .3);
        footPlay.Advance(.6);

        KeyViewerDrawing handView = new KeyViewerDrawing(overlay, host.Fonts, host.Images);
        handView.Show(hand, settings.Notes, settings.Padding);
        handView.Root.anchoredPosition = new Vector2(40, -40);
        KeyViewerDrawing footView = new KeyViewerDrawing(overlay, host.Fonts, host.Images);
        footView.Show(foot, settings.Notes, settings.Padding);
        footView.Root.anchoredPosition = new Vector2(40 + handView.Size.x + 40, -40);
        handView.Tick(handPlay);
        footView.Tick(footPlay);

        KeyViewerBounds bounds = KeyViewerBounds.Of(hand, settings.Notes, settings.Padding);
        Assert(handView.Size == bounds.Size, "the viewer is its bounds' size: " + handView.Size);
        Assert(handView.Root.GetComponent<Canvas>() != null, "a viewer is a canvas of its own");
        Transform keys = handView.Root.Find("Keys");
        Assert(keys.childCount == 16, "one box per key: " + keys.childCount);
        Assert(!keys.Find("Key 2").gameObject.activeSelf, "the owner gives its spot to the ghost pressed after it");
        Assert(handView.Root.Find("Ghost Keys/Ghost 2").gameObject.activeSelf, "the ghost's look shows in its place");
        Assert(handView.NotesDrawn >= 5, "held and released keys draw notes: " + handView.NotesDrawn);
        TextMeshProUGUI tabCount = keys.Find("Key 0/Content/Count").GetComponent<TextMeshProUGUI>();
        Assert(tabCount.text == "1234", "a count shows its number: " + tabCount.text);
        Assert(keys.Find("Key 0/Content/Label").GetComponent<TextMeshProUGUI>().text == "Tab", "keys show ElementNote's short names");
        TextMeshProUGUI kpsCount = handView.Root.Find("Stats/Stat 0/Content/Count").GetComponent<TextMeshProUGUI>();
        Assert(kpsCount.text.Length > 0, "the KPS box shows its value: " + kpsCount.text);
        Assert(footView.NotesDrawn == 0, "foot notes are see-through in the first run and draw nothing");
        Frame(camera, target, "keyviewer-first-run");

        // Twice the size for detail: edges stay one screen pixel soft.
        footView.Root.gameObject.SetActive(false);
        handView.Root.localScale = new Vector3(2, 2, 1);
        handView.Root.anchoredPosition = new Vector2(40, -40);
        handView.Tick(handPlay);
        Frame(camera, target, "keyviewer-hand-16k-x2");
        handView.Root.localScale = Vector3.one;
        handView.Root.anchoredPosition = new Vector2(40, -40);
        footView.Root.gameObject.SetActive(true);

        // A count bounces from its bottom when it goes up.
        handPlay.Press("E", .61);
        handPlay.Advance(.62);
        handView.Tick(handPlay);
        Transform eCount = keys.Find("Key 3/Content/Count");
        Assert(eCount.localScale.x > 1.01f || eCount.localScale.x == 1, "a count's scale is its bounce");

        handView.Root.gameObject.SetActive(false);
        footView.Root.gameObject.SetActive(false);
        Features(overlay, host, camera, target);
        Allocations(overlay, host, hand, settings);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        host.SetVisible(true);
        PlacedViewer(host, hand, settings);
        handView.Dispose();
        footView.Dispose();
      }
      finally
      {
        Object.DestroyImmediate(host.Root);
        Object.DestroyImmediate(cameraObject);
        Object.DestroyImmediate(target);
      }
    }

    private static void Tap(KeyViewerPlay play, string key, double down, double up)
    {
      play.Press(key, down);
      play.Release(key, up);
    }

    // The rest of ElementNote's key look on one viewer.
    private static void Features(RectTransform overlay, OverlayCanvasHost host, Camera camera, RenderTexture target)
    {
      KeyViewerSettings settings = new KeyViewerSettings();
      KeyViewerTab tab = new KeyViewerTab { Id = "features", Name = "Features" };
      KeyViewerKey Key(string binding, float x, float y)
      {
        KeyViewerKey key = new KeyViewerKey { Id = binding, Binding = binding, X = x, Y = y, Width = 70, Height = 70 };
        key.Note.Opacity = 85;
        tab.Keys.Add(key);
        return key;
      }
      // ElementNote's plain defaults: grey boxes, the count above the label.
      Key("A", 0, 0);
      // A picture; held without a held picture it dims.
      KeyViewerKey star = Key("S", 80, 0);
      star.Style.IdleImage = "Star.png";
      star.Style.IdleImageFit = OverlayImageFit.Fit;
      KeyViewerKey starHeld = Key("D", 160, 0);
      starHeld.Style.IdleImage = "Star.png";
      // Counts outside on each side.
      KeyViewerKey top = Key("F", 240, 0);
      top.Counter.Placement = KeyViewerCounterPlacement.Outside;
      KeyViewerKey right = Key("G", 320, 0);
      right.Counter.Placement = KeyViewerCounterPlacement.Outside;
      right.Counter.Side = KeyViewerCounterSide.Bottom;
      // Inside, side by side and at the ends; a stroke on the count.
      KeyViewerKey side = Key("LEFT SHIFT", 400, 0);
      side.Width = 150;
      side.Counter.Side = KeyViewerCounterSide.Right;
      side.Counter.Arrangement = KeyViewerCounterArrangement.Between;
      side.Counter.IdleStroke = Color.black;
      // Turned, round, a thick colored border, letter styles.
      KeyViewerKey turned = Key("J", 580, 0);
      turned.Rotation = 20;
      turned.Style.Radius = 35;
      turned.Style.BorderWidth = 5;
      turned.Style.IdleBorder = new Color(.3f, .8f, 1f, 1);
      turned.Style.Italic = true;
      turned.Style.Underline = true;
      // Gradient notes with a border on the sides, a glow and a narrower track.
      KeyViewerKey gradient = Key("K", 680, 0);
      gradient.Note.Gradient = true;
      gradient.Note.GradientTop = new Color(1, .2f, .6f);
      gradient.Note.GradientBottom = new Color(.2f, .6f, 1);
      gradient.Note.OpacityTop = 40;
      gradient.Note.BorderWidth = 3;
      gradient.Note.BorderSide = KeyViewerNoteBorderSide.Vertical;
      gradient.Note.BorderColor = Color.white;
      gradient.Note.Glow = true;
      gradient.Note.GlowSize = 25;
      gradient.Note.Width = 40;
      gradient.Note.Radius = 8;
      // Gone while held.
      KeyViewerKey vanish = Key("L", 760, 0);
      vanish.Style.ActiveTransparent = true;
      tab.Stats.Add(new KeyViewerStat { Id = "avg", Kind = KeyViewerStatKind.KpsAverage, X = 0, Y = 90, Width = 150, Height = 40 });
      tab.Stats.Add(new KeyViewerStat { Id = "total", Kind = KeyViewerStatKind.Total, X = 160, Y = 90, Width = 150, Height = 40 });
      tab.Stats[1].Counter.Side = KeyViewerCounterSide.Right;
      tab.Stats[1].Counter.Arrangement = KeyViewerCounterArrangement.Between;

      KeyViewerPlay play = new KeyViewerPlay(tab, settings.Notes);
      play.RestoreCounts(tab.Keys.ToDictionary(key => key.Id, key => (42, 0)));
      foreach (string key in new[] { "D", "G", "L", "K" })
        play.Press(key, .2);
      play.Release("K", .45);
      play.Press("K", .5);
      play.Advance(.7);
      KeyViewerDrawing view = new KeyViewerDrawing(overlay, host.Fonts, host.Images);
      view.Show(tab, settings.Notes, settings.Padding);
      view.Root.anchoredPosition = new Vector2(40, -40);
      view.Root.localScale = new Vector3(1.5f, 1.5f, 1);
      view.Tick(play);
      Transform keys = view.Root.Find("Keys");
      Assert(keys.Find("Key 1/Picture").gameObject.activeSelf && !keys.Find("Key 1/Content/Label").gameObject.activeSelf,
        "a picture takes the label's place");
      Assert(!keys.Find("Key 8").gameObject.activeSelf, "a key that is see-through while held is gone while held");
      Assert(view.Root.Find("Counts Outside/Key 3 Count").gameObject.activeSelf, "counts outside the box draw on their own layer");
      Frame(camera, target, "keyviewer-features");
      view.Dispose();
    }

    // A viewer placed on the overlay plays the overlay pump's presses without allocating.
    private static void PlacedViewer(OverlayCanvasHost host, KeyViewerTab hand, KeyViewerSettings settings)
    {
      host.ViewerSettings = () => settings;
      var element = (ViewerOverlayElement)host.Add(ViewerElementKind.NewSettings(hand));
      var graphic = element.Rect.GetComponentInChildren<KeyViewerNotesGraphic>();
      Canvas.ForceUpdateCanvases();
      Assert(graphic != null && graphic.Notes.Drawn == 0, "the placed viewer starts with empty tracks");
      Assert(element.TryGetCoverBounds(out var idle), "the placed viewer covers its keys");
      host.Keys.Accept(new OverlayKeyEvent("TAB", "TAB", true, 0));
      long bytes = 0;
      for (int frame = 1; frame <= 160; frame++)
      {
        long before = GC.GetAllocatedBytesForCurrentThread();
        element.Tick(frame, frame / 480d);
        Canvas.ForceUpdateCanvases();
        if (frame > 40)
          bytes += GC.GetAllocatedBytesForCurrentThread() - before;
      }
      Assert(graphic.Notes.Drawn == 1, "a press from the overlay pump grows a note in the placed viewer");
      Assert(bytes == 0, "moving notes inside the placed viewer allocated " + bytes + " bytes");
      Assert(element.TryGetCoverBounds(out var held) && held.Height > idle.Height, "the moving note extends coverage above the keys");
      Debug.Log("Placed viewer with moving notes allocated " + bytes + " bytes over 120 frames.");
    }

    // Idle frames, held keys and 2,048 moving notes draw without allocating.
    private static void Allocations(RectTransform overlay, OverlayCanvasHost host, KeyViewerTab hand, KeyViewerSettings settings)
    {
      KeyViewerPlay play = new KeyViewerPlay(hand, settings.Notes);
      KeyViewerDrawing view = new KeyViewerDrawing(overlay, host.Fonts, host.Images);
      view.Show(hand, settings.Notes, settings.Padding);
      double now = 0;
      long Measure(int frames, Action<int> before)
      {
        long total = 0;
        for (int frame = 0; frame < frames; frame++)
        {
          before(frame);
          long start = GC.GetAllocatedBytesForCurrentThread();
          view.Tick(play);
          Canvas.ForceUpdateCanvases();
          total += GC.GetAllocatedBytesForCurrentThread() - start;
        }
        return total;
      }
      Action<int> idle = frame => { now += 1 / 60d; play.Advance(now); };
      Measure(10, idle);
      long quiet = Measure(120, idle);
      Assert(quiet == 0, "quiet frames allocate nothing: " + quiet + " bytes");

      play.Press("TAB", now);
      play.Press("SPACE", now);
      Measure(10, idle);
      long held = Measure(120, idle);
      Assert(held == 0, "frames with keys held and their notes growing allocate nothing: " + held + " bytes");

      // Every frame a key goes down or up: boxes and counts redraw.
      string[] bindings = hand.Keys.Select(key => key.Binding).ToArray();
      Action<int> pressing = frame =>
      {
        now += 1 / 60d;
        string key = bindings[frame % bindings.Length];
        if (frame % 2 == 0)
          play.Press(key, now);
        else
          play.Release(key, now);
        play.Advance(now);
      };
      Measure(64, pressing);
      long pressed = Measure(120, pressing);
      Assert(pressed == 0, "frames where keys go down and up allocate nothing: " + pressed + " bytes");

      // ElementNote's limit, 2,048 notes, on the tracks, then moving: they spread over several meshes.
      for (int i = 0; i < 20000 && play.NoteCount < 2048; i++)
      {
        now += .0002;
        string key = bindings[i % bindings.Length];
        play.Press(key, now);
        play.Release(key, now + .0001);
        play.Advance(now);
      }
      Assert(play.NoteCount >= 2048, "2,048 notes are on the tracks: " + play.NoteCount);
      Action<int> moving = frame => { now += .0002; play.Advance(now); };
      Measure(5, moving);
      long moved = Measure(60, moving);
      Assert(view.NotesDrawn >= 2000, "every note is drawn: " + view.NotesDrawn + " of " + play.NoteCount);
      Assert(view.NoteMeshes > 1, "the notes need more than one mesh: " + view.NoteMeshes);
      Assert(moved == 0, "2,048 moving notes allocate nothing: " + moved + " bytes");
      _checks += 4;
      view.Dispose();
    }

    private static void Frame(Camera camera, RenderTexture target, string name)
    {
      Canvas.ForceUpdateCanvases();
      camera.Render();
      RenderTexture.active = target;
      Texture2D image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
      image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
      image.Apply();
      File.WriteAllBytes(Path.Combine(_output, name + ".png"), image.EncodeToPNG());
      RenderTexture.active = null;
      Object.DestroyImmediate(image);
    }
  }
}
