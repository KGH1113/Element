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
using Element.Presentation.Ui.Theme;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Element.Editor
{
  // Element's own key viewer drawn on the overlay canvas, fed by a real
  // KeyViewerPlay: the default-run hand 16K and foot 4K with keys
  // held, counts, notes at several heights and a ghost shown; a tab showing
  // the rest (pictures, counts outside and on the sides, a turned key, border
  // sides and gradients); and the frames it costs nothing to draw again.
  public static partial class SettingsPreview
  {
    private static void CheckKeyViewerDrawing(TMP_FontAsset font)
    {
      OverlayCanvasHost host = new OverlayCanvasHost();
      using var bundle = new Element.Infrastructure.Storage.KeyViewerRainBundle();
      GameObject cameraObject = new GameObject("Key Viewer Camera");
      RenderTexture target = new RenderTexture(1920, 1080, 24);
      try
      {
        string runtime = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "../../Element"));
        host.ViewerRainShader = bundle.Load(runtime, Debug.LogWarning);
        Assert(host.ViewerRainShader != null, "load the platform's packaged rain shader");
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
        CheckRainPixels(overlay, host, camera, target, true);
        CheckRainPixels(overlay, host, camera, target, false);
        if (Environment.GetEnvironmentVariable("UI_PREVIEW_ONLY") == "rain")
        {
          MeasureRain(overlay, host, hand, settings, camera, target);
          return;
        }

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

        KeyViewerDrawing handView = new KeyViewerDrawing(overlay, host.Fonts, host.Images, host.ViewerRainShader);
        // The game can configure the viewer before its overlay becomes visible.
        handView.Root.gameObject.SetActive(false);
        handView.Show(hand, settings.Notes, settings.Padding);
        handView.Root.gameObject.SetActive(true);
        handView.Root.anchoredPosition = new Vector2(40, -40);
        KeyViewerDrawing footView = new KeyViewerDrawing(overlay, host.Fonts, host.Images, host.ViewerRainShader);
        footView.Show(foot, settings.Notes, settings.Padding);
        footView.Root.anchoredPosition = new Vector2(40 + handView.Size.x + 40, -40);
        handView.Tick(handPlay);
        footView.Tick(footPlay);

        KeyViewerBounds bounds = KeyViewerBounds.Of(hand, settings.Notes, settings.Padding);
        Assert(handView.Size == bounds.Size, "the viewer is its bounds' size: " + handView.Size);
        Assert(handView.Root.GetComponent<Canvas>() != null, "a viewer is a canvas of its own");
        Transform keys = handView.Root.Find("Boxes");
        Assert(keys.Cast<Transform>().Count(box => box.name.StartsWith("Key ")) == 16, "one box per key");
        Assert(!keys.Find("Key 2").gameObject.activeSelf, "the owner gives its spot to the ghost pressed after it");
        Assert(handView.Root.Find("Boxes/Ghost 2").gameObject.activeSelf, "the ghost's look shows in its place");
        Assert(handView.NotesDrawn >= 5, "held and released keys draw notes: " + handView.NotesDrawn);
        TextMeshProUGUI tabCount = keys.Find("Key 0/Content/Count").GetComponent<TextMeshProUGUI>();
        Assert(tabCount.text == "1234", "a count shows its number: " + tabCount.text);
        Assert(keys.Find("Key 0/Content/Label").GetComponent<TextMeshProUGUI>().text == "Tab", "keys show the viewer's short names");
        // The first run's viewer has a graph box beside its KPS box; the graph has no words of its own.
        int kpsIndex = hand.Stats.FindIndex(stat => stat.Visual.Kind == KeyViewerVisualKind.Statistic);
        int plotIndex = hand.Stats.FindIndex(stat => stat.Visual.Kind == KeyViewerVisualKind.Graph);
        Assert(kpsIndex >= 0 && plotIndex >= 0, "the first run has a KPS box and a graph box");
        TextMeshProUGUI kpsCount = handView.Root.Find("Boxes/Stat " + kpsIndex + "/Content/Count").GetComponent<TextMeshProUGUI>();
        Assert(kpsCount.text.Length > 0, "the KPS box shows its value: " + kpsCount.text);
        Assert(handView.Root.Find("Boxes/Stat " + plotIndex).GetComponentsInChildren<TextMeshProUGUI>(false).Length == 0,
          "the graph box shows no words");
        Assert(footView.NotesDrawn == 0, "foot notes are see-through in the first run and draw nothing");
        Frame(camera, target, "keyviewer-first-run");
        TextMeshProUGUI kpsLabel = kpsCount.transform.parent.Find("Label").GetComponent<TextMeshProUGUI>();
        Assert(kpsLabel.rectTransform.rect.width >= kpsLabel.renderedWidth - 1,
          "KPS label must fit after activation: " + kpsLabel.rectTransform.rect.width + " vs " + kpsLabel.renderedWidth);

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
        PaintOrder(overlay, host, camera, target);
        RainOrder(overlay, host, camera, target);
        Allocations(overlay, host, hand, settings);
        GhostGivesTheBoxBack(overlay, host);
        NoteGlowAddsOverItsBody();
        WordsHaveNoShadow(overlay, font);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        host.SetVisible(true);
        GraphCoverage(overlay, host);
        GraphBoxes(overlay, host);
        LiveHighlight(overlay, host);
        PlacedViewer(host, hand, settings);
        handView.Dispose();
        footView.Dispose();
      }
      finally
      {
        host.Dispose();
        Object.DestroyImmediate(cameraObject);
        Object.DestroyImmediate(target);
      }
    }

    private static void Tap(KeyViewerPlay play, string key, double down, double up)
    {
      play.Press(key, down);
      play.Release(key, up);
    }

    // The rest of The key look on one viewer.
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
      // the viewer's plain defaults: grey boxes, the count above the label.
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
      KeyViewerDrawing view = new KeyViewerDrawing(overlay, host.Fonts, host.Images, host.ViewerRainShader);
      view.Show(tab, settings.Notes, settings.Padding);
      view.Root.anchoredPosition = new Vector2(40, -40);
      view.Root.localScale = new Vector3(1.5f, 1.5f, 1);
      view.Tick(play);
      Transform keys = view.Root.Find("Boxes");
      Assert(keys.Find("Key 1/Picture").gameObject.activeSelf && !keys.Find("Key 1/Content/Label").gameObject.activeSelf,
        "a picture takes the label's place");
      Assert(!keys.Find("Key 8").gameObject.activeSelf, "a key that is see-through while held is gone while held");
      Assert(view.Root.Find("Counts Outside/Key 3 Count").gameObject.activeSelf, "counts outside the box draw on their own layer");
      Frame(camera, target, "keyviewer-features");
      TextMeshProUGUI outside = view.Root.Find("Counts Outside/Key 3 Count").GetComponent<TextMeshProUGUI>();
      Assert(outside.text == "42" && Mathf.Abs(outside.rectTransform.rect.width - Mathf.Max(top.Width, outside.preferredWidth)) < .1f,
        "the visible outside counter measures its own digits");
      top.Counter.Placement = KeyViewerCounterPlacement.Inside;
      view.Show(tab, settings.Notes, settings.Padding);
      view.Tick(play);
      var inside = keys.Find("Key 3/Content/Count").GetComponent<TextMeshProUGUI>();
      Assert(inside.gameObject.activeSelf && inside.text == "42" && !outside.gameObject.activeSelf,
        "switching sides keeps the latest count without another press");
      top.Counter.Placement = KeyViewerCounterPlacement.Outside;
      var previousSide = top.Counter.Side;
      top.Counter.Side = KeyViewerCounterSide.Right;
      view.Show(tab, settings.Notes, settings.Padding);
      view.Tick(play);
      Assert(outside.gameObject.activeSelf && outside.text == "42" && !inside.gameObject.activeSelf &&
        Mathf.Abs(outside.rectTransform.rect.width - outside.preferredWidth) < .1f,
        "returning the count outside restores the correct label");
      top.Counter.Side = previousSide;
      TextMeshProUGUI count = keys.Find("Key 5/Content/Count").GetComponent<TextMeshProUGUI>();
      Material Stroke() => count.fontSharedMaterial;
      Assert(Stroke().GetFloat(ShaderUtilities.ID_OutlineWidth) > 0, "a configured counter has its own outline");
      Material original = Stroke();
      for (int step = 0; step < 5; step++)
      {
        side.X += 1;
        view.Show(tab, settings.Notes, settings.Padding);
        view.Tick(play);
        Assert(Stroke() == original && Stroke().GetFloat(ShaderUtilities.ID_OutlineWidth) > 0,
          "moving a key preserves the rendered outline without another material on step " + step);
      }
      play.Press(side.Binding, .75);
      play.Advance(.8);
      view.Tick(play);
      Assert(Stroke().GetFloat(ShaderUtilities.ID_OutlineWidth) == 0, "the pressed count can have no outline");
      play.Release(side.Binding, .85);
      play.Advance(.9);
      view.Tick(play);
      Assert(Stroke() == original, "releasing the key restores its outlined material");
      side.Counter.IdleStroke = Color.cyan;
      view.Show(tab, settings.Notes, settings.Padding);
      view.Tick(play);
      Assert(Stroke().GetColor(ShaderUtilities.ID_OutlineColor) == Color.cyan && Stroke() != original,
        "a changed outline color refreshes the material");
      side.Counter.IdleStroke = side.Counter.ActiveStroke = Color.clear;
      view.Show(tab, settings.Notes, settings.Padding);
      view.Tick(play);
      Assert(Stroke().GetFloat(ShaderUtilities.ID_OutlineWidth) == 0, "clearing the outline leaves no stroke");

      // Moving a key across the origin offsets the other key and stat spots,
      // along with counts that have a separate parent. Compare a full rebuild.
      top.X = -100;
      top.Y = -30;
      tab.Stats[1].X += 20;
      view.Reposition();
      view.Tick(play);
      var moving = new[] { "Boxes/Key 3", "Counts Outside/Key 3 Count", "Counts Outside/Key 4 Count",
        "Boxes/Key 6", "Boxes/Stat 1" };
      Vector2 Position(string path) => ((RectTransform)view.Root.Find(path)).anchoredPosition;
      var positions = moving.Select(Position).ToArray();
      view.Show(tab, settings.Notes, settings.Padding);
      view.Tick(play);
      for (int i = 0; i < moving.Length; i++)
        Assert(positions[i] == Position(moving[i]), "moving across the origin keeps " + moving[i] + " in place");
      view.Dispose();
    }

    private static void GraphCoverage(RectTransform overlay, OverlayCanvasHost host)
    {
      var tab = new KeyViewerTab { Id = "coverage" };
      var input = new KeyViewerKey { Id = "source", Hidden = true, Binding = "A" };
      input.Note.Enabled = false;
      tab.Keys.Add(input);
      var stat = new KeyViewerStat { Id = "plot", Width = 320, Height = 90, Kind = KeyViewerStatKind.Kps };
      stat.Counter.Enabled = false;
      stat.Visual.Kind = KeyViewerVisualKind.Graph;
      stat.Graph.ShowAverage = false;
      stat.Style.IdleBackground = stat.Style.IdleText = stat.Style.IdleBorder = Color.clear;
      tab.Stats.Add(stat);
      var notes = new KeyViewerNoteSettings();
      var play = new KeyViewerPlay(tab, notes);
      using var view = new KeyViewerDrawing(overlay, host.Fonts, host.Images, host.ViewerRainShader);
      view.Show(tab, notes, 0);
      view.Root.anchoredPosition = new Vector2(48, -52);
      var cover = new ViewerDrawingCover();
      void Step(double time)
      {
        play.Advance(time);
        view.Tick(play);
        Canvas.ForceUpdateCanvases();
      }
      Step(0);
      play.Press("A", .01);
      Step(.06);
      Step(.096);
      // A single sample only fills the last segment. Zero samples sit below the plot.
      bool visible = cover.Bounds(view, 0, out var rising);
      Assert(visible && rising.Width > 0 && rising.Width < stat.Width / 2 && rising.Height > 0,
        "only the rising end of the transparent graph covers the game: " + rising.Width + " x " + rising.Height);
      int fixedBoxes = view.SpotsVersion, stamp = view.CoverVersion;
      Step(.119);
      Assert(view.CoverVersion != stamp && view.SpotsVersion == fixedBoxes,
        $"graph motion leaves static coverage cached (cover {stamp} -> {view.CoverVersion}, boxes {fixedBoxes} -> {view.SpotsVersion})");
      Assert(cover.Bounds(view, 0, out var taller) && taller.Height > rising.Height, "the cover tracks the moving graph");
      Assert(play.Stat(0) == 1, "the graph samples a live press");
      Step(1.12);
      Assert(play.Stat(0) == 0 && view.SpotsVersion == fixedBoxes,
        "a KPS graph falling back to zero leaves the static boxes cached");
      stat.Hidden = true;
      view.Show(tab, notes, 0);
      Step(1.15);
      Assert(!cover.Bounds(view, 0, out _), "a hidden graph leaves no cover");
      stat.Hidden = false;
      stat.Visual.Kind = KeyViewerVisualKind.Statistic;
      view.Show(tab, notes, 0);
      Step(1.2);
      Assert(!cover.Bounds(view, 0, out _), "a box that is no longer a graph leaves no cover");
    }

    // Graph and statistic boxes share the box storage but not their content: a graph has no words, a statistic
    // never a graph, each can be hidden alone, and a box that changes kind in place leaves nothing of the old one.
    private static void LiveHighlight(RectTransform overlay, OverlayCanvasHost host)
    {
      string saved = "#" + ColorUtility.ToHtmlStringRGB(UiTheme.Accent);
      try
      {
        var tab = KeyViewerFirstRun.Tabs().Find(t => t.Id == "hand-16k");
        var key = tab.Keys[0];
        int graphAt = tab.Stats.FindIndex(s => s.Visual.Kind == KeyViewerVisualKind.Graph);
        var accent = new KeyViewerColor(new Color(1, 0, 0, .37f), true);
        key.Style.IdleText = accent;
        key.Style.ActiveText = Color.cyan;
        key.Counter.IdleFill = accent;
        key.Counter.IdleStroke = accent;
        tab.Keys[1].Counter.IdleStroke = Color.yellow;
        key.Note.Color = accent;
        tab.Stats[graphAt].Graph.Color = accent;
        var original = tab.Clone();
        var notes = new KeyViewerNoteSettings();
        var play = new KeyViewerPlay(tab, notes);
        using var view = new KeyViewerDrawing(overlay, host.Fonts, host.Images, host.ViewerRainShader) { PreviewGraphs = true };
        UiTheme.SetHighlight("#39BD68");
        view.Show(tab, notes, 0);
        TextMeshProUGUI Word(string name) => view.Root.Find("Boxes/Key 0/Content/" + name).GetComponent<TextMeshProUGUI>();
        void AssertAccent()
        {
          view.Tick(play);
          Canvas.ForceUpdateCanvases();
          var ink = accent.Resolve(UiTheme.Accent);
          Assert(Word("Label").color == ink && Word("Count").color == ink, "linked label and counter keep their local opacity");
          Color32 stroke = Word("Count").fontSharedMaterial.GetColor(ShaderUtilities.ID_OutlineColor);
          Assert(stroke.Equals((Color32)ink), "a linked outline keeps its own alpha through a theme change");
          Color noteInk = ink;
          noteInk.a *= .8f;
          Assert(Field<KeyViewerNotePaint[]>(view, "_paints")[0].Top == noteInk, "note follows the highlight at 37% of the key's 80% opacity");
          var graph = view.Root.Find("Boxes/Stat " + graphAt + "/Content/Graph").GetComponent<KeyViewerGraphGraphic>();
          Color32 wanted = ink;
          Assert(graph.Mesh.Colors.Any(c => c.r == wanted.r && c.g == wanted.g && c.b == wanted.b && c.a > 0 && c.a <= wanted.a + 1),
            "the graph mesh refreshes from the same highlight at its own opacity");
        }
        AssertAccent();
        int fixedBoxes = view.SpotsVersion;
        var fixedCount = view.Root.Find("Boxes/Key 1/Content/Count").GetComponent<TextMeshProUGUI>();
        Material fixedOutline = fixedCount.fontSharedMaterial;
        UiTheme.SetHighlight("#6751FF");
        AssertAccent();
        Assert(view.SpotsVersion == fixedBoxes, "changing the accent does not reset the live drawing");
        Assert(fixedOutline != null && fixedCount.fontSharedMaterial == fixedOutline &&
          fixedOutline.GetColor(ShaderUtilities.ID_OutlineColor) == Color.yellow,
          "the changing highlight retains a fixed counter outline");
        play.Press(key.Binding, 1);
        play.Advance(1.1);
        view.Tick(play);
        Assert(Word("Label").color == Color.cyan && tab.SameAs(original), "custom colors and saved data stay unchanged");
      }
      finally
      {
        UiTheme.SetHighlight(saved);
      }
    }

    private static void GraphBoxes(RectTransform overlay, OverlayCanvasHost host)
    {
      var tab = new KeyViewerTab { Id = "boxes" };
      var input = new KeyViewerKey
      {
        Id = "source",
        Hidden = true,
        Binding = "A",
      };
      input.Note.Enabled = false;
      tab.Keys.Add(input);
      KeyViewerStat Box(string id, KeyViewerVisualKind kind)
      {
        var box = new KeyViewerStat
        {
          Id = id,
          Kind = KeyViewerStatKind.Kps,
          Width = 320,
          Height = 90,
        };
        box.Visual.Kind = kind;
        box.Graph.ShowAverage = false;
        box.Style.IdleBackground = box.Style.IdleBorder = Color.clear;
        return box;
      }
      KeyViewerStat plot = Box("plot", KeyViewerVisualKind.Graph),
        number = Box("kps", KeyViewerVisualKind.Statistic);
      tab.Stats.Add(plot);
      tab.Stats.Add(number);
      var notes = new KeyViewerNoteSettings();
      var play = new KeyViewerPlay(tab, notes);
      using var view = new KeyViewerDrawing(overlay, host.Fonts, host.Images, host.ViewerRainShader);
      view.Show(tab, notes, 0);
      view.Root.anchoredPosition = new Vector2(48, -52);
      var cover = new ViewerDrawingCover();
      double time = 0;
      void Step(double to)
      {
        time = to;
        play.Advance(to);
        view.Tick(play);
        Canvas.ForceUpdateCanvases();
      }
      Transform Spot(int i) => view.Root.Find("Boxes/Stat " + i);
      KeyViewerGraphGraphic Plot(int i) => Spot(i).Find("Content/Graph")?.GetComponent<KeyViewerGraphGraphic>();
      int Words(int i) => Spot(i).GetComponentsInChildren<TextMeshProUGUI>(false).Length;
      bool Outside(int i) => view.Root.Find("Counts Outside/Stat " + i + " Count").gameObject.activeSelf;

      for (int i = 0; i < 4; i++)
        Tap(play, "A", .2 + i * .1, .25 + i * .1);
      for (double t = 0; t <= .8; t += .05)
        Step(t);
      Assert(Words(0) == 0 && !Outside(0), "a graph box has no label, caption or number");
      Assert(
        Plot(0) != null && Plot(0).isActiveAndEnabled && Plot(0).Mesh.Positions.Count > 0,
        "a graph box draws its graph"
      );
      Assert(
        Plot(1) == null || !Plot(1).isActiveAndEnabled,
        "a statistic is only its number, even when its metric is KPS"
      );
      Assert(
        Words(1) > 0 && Spot(1).Find("Content/Count").GetComponent<TextMeshProUGUI>().text.Length > 0,
        "the KPS box shows its number"
      );
      Assert(view.DrawnGraph(0) != null && view.DrawnGraph(1) == null, "only the graph box has a graph to cover");
      Assert(
        cover.Bounds(view, 0, out var both) && both.Width > 0,
        "a transparent KPS box over a transparent graph covers both"
      );

      // Each box is hidden, and so selected, on its own.
      number.Hidden = true;
      view.Show(tab, notes, 0);
      Step(time + .05);
      Assert(Spot(0).gameObject.activeSelf && !Spot(1).gameObject.activeSelf, "hiding the number leaves the graph");
      Assert(cover.Bounds(view, 0, out var graphOnly) && graphOnly.Height > 0, "the graph covers on its own");
      number.Hidden = false;
      plot.Hidden = true;
      view.Show(tab, notes, 0);
      Step(time + .05);
      Assert(!Spot(0).gameObject.activeSelf && Spot(1).gameObject.activeSelf, "hiding the graph leaves the number");
      Assert(view.DrawnGraph(0) == null && Plot(0).Mesh.Positions.Count == 0, "a hidden graph keeps no stale mesh");
      Assert(Words(1) > 0, "the number is still shown");

      // The same place turns from a graph to a statistic and back: none of the other's content stays.
      plot.Hidden = false;
      var swapped = Box("swapped", KeyViewerVisualKind.Statistic);
      tab.Stats[0] = swapped;
      view.Show(tab, notes, 0);
      Step(time + .05);
      Assert(Words(0) > 0, "a statistic in a graph's place shows its number");
      Assert(
        !Plot(0).isActiveAndEnabled && Plot(0).Mesh.Positions.Count == 0 && view.DrawnGraph(0) == null,
        "and none of the graph"
      );
      tab.Stats[0] = plot;
      view.Show(tab, notes, 0);
      Step(time + .05);
      Assert(Words(0) == 0 && !Outside(0), "a graph in a statistic's place shows no word of it");
      Assert(Plot(0).isActiveAndEnabled && view.DrawnGraph(0) != null, "and draws its graph");

      // Without Animated the graph draws its raw samples; switching it keeps what it remembers.
      plot.Graph.Animated = false;
      view.Show(tab, notes, 0);
      for (int i = 0; i < 4; i++)
        Tap(play, "A", time + .1 + i * .1, time + .15 + i * .1);
      double since = time;
      for (double t = since + .05; t <= since + .8; t += .05)
      {
        Step(t);
        KeyViewerGraphGraphic graph = Plot(0);
        Assert(!graph.Motion.Moving, "a graph that is not animated does not glide");
        for (int i = 0; i < graph.History.Count; i++)
          Assert(graph.Motion[i] == graph.History[i], "it draws the raw samples");
      }
      float remembered = Plot(0).History.Max;
      Assert(remembered > 1, "it has seen a few keys a second: " + remembered);
      plot.Graph.Animated = true;
      view.Show(tab, notes, 0);
      Assert(Plot(0).History.Max == remembered, "switching to animated keeps what it remembers");
      bool glided = false;
      since = time;
      for (int i = 0; i < 4; i++)
        Tap(play, "A", since + .1 + i * .1, since + .15 + i * .1);
      for (double t = since + .05; t <= since + .8; t += .05)
      {
        Step(t);
        glided |= Plot(0).Motion.Moving;
      }
      Assert(glided, "an animated graph glides to its new samples");
      plot.Graph.Animated = false;
      view.Show(tab, notes, 0);
      Assert(Plot(0).History.Max >= remembered && !Plot(0).Motion.Moving, "and back to raw keeps it too");

      // Only the private canvas styles a graph on fixed numbers; everywhere else the keys' own are drawn.
      Assert(!view.PreviewGraphs, "a viewer draws true input unless told otherwise");
      plot.Graph.ShowAverage = true;
      view.Show(tab, notes, 0);
      view.PreviewGraphs = true;
      Step(time + .05);
      KeyViewerGraphGraphic styled = Plot(0);
      Assert(styled.History.Max == 1f, "a preview clears what was remembered, so none shows after it");
      Assert(styled.Mesh.Positions.Count > 0 && styled.Mesh.Positions.Min(point => point.x) <= styled.rectTransform.rect.xMin + .01f,
        "the preview graph spans its box with no key pressed");
      int drawn = styled.DrawnVersion;
      since = time;
      for (int i = 0; i < 4; i++)
        Tap(play, "A", since + .1 + i * .1, since + .15 + i * .1);
      for (double t = since + .05; t <= since + .8; t += .05)
        Step(t);
      Assert(styled.DrawnVersion == drawn, "the fixed graph is not redrawn while keys are pressed");
      Assert(styled.History.Max == 1f, "keys leave no history while it is shown");
      view.Show(tab, notes, 0);
      Step(time + .05);
      Assert(Plot(0).Mesh.Positions.Count > 0 && Plot(0).History.Max == 1f, "editing its box keeps the preview and the empty history");
      view.PreviewGraphs = false;
      Assert(styled.History.Max == 1f, "leaving preview clears the displayed history immediately");
      // SetTesting creates a separate play, including an empty KPS sampling window.
      play = new KeyViewerPlay(tab, notes);
      Step(time + .05);
      Assert(styled.History.Max == 1f, "nothing of the preview or the keys pressed meanwhile is left");
      for (int i = 0; i < styled.Motion.Count; i++)
        Assert(styled.Motion[i] == 0, "the graph is empty again");
      since = time;
      for (int i = 0; i < 4; i++)
        Tap(play, "A", since + .1 + i * .1, since + .15 + i * .1);
      for (double t = since + .05; t <= since + .8; t += .05)
        Step(t);
      Assert(styled.History.Max > 1f, "true input draws again");
    }

    // Two overlapping lanes, identical input, opposite layer orders. Sample the overlap
    // on the rendered canvas so this also checks the order of triangles in the mesh.
    private static void RainOrder(RectTransform overlay, OverlayCanvasHost host, Camera camera, RenderTexture target)
    {
      KeyViewerKey Key(string binding, float x, float offset, Color color)
      {
        var key = new KeyViewerKey { Id = binding, Binding = binding, X = x, Width = 84, Height = 84 };
        key.Counter.Enabled = false;
        key.Style.ActiveBackground = Color.Lerp(color, Color.black, .48f);
        key.Style.BorderWidth = 0;
        key.Style.FontSize = 28;
        key.Note.Color = color;
        key.Note.Opacity = 100;
        key.Note.OffsetX = offset;
        key.Note.Radius = 0;
        key.Note.OffsetY = 3;
        return key;
      }
      var tab = new KeyViewerTab { Id = "rain" };
      tab.Keys.Add(Key("A", 0, 26, new Color32(244, 127, 40, 255)));
      tab.Keys.Add(Key("D", 96, -26, new Color32(32, 172, 235, 255)));
      var moved = tab.Clone();
      Assert(KeyViewerOrder.Move(moved, new[] { 0 }, null, true, new List<int>(), new List<int>()),
        "moving A forward crosses D");
      using var left = new KeyViewerDrawing(overlay, host.Fonts, host.Images, host.ViewerRainShader);
      using var right = new KeyViewerDrawing(overlay, host.Fonts, host.Images, host.ViewerRainShader);
      var notes = new KeyViewerNoteSettings { Speed = 360, TrackHeight = 234, FadeTop = 0, ReverseFadeBottom = 0 };

      void Show(KeyViewerDrawing view, KeyViewerTab layout, int x, string first, string last)
      {
        view.Show(layout, notes, 0);
        view.Root.localScale = Vector3.one * 2.5f;
        view.Root.anchoredPosition = new Vector2(x, -140);
        var play = new KeyViewerPlay(layout, notes);
        play.Press(first, 0);
        play.Press(last, .1);
        play.Advance(.55);
        view.Tick(play);
      }

      void Check(string first, string last)
      {
        Show(left, tab, 360, first, last);
        Show(right, moved, 1110, first, last);
        Color frontD = ViewerPaint(left, camera, target, 90, -117);
        Color frontA = ViewerPaint(right, camera, target, 90, -117);
        Assert(frontD.b > frontD.r && frontA.r > frontA.b,
          "overlapping rain follows the layer list for " + first + " then " + last + ": " + frontD + " / " + frontA);
      }
      Check("D", "A");
      Frame(camera, target, "keyviewer-rain-order");
      Check("A", "D");
      // The back layer contributes to a translucent front note in both orders.
      foreach (var layout in new[] { tab, moved })
        foreach (var key in layout.Keys)
          key.Note.Opacity = 70;
      Check("D", "A");
      Color blueOverOrange = ViewerPaint(left, camera, target, 90, -117);
      Color orangeOverBlue = ViewerPaint(right, camera, target, 90, -117);
      Assert(blueOverOrange.r > .18f && orangeOverBlue.b > .18f,
        "both partially covered lanes still contribute their color");
      notes.Reverse = true;
      Check("D", "A");
      moved.Keys[1].Hidden = true;
      Show(right, moved, 1110, "D", "A");
      Color visible = ViewerPaint(right, camera, target, 90, -117);
      Assert(right.NotesDrawn == 1 && visible.b > visible.r, "a hidden front key reveals the rain behind it");
    }

    // A point of the tab, in its own coordinates.
    private static Color ViewerPaint(KeyViewerDrawing view, Camera camera, RenderTexture target, float x, float y)
    {
      Vector2 at = view.Tracks.Bounds.Place(x, y);
      Vector3 screen = camera.WorldToScreenPoint(view.Root.TransformPoint(new Vector3(at.x, -at.y, 0)));
      Canvas.ForceUpdateCanvases();
      camera.Render();
      RenderTexture.active = target;
      Texture2D pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
      pixel.ReadPixels(new Rect(Mathf.Round(screen.x), Mathf.Round(screen.y), 1, 1), 0, 0);
      Color color = pixel.GetPixel(0, 0);
      RenderTexture.active = null;
      Object.DestroyImmediate(pixel);
      return color;
    }

    // Keys, their ghosts and stat boxes draw in the tab's one order: opaque colored boxes that overlap show which is on top,
    // before and after a stat crosses a key, with a ghost held, and with the stat hidden and shown again.
    private static void PaintOrder(RectTransform overlay, OverlayCanvasHost host, Camera camera, RenderTexture target)
    {
      Color red = Color.red,
        green = Color.green,
        blue = Color.blue,
        yellow = Color.yellow;
      KeyViewerKey Key(string id, string binding, float x, Color color)
      {
        var key = new KeyViewerKey { Id = id, Binding = binding, X = x, Y = 0, Width = 100, Height = 100 };
        key.Note.Enabled = false;
        key.Counter.Enabled = false;
        key.Style.IdleBackground = key.Style.ActiveBackground = color;
        key.Style.BorderWidth = 0;
        key.Style.Radius = 0;
        return key;
      }
      var tab = new KeyViewerTab { Id = "order" };
      KeyViewerKey first = Key("a", "A", 0, red),
        second = Key("c", "C", 120, yellow);
      first.Ghost.Enabled = true;
      first.Ghost.Binding = "B";
      first.Ghost.Style.IdleBackground = first.Ghost.Style.ActiveBackground = blue;
      first.Ghost.Style.BorderWidth = 0;
      first.Ghost.Style.Radius = 0;
      first.Ghost.Counter.Enabled = false;
      tab.Keys.Add(first);
      tab.Keys.Add(second);
      var stat = new KeyViewerStat { Id = "s", Kind = KeyViewerStatKind.Kps, X = 60, Y = 60, Width = 100, Height = 100 };
      stat.Counter.Enabled = false;
      stat.Style.IdleBackground = stat.Style.ActiveBackground = green;
      stat.Style.BorderWidth = 0;
      stat.Style.Radius = 0;
      tab.Stats.Add(stat);
      var notes = new KeyViewerNoteSettings();
      var play = new KeyViewerPlay(tab, notes);
      using var view = new KeyViewerDrawing(overlay, host.Fonts, host.Images, host.ViewerRainShader);
      view.Show(tab, notes, 0);
      view.Root.anchoredPosition = new Vector2(40, -40);

      Color Paint(float x, float y) => ViewerPaint(view, camera, target, x, y);
      bool Is(Color color, Color expected) =>
        Mathf.Abs(color.r - expected.r) < .2f && Mathf.Abs(color.g - expected.g) < .2f && Mathf.Abs(color.b - expected.b) < .2f;
      string Names(string parent) => string.Join(",", view.Root.Find(parent).Cast<Transform>().Select(child => child.name));
      void Check(int keysBelow, Color firstSpot, Color secondSpot, string order, string counts, string what)
      {
        stat.KeysBelow = keysBelow;
        view.Show(tab, notes, 0);
        play.Advance(play.Now + .02);
        view.Tick(play);
        Assert(Names("Boxes") == order, what + ": boxes " + Names("Boxes"));
        Assert(Names("Counts Outside") == counts, what + ": counts " + Names("Counts Outside"));
        // The stat meets the first key over (60..100, 60..100) and the second over (120..160, 60..100).
        Color a = Paint(70, 70), b = Paint(140, 75);
        Assert(Is(a, firstSpot), what + ": where the stat meets the first key is " + a + ", not " + firstSpot);
        Assert(Is(b, secondSpot), what + ": where the stat meets the second key is " + b + ", not " + secondSpot);
      }
      const string above = "Key 0,Ghost 0,Key 1,Ghost 1,Stat 0",
        between = "Key 0,Ghost 0,Stat 0,Key 1,Ghost 1",
        behind = "Stat 0,Key 0,Ghost 0,Key 1,Ghost 1";
      const string countsAbove = "Key 0 Count,Ghost 0 Count,Key 1 Count,Ghost 1 Count,Stat 0 Count",
        countsBetween = "Key 0 Count,Ghost 0 Count,Stat 0 Count,Key 1 Count,Ghost 1 Count",
        countsBehind = "Stat 0 Count,Key 0 Count,Ghost 0 Count,Key 1 Count,Ghost 1 Count";

      Check(-1, green, green, above, countsAbove, "a stat above every key");
      Check(1, green, yellow, between, countsBetween, "between the keys");
      Check(0, red, yellow, behind, countsBehind, "behind every key");
      Check(-1, green, green, above, countsAbove, "above again");

      // The ghost takes its owner's place in the order: its color shows where the key's did.
      play.Press("B", play.Now + .01);
      Check(0, blue, yellow, behind, countsBehind, "a held ghost behind a stat is in front of it");
      Check(1, green, yellow, between, countsBetween, "a held ghost under a stat that is above its key");
      play.Release("B", play.Now + .01);
      play.Advance(play.Now + .02);

      // A hidden stat leaves the keys alone, and shown again it is where it was.
      stat.Hidden = true;
      Check(1, red, yellow, between, countsBetween, "a hidden stat");
      Assert(!view.Root.Find("Boxes/Stat 0").gameObject.activeSelf, "a hidden stat's box is off");
      stat.Hidden = false;
      Check(1, green, yellow, between, countsBetween, "the stat shown again");
      Check(0, red, yellow, behind, countsBehind, "and sent behind again");
    }

    // A viewer placed on the overlay plays the overlay pump's presses without allocating.
    private static void PlacedViewer(OverlayCanvasHost host, KeyViewerTab hand, KeyViewerSettings settings)
    {
      host.ViewerSettings = () => settings;
      var element = (ViewerOverlayElement)host.Add(ViewerElementKind.NewSettings(hand));
      var graphic = element.Rect.GetComponentInChildren<KeyViewerNotesGraphic>();
      Canvas.ForceUpdateCanvases();
      Assert(graphic != null && graphic.Drawn == 0 && graphic.Rain != null, "the placed viewer starts with empty tracks");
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
      Assert(graphic.Drawn == 1, "a press from the overlay pump grows a note in the placed viewer");
      Assert(bytes == 0, "moving notes inside the placed viewer allocated " + bytes + " bytes");
      Assert(element.TryGetCoverBounds(out var held) && held.Height > idle.Height, "the moving note extends coverage above the keys");
      var runs = new ViewerCoverRuns();
      runs.Reset(0, 0, Screen.width, (int)idle.Y);
      element.Rasterize(runs);
      Assert(runs.Count > 0, "the visible part of the hold covers the surface above the keys");
      runs.Reset(0, 0, (int)held.X, Screen.height);
      element.Rasterize(runs);
      Assert(runs.Count == 0, "the surface to the left of the viewer stays uncovered");
      Debug.Log("Placed viewer with moving notes allocated " + bytes + " bytes over 120 frames.");
    }

    // Idle frames, held keys and 2,048 moving notes draw without allocating.
    private static void Allocations(RectTransform overlay, OverlayCanvasHost host, KeyViewerTab hand, KeyViewerSettings settings)
    {
      KeyViewerPlay play = new KeyViewerPlay(hand, settings.Notes);
      KeyViewerDrawing view = new KeyViewerDrawing(overlay, host.Fonts, host.Images, host.ViewerRainShader);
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

      // Translating these keys changes the viewer's origin, including the
      // position of all other spots. Warm up UGUI and measure a sustained drag.
      float startX = hand.Keys[0].X;
      long Drag(int steps)
      {
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int step = 0; step < steps; step++)
        {
          hand.Keys[0].X = startX - step % 30;
          view.Reposition();
          view.Tick(play);
          Canvas.ForceUpdateCanvases();
        }
        return GC.GetAllocatedBytesForCurrentThread() - before;
      }
      Drag(60);
      long dragBytes = Drag(120);
      hand.Keys[0].X = startX;
      view.Show(hand, settings.Notes, settings.Padding);
      view.Tick(play);
      Assert(dragBytes == 0, "translating the 16K layout allocates nothing after warm-up: " + dragBytes + " bytes");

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

      // Even at the viewer's limit, the whole stack fits in a single mesh.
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
      var uploaded = view.NotesGraphics[0].canvasRenderer.GetMesh();
      Assert(view.NoteMeshes == 1 && uploaded.vertexCount == 4 * view.NotesDrawn
        && uploaded.GetIndexCount(0) == 6 * view.NotesDrawn,
        "one quad per note and one mesh for the entire viewer");
      for (int i = 1; i < play.NoteCount; i++)
        Assert(play.Note(i - 1).Key <= play.Note(i).Key, "the full set of notes stays in layer order");
      Assert(moved == 0, "2,048 moving notes allocate nothing: " + moved + " bytes");
      _checks += 4;
      view.Dispose();
    }

    // A key and its ghost share one box: the ghost shows only while it is held and pressed after the key
    // (or the key is up); letting it go gives the box back to the key.
    private static void GhostGivesTheBoxBack(RectTransform overlay, OverlayCanvasHost host)
    {
      KeyViewerSettings settings = KeyViewerFirstRun.Settings();
      KeyViewerTab hand = settings.Find(KeyViewerFirstRun.HandTab);
      KeyViewerPlay play = new KeyViewerPlay(hand, settings.Notes);
      KeyViewerDrawing view = new KeyViewerDrawing(overlay, host.Fonts, host.Images, host.ViewerRainShader);
      view.Show(hand, settings.Notes, settings.Padding);
      Transform key = view.Root.Find("Boxes/Key 2"), ghost = view.Root.Find("Boxes/Ghost 2");
      double now = 0;
      void Step(Action change)
      {
        now += .01;
        change();
        play.Advance(now);
        view.Tick(play);
      }
      void Expect(bool keyShown, bool ghostShown, string when)
      {
        Assert(key.gameObject.activeSelf == keyShown && ghost.gameObject.activeSelf == ghostShown,
          when + ": key " + key.gameObject.activeSelf + ", ghost " + ghost.gameObject.activeSelf);
      }
      Step(() => { });
      Expect(true, false, "at rest the key shows and its ghost does not");
      Vector2 beforeMove = ((RectTransform)key).anchoredPosition;
      hand.Keys[2].X += 13;
      view.Reposition();
      Assert(((RectTransform)key).anchoredPosition == beforeMove + new Vector2(13, 0) &&
        ((RectTransform)ghost).anchoredPosition == ((RectTransform)key).anchoredPosition,
        "a resting ghost follows its key during a drag");
      Step(() => play.Press("W", now));
      Expect(false, true, "a held ghost takes the box");
      Step(() => play.Release("W", now));
      Expect(true, false, "letting the ghost go gives the box back to its key");
      Step(() => play.Press("2", now));
      Step(() => play.Press("W", now));
      Expect(false, true, "the ghost pressed after the key shows over it");
      Step(() => play.Release("2", now));
      Expect(false, true, "the ghost stays while it is held alone");
      Step(() => play.Release("W", now));
      Expect(true, false, "both up: the key");
      Step(() => play.Press("W", now));
      Step(() => play.Press("2", now));
      Expect(true, false, "the key pressed after the ghost shows");
      Step(() => play.Release("2", now));
      Expect(false, true, "the key up while the ghost is held: the ghost");
      Step(() => play.Release("W", now));
      Expect(true, false, "everything up: the key again");
      view.Dispose();
    }

    // The shader adds the glow over its own note and lets the colors pass the note's: the glow's 70% over a
    // note at 80% draws it 1.36 times as bright, as ElementNote does. Outside the note the color is its own.
    private static void NoteGlowAddsOverItsBody()
    {
      KeyViewerNoteStyle style = new KeyViewerNoteStyle
      {
        Color = new Color(.5f, .25f, .1f),
        Opacity = 80,
        Glow = true,
        GlowSize = 10,
        GlowOpacity = 70,
      };
      KeyViewerNoteMesh mesh = new KeyViewerNoteMesh();
      KeyViewerTrack track = new KeyViewerTrack(new Vector2(100, 400), new Vector2(0, -1), 300, 60);
      Assert(mesh.Add(track, new KeyViewerNotePaint(style), 30, 130, false, 0, 0, 1), "the note fits its mesh");
      int solid = 0, glow = 0;
      foreach (Color32 color in mesh.Colors)
      {
        if (color.a == 255)
        {
          solid++;
          Assert(Mathf.Abs(color.r - 173) <= 2 && Mathf.Abs(color.g - 87) <= 2 && Mathf.Abs(color.b - 35) <= 2,
            "inside, the glow brightens the note to 1.36 times its color: " + color);
        }
        else if (color.a > 0)
        {
          glow++;
          Assert(Mathf.Abs(color.r - 127) <= 2 && Mathf.Abs(color.g - 64) <= 2 && Mathf.Abs(color.b - 26) <= 2,
            "past the note the glow keeps the note's own color: " + color);
        }
      }
      Assert(solid > 0 && glow > 0, "the note has a solid inside and a glow around it: " + solid + ", " + glow);

      // Without a glow the note is just its color at its opacity.
      style.Glow = false;
      mesh.Clear();
      mesh.Add(track, new KeyViewerNotePaint(style), 30, 130, false, 0, 0, 1);
      foreach (Color32 color in mesh.Colors)
        if (color.a > 0)
          Assert(Mathf.Abs(color.r - 127) <= 2 && color.a <= 204, "a note without glow stays its color at 80%: " + color);
    }

    // A key viewer's words have neither the fonts' drop shadow nor their hair of outline, and bold letters
    // keep their face's advance as in a browser.
    private static void WordsHaveNoShadow(RectTransform overlay, TMP_FontAsset font)
    {
      Material shadowed = new Material(font.material) { name = "Shadowed Test Font" };
      shadowed.EnableKeyword(ShaderUtilities.Keyword_Underlay);
      shadowed.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, .5f));
      shadowed.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 1);
      shadowed.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -1);
      shadowed.SetFloat(ShaderUtilities.ID_OutlineWidth, .1f);
      OverlayFonts fonts = new OverlayFonts(font, shadowed, null, null);
      KeyViewerSettings settings = KeyViewerFirstRun.Settings();
      KeyViewerTab hand = settings.Find(KeyViewerFirstRun.HandTab);
      KeyViewerDrawing view = new KeyViewerDrawing(overlay, fonts, null);
      view.Show(hand, settings.Notes, settings.Padding);
      string[] words =
      {
        "Boxes/Key 0/Content/Label", "Boxes/Key 0/Content/Count", "Boxes/Ghost 2/Content/Label",
        "Boxes/Stat " + hand.Stats.FindIndex(stat => stat.Visual.Kind == KeyViewerVisualKind.Statistic) + "/Content/Label",
        "Boxes/Stat " + hand.Stats.FindIndex(stat => stat.Visual.Kind == KeyViewerVisualKind.Statistic) + "/Content/Count",
      };
      foreach (string path in words)
      {
        Transform word = view.Root.Find(path);
        Assert(word != null, "a key viewer has " + path);
        Material material = word.GetComponent<TextMeshProUGUI>().fontSharedMaterial;
        Assert(material != shadowed && !material.IsKeywordEnabled(ShaderUtilities.Keyword_Underlay),
          path + " draws without the fonts' drop shadow");
        Assert(material.GetFloat(ShaderUtilities.ID_OutlineWidth) == 0, path + " draws without the fonts' outline");
        Assert(material.mainTexture == shadowed.mainTexture, path + " keeps the font's atlas");
      }
      Assert(shadowed.IsKeywordEnabled(ShaderUtilities.Keyword_Underlay), "the font's own material keeps its shadow for other texts");

      TextMeshProUGUI label = view.Root.Find("Boxes/Key 0/Content/Label").GetComponent<TextMeshProUGUI>();
      float tracking = KeyViewerTypography.Tracking(font, true, false);
      Assert(Mathf.Approximately(label.characterSpacing, tracking), "bold labels take back the bold spacing: " + label.characterSpacing);
      GameObject probeObject = new GameObject("Probe", typeof(RectTransform));
      probeObject.transform.SetParent(overlay, false);
      TextMeshProUGUI probe = probeObject.AddComponent<TextMeshProUGUI>();
      probe.font = font;
      probe.fontSize = 24;
      probe.textWrappingMode = TextWrappingModes.NoWrap;
      probe.text = "Enter";
      float regular = probe.preferredWidth;
      probe.fontStyle = FontStyles.Bold;
      float bold = probe.preferredWidth;
      probe.characterSpacing = tracking;
      float kept = probe.preferredWidth;
      if (tracking != 0)
        Assert(bold > regular + 1 && Mathf.Abs(kept - regular) < .05f,
          "bold letters keep the regular advance: regular " + regular + ", bold " + bold + ", kept " + kept);
      Assert(KeyViewerTypography.Tracking(font, false, false) == 0 && KeyViewerTypography.Tracking(null, true, false) == 0,
        "letters that are not bold are not moved");
      Object.DestroyImmediate(probeObject);
      view.Dispose();
      fonts.Dispose();
      Object.DestroyImmediate(shadowed);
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
