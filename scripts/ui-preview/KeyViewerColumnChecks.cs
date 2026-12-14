using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Infrastructure.Storage;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Images;
using Element.Presentation.OverlayEditor.KeyViewerEditor;
using Element.Presentation.OverlayEditor.KeyViewerEditor.Column;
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
    private static void RenderKeyViewerColumns()
    {
      foreach (SystemLanguage language in new[] { SystemLanguage.Korean, SystemLanguage.English })
      {
        string tag = language == SystemLanguage.Korean ? "ko" : "en";
        RenderKeyViewerColumn(language, "kv-column-" + tag);
        RenderKeyViewerScreenColumn(language, 1280, 720, "kv-screen-" + tag + "-720");
      }
      RenderKeyViewerScreenColumn(SystemLanguage.English, 760, 720, "kv-screen-en-narrow");
    }

    // The key viewer editor as players open it, its column mounted the way the layout editor mounts it.
    private static void RenderKeyViewerScreenColumn(SystemLanguage language, int width, int height, string name)
    {
      RDString.language = language;
      TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MAPLESTORY_OTF_BOLD SDF.asset");
      var settings = new ElementSettings { ReduceUiMotion = true, KeyViewers = KeyViewerFirstRun.Settings() };
      UiTheme.SetHighlight(settings.HighlightColor);
      var events = new GameObject("Viewer column events", typeof(EventSystem));
      Call(events.GetComponent<EventSystem>(), "OnEnable");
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
      KeyViewerColumn column = null;
      try
      {
        screen = new KeyViewerEditorScreen(root.transform, font, settings, _ => {},
          makeColumn: () => column = new KeyViewerColumn(new KeyViewerColumnServices
          {
            Fonts = () => fonts,
            Viewers = () => screen.Working,
            CountOf = key => screen.CountOf(key),
            SetCount = (key, count) => screen.SetCount(key, count),
            ReduceMotion = () => true,
          }),
          countOf: (tab, key) => saved.TryGetValue(tab + "/" + key, out int count) ? count : 0,
          setCount: (tab, key, count) => saved[tab + "/" + key] = count)
          { Viewport = new Vector2Int(width, height) };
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
        Shot("viewer");
        Assert(Words(panel.Root).Contains(L(language, "키뷰어 전체", "Whole viewer")), name + ": nothing picked shows the whole viewer");
        screen.Select(new[] { two });
        Shot("key");
        Assert(panel.ViewModel.Edit.KeyCount == 1 && Words(panel.Root).Contains("2"), name + ": a key picked on the screen shows its rows");
        Press(panel.Root.GetComponentsInChildren<Pressable>(false).First(button => button.name == "Count"));
        Shot("count");
        TMP_InputField presses = panel.Root.GetComponentsInChildren<TMP_InputField>(false)
          .Last(field => field.name == "Number " + L(language, "누른 횟수", "Presses"));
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
        Rect tool = ScreenRectOf(panel.ToolRoot), canvasArea = ScreenRectOf(ByName<RectTransform>(screen.Frame.Root.transform, "Viewer canvas"));
        Assert(tool.xMin >= canvasArea.xMax - .5f, name + ": the picker keeps right of the canvas: " + tool + " / " + canvasArea);
        screen.Escape();
        screen.Escape();
        Settle();
        Press(ByName<Pressable>(screen.Frame.Root.transform, "Key viewer editor done"));
        Settle();
        Assert(committed == true && saved[countKey] == 0, name + ": Done keeps the typed count");
      }
      finally
      {
        screen?.Dispose();
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(cameraRoot);
        Object.DestroyImmediate(texture);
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
        // One key: its rows, as ElementNote's sidebar has them.
        Assert(vm.Page.Value == (int)KeyViewerColumnPage.Rows, name + ": a picked key shows its rows");
        Frame("key");
        Assert(Words(panel.Root).Contains(L("입력", "Input")) && Words(panel.Root).Contains("2"), name + ": the input row shows the key it is bound to");

        Tap("Place");
        Frame("place");
        TMP_InputField x = Shown<TMP_InputField>(panel.Root, "Number X");
        Assert(x != null && x.text == key.X.ToString(), name + ": X shows the key's: " + (x != null ? x.text : "none"));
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
        panel.Root.GetComponentsInChildren<SliderDrag>(false).First(slider => slider.name == "Slider " + L("테두리 두께", "Border width")).Moved(.35f, true);
        Assert(key.Ghost.Style.BorderWidth == 7 && key.Style.BorderWidth != 7, name + ": the ghost's slider moves the ghost's border, not its key's: "
          + key.Ghost.Style.BorderWidth);
        Back();
        Back();

        // Recording the key's input.
        // The fixture has no keyboard to read: while waiting, the column isn't ticked.
        Press(Row("Input"));
        Settle();
        Assert(panel.Recording && panel.Typing && Words(panel.Root).Contains(L("키를 누르세요", "Press a key")), name + ": the input row waits for a key");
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
        screen.Selection = KeyViewerColumnSelection.OfStats(0);
        panel.Refresh();
        Frame("stat");

        // Nothing picked: the whole viewer.
        screen.Selection = KeyViewerColumnSelection.None;
        panel.Refresh();
        Frame("viewer");
        Tap("Viewer notes");
        Frame("viewer-notes");
        TMP_InputField speed = Shown<TMP_InputField>(panel.Root, "Number " + L("속도", "Speed"));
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
        Back();
        Tap("Add");
        Frame("add");
        int keys = screen.Tab.Keys.Count;
        Press(Row("Add key"));
        Assert(screen.Tab.Keys.Count == keys + 1 && screen.Selection.Keys.Count == 1 && screen.Selection.Keys[0] == keys,
          name + ": Add key adds one, and the canvas picks it");
        panel.Refresh();
        Settle();
        Assert(vm.Page.Value == (int)KeyViewerColumnPage.Rows && Words(panel.Root).Contains(L("입력", "Input")),
          name + ": the new key's rows show");
      }
      finally
      {
        _refresh = previous;
        panel.Dispose();
        images.Dispose();
        Object.DestroyImmediate(root);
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
