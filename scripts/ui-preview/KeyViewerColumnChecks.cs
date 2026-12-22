using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Element.Application.Input;
using Element.Application.KeyViewer;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Infrastructure.Storage;
using Element.Presentation.Localization;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Images;
using Element.Presentation.OverlayEditor.KeyViewerEditor;
using Element.Presentation.OverlayEditor.KeyViewerEditor.Column;
using Element.Presentation.OverlayEditor.KeyViewerEditor.Layers;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Theme;
using ElementUI.Ugui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Element.Editor
{
  // The key viewer editor's property column on its own over a dark stage,
  // with 16K's "2" picked (it carries W as a ghost key): its rows, each
  // page, several keys, a stat and nothing picked, in Korean and English.
  // Every shown row stands in the column, on screen, apart from the others,
  // its words whole; the rows write the working tab.
  public static partial class SettingsPreview
  {
    private sealed class PreviewViewerAxis : IKeyViewerAxes
    {
      public float Turns;
      public bool TryRead(string id, out float turns) { turns = Turns; return id == KeyViewerVisual.Wheel; }
      public bool TryCapture(out string axis) { axis = KeyViewerVisual.Wheel; return true; }
      public string Label(string id) => id;
    }

    private static void RenderKeyViewerColumns()
    {
      foreach (SystemLanguage language in new[] { SystemLanguage.Korean, SystemLanguage.English })
      {
        string tag = language == SystemLanguage.Korean ? "ko" : "en";
        RenderKeyViewerColumn(language, "kv-column-" + tag);
        RenderKeyViewerScreenColumn(language, 1920, 1080, "kv-screen-" + tag + "-1080");
        RenderKeyViewerScreenColumn(language, 1280, 720, "kv-screen-" + tag + "-720");
      }
      RenderKeyViewerScreenColumn(SystemLanguage.English, 760, 720, "kv-screen-en-narrow");
    }

    // The key viewer editor as players open it, its column mounted the way the layout editor mounts it.
    private static void RenderKeyViewerScreenColumn(SystemLanguage language, int width, int height, string name)
    {
      using var frames = ViewerColumnFrames(language, width, height, name, false).GetEnumerator();
      if (frames.MoveNext()) throw new InvalidOperationException("Only Play Mode advances the viewer across frames.");
    }

    private static IEnumerable<int> ViewerColumnFrames(SystemLanguage language, int width, int height, string name, bool caretOnly)
    {
      RDString.language = language;
      TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MAPLESTORY_OTF_BOLD SDF.asset");
      var settings = new ElementSettings { ReduceUiMotion = true, KeyViewers = KeyViewerFirstRun.Settings() };
      UiTheme.SetHighlight(settings.HighlightColor);
      var events = new GameObject("Viewer column events", typeof(EventSystem));
      if (!UnityEngine.Application.isPlaying) Call(events.GetComponent<EventSystem>(), "OnEnable");
      var root = new GameObject("Viewer column screen fixture", typeof(Canvas));
      var cameraRoot = new GameObject("Viewer column camera", typeof(Camera));
      Camera camera = cameraRoot.GetComponent<Camera>();
      camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.04f, .05f, .07f);
      var texture = new RenderTexture(width, height, 24);
      camera.targetTexture = texture;
      Canvas canvas = root.GetComponent<Canvas>();
      canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
      var saved = new Dictionary<string, int>();
      var catalog = new OverlayFontCatalog(_fonts, new PreviewFontPicker(VerdanaFile), Debug.LogWarning,
        (action, exception) => Debug.LogException(exception));
      var fonts = new OverlayFonts(font, font.material, catalog, catalog);
      KeyViewerEditorScreen screen = null;
      var images = new OverlayImages { Immediate = true };
      double clock = 0;
      var keys = new OverlayKeyPump();
      var axes = new PreviewViewerAxis();
      var picker = new ViewerPresetPicker();
      KeyViewerCanvasPanel viewer = null;
      KeyViewerColumn column = null;
      try
      {
        screen = new KeyViewerEditorScreen(root.transform, font, settings, _ => {},
          makeCanvas: () => viewer = new KeyViewerCanvasPanel(fonts, images, keys, () => clock)
          {
            Axes = axes,
            MouseOverride = new Vector2(-1, -1),
            ButtonOverride = _ => false,
          },
          makeColumn: () => column = new KeyViewerColumn(new KeyViewerColumnServices
          {
            Fonts = () => fonts,
            Axes = axes,
            Viewers = () => screen.Working,
            CountOf = key => screen.CountOf(key),
            SetCount = (key, count) => screen.SetCount(key, count),
            ReduceMotion = () => true,
          }),
          countOf: (tab, key) => saved.TryGetValue(tab + "/" + key, out int count) ? count : 0,
          setCount: (tab, key, count) => saved[tab + "/" + key] = count)
          { Viewport = new Vector2Int(width, height), Import = picker.Service() };
        bool? committed = null;
        Assert(screen.Open(KeyViewerFirstRun.HandTab, value => committed = value) && column != null, name + ": the screen mounts the column");
        KeyViewerColumnPanel panel = column.Panel;
        int two = screen.Tab.Keys.FindIndex(key => key.Binding == "2");
        string countKey = "hand-16k/" + screen.Tab.Keys[two].Id;
        saved[countKey] = 1287;
        void Shot(string state)
        {
          screen.Tick();
          Settle();
          SaveFrame(camera, texture, width, height, name + "-" + state);
        }
        void Hit(string control)
        {
          Settle();
          Press(ByName<Pressable>(screen.Frame.Root.transform, control));
          screen.Tick();
          Settle();
        }
        Shot("viewer");
        var placed = new OverlayLayoutSettings { TemplateId = OverlayElementKinds.KeyViewer };
        settings.OverlayLayouts.Add(placed);
        CheckViewerGallery(screen, camera, texture, name);
        settings.OverlayLayouts.Remove(placed);
        CheckViewerImport(screen, picker, camera, texture, name);
        Assert(Words(panel.Root).Contains(Strings.KeyViewerParts.Viewer.Title) && Words(panel.Root).Contains(Strings.KeyViewerParts.Viewer.Notes), name + ": nothing picked shows the whole viewer");
        screen.Select(new[] { two });
        Shot("key");
        TMP_InputField label = panel.Root.GetComponentsInChildren<TMP_InputField>(false)
          .First(input => input.name == "Text " + Strings.KeyViewerKeys.Key.Caption);
        Assert(Field<object>(label, "m_TextViewportRectMask") != null, name + ": TMP initialized with a wired text viewport");
        if (caretOnly)
        {
          foreach (int frame in ViewerTypingFrames(screen, two, label, camera, texture, name))
            yield return frame;
          CheckViewerCaret(label, camera, texture, name + "-caret");
          Press(panel.Root.GetComponentsInChildren<Pressable>(false).First(button => button.name == "Count"));
          Shot("count");
          TMP_InputField number = panel.Root.GetComponentsInChildren<TMP_InputField>(false)
            .Last(field => field.name == "Number " + Strings.KeyViewerParts.Counter.Presses);
          CheckViewerCaret(number, camera, texture, name + "-number", number: true);
          Assert(number.text == "1287" && screen.CountOf(two) == 1287 && saved[countKey] == 1287,
            name + ": focusing and selecting a counter never changes the saved or draft count");
          yield break;
        }
        CheckInputCaret(label, name + " label", "", "Tab", "abc def");
        Assert(panel.ViewModel.Edit.KeyCount == 1 && Words(panel.Root).Contains("2"), name + ": a key picked on the screen shows its rows");
        Press(panel.Root.GetComponentsInChildren<Pressable>(false).First(button => button.name == "Count"));
        Shot("count");
        TMP_InputField presses = panel.Root.GetComponentsInChildren<TMP_InputField>(false)
          .Last(field => field.name == "Number " + Strings.KeyViewerParts.Counter.Presses);
        Assert(presses.text == "1287", name + ": the count shows the saved one: " + presses.text);
        presses.text = "0";
        Assert(screen.CountOf(two) == 0 && saved[countKey] == 1287, name + ": 0 starts the count over, kept for Done");
        Assert(screen.Tab.Keys[two].Counter.Enabled, name + ": typing a count changes nothing else");
        screen.Escape();
        Settle();
        Assert(screen.IsOpen && panel.ViewModel.Page.Value == (int)KeyViewerColumnPage.Rows, name + ": Esc closes the page before the editor");
        Press(panel.Root.GetComponentsInChildren<Pressable>(false).First(button => button.name == "Look"));
        Settle();
        Press(panel.Root.GetComponentsInChildren<Pressable>(false).First(button => button.name == "Color background idle"));
        screen.Tick();
        Settle();
        Assert(panel.ToolRoot != null, name + ": a color opens in the column");
        Shot("color");
        var chosenStyle = screen.Tab.Keys[two].Style;
        KeyViewerColor originalIdle = chosenStyle.IdleBackground;
        string globalHighlight = settings.HighlightColor;
        Press(ColorPickerProbe.Segment(panel.ToolRoot, 0));
        Settle();
        Assert(chosenStyle.IdleBackground.Highlight && Mathf.Abs(chosenStyle.IdleBackground.a - originalIdle.a) < .001f,
          name + ": linking retains this background's own opacity");
        Assert(!ColorPickerProbe.Shown(ColorPickerProbe.Hex(panel.ToolRoot)) &&
          ColorPickerProbe.Shown(ColorPickerProbe.Opacity(panel.ToolRoot)) &&
          ColorPickerProbe.Shown(ColorPickerProbe.Alpha(panel.ToolRoot)), name + ": only opacity is edited while linked");
        ColorPickerProbe.Opacity(panel.ToolRoot).text = "37";
        Shot("highlight");
        Assert(Mathf.Abs(chosenStyle.IdleBackground.a - .37f) < .001f && settings.HighlightColor == globalHighlight &&
          !chosenStyle.ActiveBackground.Highlight && !screen.Tab.Keys[two].Ghost.Style.IdleBackground.Highlight,
          name + ": the idle highlight opacity does not change the global accent or other fields");
        screen.Escape();
        Settle();
        Hit("Color background idle");
        Assert(!ColorPickerProbe.Shown(ColorPickerProbe.Hex(panel.ToolRoot)) &&
          ColorPickerProbe.Opacity(panel.ToolRoot).text == "37", name + ": reopening restores the linked source and alpha");
        Press(ColorPickerProbe.Segment(panel.ToolRoot, 1));
        Settle();
        Assert(!chosenStyle.IdleBackground.Highlight && ColorPickerProbe.Shown(ColorPickerProbe.Hex(panel.ToolRoot)) &&
          Mathf.Abs(chosenStyle.IdleBackground.a - .37f) < .001f, name + ": switching to custom keeps the alpha");
        Rect tool = ScreenRectOf(panel.ToolRoot), canvasArea = ScreenRectOf(ByName<RectTransform>(screen.Frame.Root.transform, "Viewer canvas"));
        Assert(tool.xMin >= canvasArea.xMax - .5f, name + ": the picker keeps right of the canvas: " + tool + " / " + canvasArea);
        screen.Escape();
        screen.Escape();
        Settle();
        screen.Select(Enumerable.Range(0, 16).Where(i => i != two).ToArray());
        Shot("picked-gap");
        Assert(screen.Keys.Count == 15 && !screen.Keys.Contains(two), name + ": unselected key stays outside the pick");
        screen.Select(new[] { 0, 9 });
        Shot("multiple");
        float original = screen.Tab.Keys[9].Y;
        Hit("Viewer AlignTop");
        Assert(screen.Tab.Keys[0].Y == screen.Tab.Keys[9].Y, name + ": the selection aligns in one step");
        Hit("Viewer undo");
        Assert(screen.Tab.Keys[9].Y == original, name + ": undo restores the alignment");
        CheckLayersScroll(screen, camera, name);
        var layers = Field<KeyViewerLayersPanel>(screen, "_layers").List;
        Assert(layers.Rows.Length == 18 && !layers.Rows[0].Stat && layers.Rows[16].Stat && layers.Rows[17].Stat, name + ": topmost items come first");
        layers.Pick(layers.Rows[0], false);
        layers.Pick(layers.Rows[16], true);
        Assert(screen.Stats.Count == 1 && screen.Keys.Count == 1, name + ": a selection can mix list items");
        Hit("Layer eye " + layers.Rows[16].Key);
        Assert(screen.Tab.Stats[1].Hidden && screen.Tab.Keys.Last().Hidden, name + ": the eye hides the whole pick");
        Shot("visibility");
        Hit("Viewer undo");
        Assert(!screen.Tab.Stats[1].Hidden && !screen.Tab.Keys.Last().Hidden, name + ": undo shows both again");
        layers.Pick(layers.Rows[0], false);
        layers.Pick(layers.Rows[16], true);
        Hit("Layers duplicate");
        Assert(layers.Rows.Length == 20 && screen.Stats.Count == 1 && screen.Keys.Count == 1, name + ": the list picks only the copies");
        Hit("Layers delete");
        Assert(layers.Rows.Length == 18 && !layers.HasSelection, name + ": delete removes the copies");
        var backKey = screen.Tab.Keys.First();
        var frontKey = screen.Tab.Keys.Last();
        string front = frontKey.Id;
        void CheckRainOrder(string expectedFront)
        {
          Hit("Test keys");
          clock += 1;
          keys.Accept(new OverlayKeyEvent(frontKey.Binding, frontKey.Binding, true, clock));
          keys.Accept(new OverlayKeyEvent(backKey.Binding, backKey.Binding, true, clock));
          clock += .1;
          screen.Tick();
          Assert(viewer.Play.NoteCount == 2 && viewer.Drawing.NotesDrawn == 2
            && screen.Tab.Keys[viewer.Play.Note(1).Key].Id == expectedFront,
            name + ": the same chord follows the layer order in key test after drag and undo");
          keys.ReleaseAll(clock);
          screen.Escape();
          Settle();
        }
        var dragged = layers.DragOf(layers.Rows[0]);
        layers.Over(dragged, layers.Rows.Length);
        layers.Drop(dragged, layers.Rows.Length);
        Assert(screen.Tab.Keys.First().Id == front, name + ": drag the front key behind all keys");
        CheckRainOrder(backKey.Id);
        Hit("Viewer undo");
        Assert(screen.Tab.Keys.Last().Id == front, name + ": undo restores the layer order");
        CheckRainOrder(front);
        // The same list and canvas order apply across kinds, even for a mixed group.
        layers.Pick(layers.Rows[0], false);
        layers.Pick(layers.Rows[16], true);
        string statId = screen.Tab.Stats[screen.Stats[0]].Id;
        var mixedDrag = layers.DragOf(layers.Rows[0]);
        layers.Over(mixedDrag, layers.Rows.Length);
        layers.Drop(mixedDrag, layers.Rows.Length);
        Settle();
        Assert(layers.Rows.Last().Selected && layers.Rows.Last().Stat && !layers.Rows[16].Stat && layers.Rows[16].Selected
          && screen.Tab.Stats[screen.Stats.Single()].Id == statId && screen.Tab.Keys[screen.Keys.Single()].Id == front
          && screen.Tab.Stats[screen.Stats.Single()].KeysBelow == 0, name + ": one drag moves the mixed selection behind the other keys");
        Hit("Viewer undo");
        Assert(!layers.Rows[0].Stat && layers.Rows[16].Stat && layers.Rows[17].Stat && screen.Tab.Keys.Last().Id == front,
          name + ": undo restores both sections in one step");
        // A keyboard edit can arrive between pointer down and release.
        // An index that used to mean Tab now means the 1 key.
        foreach (bool alreadyOver in new[] { false, true })
        {
          layers.Pick(layers.Rows[15], false);
          var stale = layers.DragOf(layers.Rows[15]);
          if (alreadyOver)
            layers.Over(stale, 0);
          layers.Delete();
          var afterDelete = screen.Tab.Clone();
          Assert(afterDelete.Keys.Count == 15, name + ": delete while a row is held");
          if (!alreadyOver)
            layers.Over(stale, 0);
          layers.Drop(stale, 0);
          Assert(!layers.Carrying && screen.Tab.SameAs(afterDelete) && layers.Rows.Length == 17,
            name + ": releasing a stale drag moves no other layer");
          Hit("Viewer undo");
          Assert(layers.Rows.Length == 18 && screen.Tab.Keys.Last().Id == front,
            name + ": a stale drop adds no history entry");
        }
        // Play the unmodified stock viewer before adding a graph above the keys.
        Hit("Test keys");
        clock += 1;
        foreach (var box in screen.Tab.Keys)
          keys.Accept(new OverlayKeyEvent(box.Binding, box.Binding, true, clock));
        for (int i = 0; i < 5; i++) { screen.Tick(); clock += .05; }
        Shot("stock-chord");
        Assert(viewer.Play.Stat(0) == 16 && viewer.Play.Stat(1) == 16 && viewer.Drawing.NotesDrawn == 16,
          name + ": KPS, its independent graph and note tracks all reflect the sixteen presses");
        screen.Escape();
        Assert(keys.Held.Count == 0 && screen.CountOf(two) == 0, name + ": stopping the test releases every key");
        viewer.ZoomAt(viewer.ToArea(viewer.ViewWorld().center), 1.5f);
        viewer.Tick();
        var beforeAdd = viewer.ViewWorld();
        Hit("Add graph");
        Assert(Vector2.Distance(viewer.ViewWorld().center, beforeAdd.center) < .1f && Mathf.Abs(viewer.ViewWorld().width - beforeAdd.width) < .1f,
          name + ": adding at a manual zoom keeps the viewport");
        Assert(screen.Stats.Count == 1 && screen.Tab.Stats[screen.Stats[0]].Visual.Kind == KeyViewerVisualKind.Graph, name + ": a new graph is selected");
        Shot("graph");
        var strip = screen.Tab.Stats[screen.Stats[0]];
        Assert(strip.Width == 120 && strip.Height == 60 && strip.Style.BorderWidth == 3 && strip.Style.Radius == 10,
          name + ": a graph starts with ElementNote's size and border");
        Rect visible = viewer.ViewWorld();
        Assert(visible.Contains(new Vector2(strip.X, strip.Y))
          && visible.Contains(new Vector2(strip.X + strip.Width, strip.Y + strip.Height)), name + ": a new graph fits the canvas");
        keys.Accept(new OverlayKeyEvent("2", "2", true, clock));
        keys.Accept(new OverlayKeyEvent("2", "2", false, clock));
        Assert(!viewer.Play.IsDown(two), name + ": editing does not play");
        Hit("Test keys");
        Assert(screen.Testing && viewer.Testing && layers.Testing, name + ": the toolbar starts a private play");
        layers.Delete();
        var graphs = viewer.Drawing.Root.GetComponentsInChildren<Element.Presentation.Overlay.KeyViewer.KeyViewerGraphGraphic>();
        Assert(screen.Tab.Stats.Count == 3 && graphs.Count(g => g.isActiveAndEnabled) == 2 && screen.Tab.Stats[screen.Stats.Single()].Id == strip.Id,
          name + ": testing protects the selected graph (boxes " + screen.Tab.Stats.Count + ", active graphs " + graphs.Count(g => g.isActiveAndEnabled) + ")");
        for (int i = 0; i < 8; i++)
        {
          string binding = screen.Tab.Keys[i].Binding;
          clock += .035;
          keys.Accept(new OverlayKeyEvent(binding, binding, true, clock));
          screen.Tick();
        }
        clock += .1;
        Shot("testing");
        Assert(viewer.Play.IsDown(two) && viewer.Drawing.NotesDrawn > 0, name + ": testing shows live keys and rain");
        var graph = viewer.Drawing.Root.GetComponentsInChildren<Element.Presentation.Overlay.KeyViewer.KeyViewerGraphGraphic>().First(g => g.isActiveAndEnabled);
        Assert(graph.DrawnVersion > 0 && graph.History.Max > 0, name + ": testing feeds real KPS into the graph");
        screen.Escape();
        keys.ReleaseAll(clock);
        Assert(!screen.Testing && !viewer.Play.IsDown(two) && screen.CountOf(two) == 0, name + ": Escape stops testing without changing counts");
        Hit("Test keys");
        clock += 1;
        foreach (var box in screen.Tab.Keys)
          keys.Accept(new OverlayKeyEvent(box.Binding, box.Binding, true, clock));
        for (int i = 0; i < 4; i++) { screen.Tick(); clock += .05; }
        Shot("chord");
        Assert(screen.Tab.Keys.Count == 16 && Enumerable.Range(0, 16).All(i => viewer.Play.IsDown(i) && viewer.Play.Count(i) == 1),
          name + ": the private test shows sixteen simultaneous held keys, each counted once");
        Assert(viewer.Play.Stat(0) == 16 && viewer.Play.Stat(1) == 16 && viewer.Play.Stat(screen.Stats.Single()) == 16,
          name + ": both graphs and the readout receive the entire chord");
        screen.Escape();
        Assert(keys.Held.Count == 0 && screen.CountOf(two) == 0, name + ": leaving the test releases all sixteen without saving counts");
        Hit("Add knob");
        var dial = screen.Tab.Stats[screen.Stats[0]];
        Assert(dial.Width == 60 && dial.Height == 60 && dial.Style.BorderWidth == 3 && string.IsNullOrEmpty(dial.Visual.AxisId),
          name + ": a knob starts unassigned, at key size");
        Press(ByName<Pressable>(screen.Frame.Root.transform, "Record axis"));
        Assert(panel.ViewModel.Recording.Value == KeyViewerColumnViewModel.AxisRecording, name + ": record arms the knob");
        // The editor project has no legacy Input calls. Deliver the next axis from the fixture.
        if (axes.TryCapture(out string axis)) panel.ViewModel.RecordAxis(axis);
        screen.Tick();
        Assert(dial.Visual.AxisId == KeyViewerVisual.Wheel, name + ": recording binds the wheel");
        Hit("Test keys");
        Assert(viewer.WheelPlaysKnob, name + ": a wheel-bound knob takes over wheel gestures");
        axes.Turns = .25f;
        screen.Tick();
        Transform knob = viewer.Drawing.Root.Find("Boxes/Stat " + screen.Stats[0]);
        Assert(Mathf.Abs(Mathf.DeltaAngle(knob.localEulerAngles.z, -90)) < .1f, name + ": the knob turns one quarter");
        screen.Escape();
        Assert(!viewer.WheelPlaysKnob && Mathf.Abs(Mathf.DeltaAngle(knob.localEulerAngles.z, 0)) < .1f, name + ": editing resets rotation and restores wheel panning");
        Press(ByName<Pressable>(screen.Frame.Root.transform, "Key viewer editor done"));
        Settle();
        Assert(committed == true && saved[countKey] == 0, name + ": Done keeps the typed count");

        // Exercise a shared layout with a separate graph under KPS.
        settings.KeyViewers = KeyViewerFirstRun.Settings();
        settings.OverlayLayouts.Add(new OverlayLayoutSettings { TemplateId = OverlayElementKinds.KeyViewer });
        settings.OverlayLayouts.Add(new OverlayLayoutSettings { TemplateId = OverlayElementKinds.KeyViewer });
        var layout = settings.KeyViewers.Find(KeyViewerFirstRun.HandTab);
        foreach (var key in layout.Keys)
        {
          key.Counter.Enabled = false;
          key.Ghost.Counter.Enabled = false;
        }
        var plot = layout.Stats[0].Graph;
        plot.Color = layout.Keys[0].Note.Color;
        plot.ShowAverage = false;
        plot.Speed = 2400;
        screen.Open(layout.Id, _ => {});
        screen.Select(null, new[] { 0 });
        Shot("shared");
        Assert(Field<ViewerChooserViewModel>(screen, "_bar").Placements.Value == 2, name + ": shared layout is marked");
        if (width == 1920)
        {
          Hit("Test keys");
          for (int step = 0; step < 30; step++)
          {
            // Every frame is a new sample. At 20 fps an interrupted animation must still progress.
            clock += .05;
            string binding = layout.Keys[step % 8].Binding;
            keys.Accept(new OverlayKeyEvent(binding, binding, true, clock));
            if (step >= 3)
            {
              string previous = layout.Keys[(step - 3) % 8].Binding;
              keys.Accept(new OverlayKeyEvent(previous, previous, false, clock));
            }
            screen.Tick();
          }
          keys.ReleaseAll(clock);
          Shot("live");
          graph = viewer.Drawing.Root.GetComponentsInChildren<Element.Presentation.Overlay.KeyViewer.KeyViewerGraphGraphic>().First(g => g.isActiveAndEnabled);
          Assert(graph.Motion[graph.Motion.Count - 2] > 0, name + ": a graph advances at the sample rate");
          screen.Escape();
        }
        screen.Close(false, false);
      }
      finally
      {
        screen?.Dispose();
        fonts.Dispose();
        images.Dispose();
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(cameraRoot);
        Object.DestroyImmediate(texture);
        if (!UnityEngine.Application.isPlaying) Call(events.GetComponent<EventSystem>(), "OnDisable");
        Object.DestroyImmediate(events);
      }
    }

    private static string L(SystemLanguage language, string ko, string en) => language == SystemLanguage.Korean ? ko : en;

    private static void RenderKeyViewerColumn(SystemLanguage language, string name)
    {
      RDString.language = language;
      TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MAPLESTORY_OTF_BOLD SDF.asset");
      int width = Screen.width, height = Screen.height;
      var root = new GameObject("Key viewer column fixture", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
      var events = new GameObject("Key viewer column events", typeof(EventSystem));
      Call(events.GetComponent<EventSystem>(), "OnEnable");
      var cameraRoot = new GameObject("Key viewer column camera", typeof(Camera));
      Camera camera = cameraRoot.GetComponent<Camera>();
      camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.04f, .05f, .07f);
      var texture = new RenderTexture(width, height, 24); camera.targetTexture = texture;
      Canvas canvas = root.GetComponent<Canvas>();
      canvas.renderMode = RenderMode.ScreenSpaceOverlay;
      var frame = (RectTransform)root.transform;
      frame.sizeDelta = new Vector2(width, height);
      var controls = new GameObject("Controls", typeof(RectTransform));
      var frameRect = (RectTransform)controls.transform;
      frameRect.SetParent(frame, false);
      frameRect.anchorMin = frameRect.anchorMax = frameRect.pivot = new Vector2(0, 1);
      frameRect.sizeDelta = new Vector2(width, height);
      frameRect.anchoredPosition = Vector2.zero;
      var measureObject = new GameObject("Measure", typeof(RectTransform), typeof(TextMeshProUGUI));
      measureObject.transform.SetParent(frameRect, false);
      TextMeshProUGUI measure = measureObject.GetComponent<TextMeshProUGUI>();
      measure.font = font; measure.fontSize = 13; measure.color = Color.clear; measure.textWrappingMode = TextWrappingModes.NoWrap;
      float Measure(string text) => Mathf.Ceil(measure.GetPreferredValues(text ?? "").x);
      var catalog = new OverlayFontCatalog(_fonts, new PreviewFontPicker(VerdanaFile), Debug.LogWarning,
        (action, exception) => Debug.LogException(exception));
      var images = new OverlayImages { Immediate = true };
      images.Use(new OverlayImageFolder(_images, new PreviewFontPicker(Path.Combine(_imageSources, "Ribbon.png")),
        (action, exception) => Debug.LogException(exception)));
      var screen = new KeyViewerColumnFixture(new OverlayFonts(font, font.material, catalog, catalog), images);
      int two = screen.Tab.Keys.FindIndex(key => key.Binding == "2");
      screen.Selection = KeyViewerColumnSelection.OfKeys(two);
      const float top = 60, bottom = 16;
      Rect area = new Rect(width - KeyViewerColumnPanel.Width - 32, top, KeyViewerColumnPanel.Width, height - top - bottom);
      var panel = new KeyViewerColumnPanel(frameRect, area,
        () => new ElementBackend(new ElementTheme(UiFonts.Choose(font), true) { Compact = true }), Measure, screen, screen);
      var canvases = new[] { canvas };
      Action previous = _refresh;
      _refresh = () => { panel.Tick(); Settle(); };
      KeyViewerColumnViewModel vm = panel.ViewModel;
      KeyViewerKey key = screen.Tab.Keys[two];
      string L(string ko, string en) => language == SystemLanguage.Korean ? ko : en;
      Pressable Row(string row) =>
        (panel.ToolRoot != null ? panel.ToolRoot : panel.Root).GetComponentsInChildren<Pressable>(false).FirstOrDefault(button => button.name == row);
      void Tap(string row)
      {
        Pressable button = Row(row);
        Assert(button != null, name + ": a row to press is shown: " + row);
        Press(button);
        panel.Tick();
        Settle();
      }
      void Frame(string page)
      {
        panel.Tick();
        Settle();
        SaveFrame(camera, texture, canvases, name + "-" + page);
        CheckKeyViewerRows(panel, area, name + " " + page);
        // A page taller than the screen: its end too.
        ScrollRect scroll = panel.Root.GetComponentInChildren<ScrollRect>(false);
        if (panel.ToolRoot == null && scroll != null && scroll.content.rect.height > scroll.viewport.rect.height + 1)
        {
          scroll.verticalNormalizedPosition = 0;
          Settle();
          CheckKeyViewerRows(panel, area, name + " " + page + " end");
          SaveFrame(camera, texture, canvases, name + "-" + page + "-end");
          scroll.verticalNormalizedPosition = 1;
          Settle();
        }
      }
      void Back()
      {
        Assert(panel.Escape(), name + ": Esc goes back a page");
        panel.Tick();
        Settle();
      }
      try
      {
        Settle();
        // One key: its rows.
        Assert(vm.Page.Value == (int)KeyViewerColumnPage.Rows, name + ": a picked key shows its rows");
        Frame("key");
        Assert(Words(panel.Root).Contains(Strings.KeyViewerKeys.Key.Input) && Words(panel.Root).Contains("2"), name + ": the input row shows the key it is bound to");

        Tap("Place");
        Frame("place");
        TMP_InputField x = Shown<TMP_InputField>(panel.Root, "Number X");
        Assert(x != null && x.text == key.X.ToString(), name + ": X shows the key's: " + (x != null ? x.text : "none"));
        Assert(x.customCaretColor && x.caretWidth >= 2 && x.caretColor.a > .9f && x.selectionColor.a > .1f,
          name + ": position input has a visible caret and selection");
        CheckInputCaret(x, name + " X", "", "1", "300");
        x.text = "300";
        Assert(key.X == 300 && screen.Steps > 0, name + ": typing X moves the key, a step to undo");
        Back();

        Tap("Look");
        Frame("look");
        Tap("Color background pressed");
        Assert(panel.ToolRoot != null && screen.Pressed.Contains(two), name + ": the pressed background opens the picker, the key shown held");
        Frame("look-pressed-color");
        Assert(panel.Escape(), name + ": Esc closes the picker first");
        panel.Tick();
        Assert(panel.ToolRoot == null && !screen.Pressed.Contains(two) && vm.Page.Value == (int)KeyViewerColumnPage.Look,
          name + ": and the key is let go, the page still open");
        Tap("images");
        Frame("images");
        Tap("Image idle");
        Assert(panel.ToolRoot != null && ByName<RectTransform>(panel.ToolRoot, "Image list") != null, name + ": a picture row opens the Images folder");
        Frame("images-list");
        panel.Escape();
        Back();
        Back();

        Tap("Words");
        Frame("words");
        Pressable bold = Row("Style Words bold");
        bool wasBold = key.Style.Bold;
        Press(bold);
        Assert(key.Style.Bold != wasBold, name + ": B switches bold");
        Press(bold);
        Back();

        Tap("Notes");
        Frame("notes");
        Back();
        Press(Row("Switch Notes"));
        Settle();
        Assert(!key.Note.Enabled, name + ": the notes row's switch turns them off");
        Tap("Notes");
        Frame("notes-off");
        Back();
        Press(Row("Switch Notes"));
        Settle();
        Assert(key.Note.Enabled, name + ": and on again");

        Tap("Count");
        Frame("count");
        Back();

        Tap("Ghost");
        Frame("ghost");
        Assert(Words(panel.Root).Contains("W"), name + ": the ghost's input shows W");
        Tap("Ghost look");
        Frame("ghost-look");
        panel.Root.GetComponentsInChildren<SliderDrag>(false).First(slider => slider.name == "Slider " + Strings.KeyViewerKeys.Look.BorderWidth).Moved(.35f, true);
        Assert(key.Ghost.Style.BorderWidth == 7 && key.Style.BorderWidth != 7, name + ": the ghost's slider moves the ghost's border, not its key's: "
          + key.Ghost.Style.BorderWidth);
        Back();
        Back();

        // Recording the key's input.
        // The fixture has no keyboard to read: while waiting, the column isn't ticked.
        Press(Row("Input"));
        Settle();
        Assert(panel.Recording && panel.Typing && Words(panel.Root).Contains(Strings.KeyViewerKeys.Key.Press), name + ": the input row waits for a key");
        _refresh = Settle;
        SaveFrame(camera, texture, canvases, name + "-key-recording");
        CheckKeyViewerRows(panel, area, name + " key-recording");
        _refresh = () => { panel.Tick(); Settle(); };
        Assert(panel.Escape() && !panel.Recording, name + ": Esc stops waiting");

        // An open page stays while another key is picked.
        Tap("Look");
        screen.Selection = KeyViewerColumnSelection.OfKeys(two + 1);
        panel.Refresh();
        Settle();
        Assert(vm.Page.Value == (int)KeyViewerColumnPage.Look, name + ": the look stays open for the next key");
        Back();

        // Several keys: what they share.
        screen.Selection = KeyViewerColumnSelection.OfKeys(0, 1, 2, 3);
        panel.Refresh();
        Frame("several");
        Tap("Place");
        Assert(Shown<TMP_InputField>(panel.Root, "Number X") == null, name + ": several keys share their size, not a place");
        Back();

        // A stat.
        screen.Selection = KeyViewerColumnSelection.OfStats(screen.Tab.Stats.FindIndex(s => s.Visual.Kind == KeyViewerVisualKind.Statistic));
        panel.Refresh();
        Frame("stat");
        Assert(Row("Count") != null && Row("Color graph") == null, name + ": the stat's counter is independent of graphs");
        Tap("Count");
        Frame("stat-count");
        Assert(Row("Color Count fill") != null && Row("Color Count fill pressed") == null &&
          Shown<TMP_InputField>(panel.Root, "Number " + Strings.KeyViewerParts.Counter.Presses) == null,
          name + ": stats style one live value and never offer a saved count");
        Back();

        // Nothing picked: the whole viewer.
        screen.Selection = KeyViewerColumnSelection.None;
        panel.Refresh();
        Frame("viewer");
        Frame("viewer-notes");
        TMP_InputField speed = Shown<TMP_InputField>(panel.Root, "Number " + Strings.KeyViewerParts.Viewer.Speed);
        speed.text = "800";
        Assert(screen.Tab.OwnNotes && screen.Tab.Notes.Speed == 800 && screen.Viewers.Notes.Speed != 800,
          name + ": a viewer's speed becomes its own");
        panel.Tick();
        Settle();
        Assert(Row("Same as every viewer") != null, name + ": it can go back to every viewer's");
        Frame("viewer-notes-own");
        Press(Row("Same as every viewer"));
        Settle();
        Assert(!screen.Tab.OwnNotes, name + ": back to every viewer's");
        Tap("Add graph");
        panel.Refresh();
        Frame("graph");
        var graph = screen.Tab.Stats[screen.Selection.Stats[0]];
        Assert(graph.Visual.Kind == KeyViewerVisualKind.Graph && Row("Color graph") != null, name + ": graph has its own appearance controls");
        Assert(!graph.Counter.Enabled && graph.Label.Length == 0 && Row("Count") == null && Row("Words") == null,
          name + ": no text or counts baked into a graph");
        Tap("Look");
        Frame("graph-look");
        Assert(Row("Color background") != null && Row("Color background pressed") == null && Row("Image idle") != null,
          name + ": graph has one appearance, with no pressed state");
        Back();
        Tap("Add knob");
        panel.Refresh();
        Frame("knob");
        Assert(screen.Tab.Stats[screen.Selection.Stats[0]].Visual.Kind == KeyViewerVisualKind.Knob
          && Row("Record axis") != null, name + ": knob has an axis");
        Tap("Add image");
        panel.Refresh();
        Frame("image");
        Assert(screen.Tab.Stats[screen.Selection.Stats[0]].Visual.Kind == KeyViewerVisualKind.Image
          && Row("Image visual") != null, name + ": images open the library");
        var sprite = screen.Tab.Stats[screen.Selection.Stats[0]];
        Assert(sprite.Width == 200 && sprite.Height == 200 && sprite.Style.IdleBackground.a == 0,
          name + ": a new image starts at ElementNote size on a clear background");
        Frame("add");
        int keys = screen.Tab.Keys.Count;
        Press(Row("Add key"));
        Assert(screen.Tab.Keys.Count == keys + 1 && screen.Selection.Keys.Count == 1 && screen.Selection.Keys[0] == keys,
          name + ": Add key adds one, and the canvas picks it");
        panel.Refresh();
        Settle();
        Assert(vm.Page.Value == (int)KeyViewerColumnPage.Rows && Words(panel.Root).Contains(Strings.KeyViewerKeys.Key.Input),
          name + ": the new key's rows show");
      }
      finally
      {
        _refresh = previous;
        panel.Dispose();
        images.Dispose();
        Object.DestroyImmediate(root);
        Call(events.GetComponent<EventSystem>(), "OnDisable");
        Object.DestroyImmediate(events);
        Object.DestroyImmediate(cameraRoot);
        texture.Release();
      }
    }

    // The shown one named so: a page left open keeps its controls, hidden.
    private static T Shown<T>(Transform root, string name) where T : Component =>
      root.GetComponentsInChildren<T>(false).FirstOrDefault(component => component.name == name);

    // Every shown row stands in the column, on screen, apart from the others, its words whole.
    private static void CheckKeyViewerRows(KeyViewerColumnPanel panel, Rect area, string what)
    {
      AssertNoScreenErrors(what);
      RectTransform root = panel.ToolRoot != null ? panel.ToolRoot : panel.Root;
      // A tool may reach further left than the rows (the font list); it ends where they end.
      Rect column = ScreenRectOf(panel.Root);
      if (panel.ToolRoot != null)
        column = Rect.MinMaxRect(Mathf.Min(column.xMin, ScreenRectOf(panel.ToolRoot).xMin), column.yMin, column.xMax, column.yMax);
      ScrollRect scroll = panel.Root.GetComponentInChildren<ScrollRect>(false);
      Rect visible = scroll != null && panel.ToolRoot == null ? ScreenRectOf(scroll.viewport) : ScreenRectOf(root);
      bool Outermost(Selectable control)
      {
        for (Transform parent = control.transform.parent; parent != null && parent != root; parent = parent.parent)
          if (parent.GetComponent<Selectable>() != null)
            return false;
        return true;
      }
      RectTransform[] rows = root.GetComponentsInChildren<Selectable>(false).Where(Outermost)
        .Select(control => (RectTransform)control.transform).ToArray();
      Assert(rows.Length >= 2, what + ": rows show: " + rows.Length);
      foreach (RectTransform row in rows)
      {
        Rect rect = ScreenRectOf(row);
        // A tool's controls reach a little past their tracks for their handles: on screen is what counts there.
        if (panel.ToolRoot == null)
          Assert(rect.xMin >= column.xMin - .5f && rect.xMax <= column.xMax + .5f, what + ": row stands in the column: " + PathOf(row) + " " + rect + " / " + column);
        else
          Assert(InsideScreen(rect), what + ": a tool's control is on screen: " + PathOf(row) + " " + rect);
        if (rect.Overlaps(visible))
          Assert(InsideScreen(rect) || panel.ToolRoot == null, what + ": row fits the screen: " + row.name + " " + rect);
      }
      Rect Inset(RectTransform row)
      {
        Rect rect = ScreenRectOf(row);
        return new Rect(rect.x + .5f, rect.y + .5f, rect.width - 1, rect.height - 1);
      }
      // A part's switch lies on its own row, inside it; nothing else meets.
      bool OnItsRow(RectTransform a, RectTransform b) =>
        (a.name == "Switch " + b.name && ScreenRectOf(b).Contains(ScreenRectOf(a).center))
        || (b.name == "Switch " + a.name && ScreenRectOf(a).Contains(ScreenRectOf(b).center));
      for (int i = 0; i < rows.Length; i++)
        for (int j = i + 1; j < rows.Length; j++)
          if (!OnItsRow(rows[i], rows[j]))
            Assert(!Inset(rows[i]).Overlaps(Inset(rows[j])), what + ": rows don't overlap: " + rows[i].name + " / " + rows[j].name);
      foreach (TextMeshProUGUI label in root.GetComponentsInChildren<TextMeshProUGUI>(false))
      {
        label.ForceMeshUpdate();
        Assert(!label.isTextTruncated, what + ": label fits: " + label.text + " width " + label.rectTransform.rect.width
          + " needs " + label.GetPreferredValues(label.text, 1000, 36).x);
      }
    }

    // The editing screen around the column: 16K's working copy, its counts, and what it was asked.
    private sealed class KeyViewerColumnFixture : IKeyViewerColumnContext, IKeyViewerColumnActions
    {
      public readonly HashSet<int> Pressed = new HashSet<int>();
      public readonly Dictionary<int, int> Counts = new Dictionary<int, int>();
      public int Steps;

      public KeyViewerColumnFixture(OverlayFonts fonts, OverlayImages images)
      {
        Fonts = fonts;
        Images = images;
        Viewers = KeyViewerFirstRun.Settings();
        Tab = Viewers.Tabs[0];
        Counts[2] = 1287;
      }

      public KeyViewerTab Tab { get; }
      public Vector2 PlaceNew(float width, float height) =>
        KeyViewerPlacement.Find(Tab, new Rect(0, 0, 960, 540), default, width, height, 1);
      public KeyViewerSettings Viewers { get; }
      public KeyViewerColumnSelection Selection { get; set; } = KeyViewerColumnSelection.None;
      public OverlayFonts Fonts { get; }
      public OverlayImages Images { get; }
      public bool ReduceMotion => true;
      public int CountOf(int key) => Counts.TryGetValue(key, out int count) ? count : 0;
      public string BindingOf(KeyCode key) => key.ToString().ToUpperInvariant();
      public void Edited(object mergeKey) => Steps++;
      public void ShowPressed(int key, bool pressed)
      {
        if (pressed) Pressed.Add(key); else Pressed.Remove(key);
      }
      public void SetCount(int key, int count) => Counts[key] = count;
      public void Added(KeyViewerColumnSelection added) => Selection = added;
    }
  }
}
