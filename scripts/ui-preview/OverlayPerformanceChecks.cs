using System;
using System.Linq;
using Element.Application.Settings;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Domain.Overlay.Defaults;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Infrastructure.Storage;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.KeyViewer;
using Element.Presentation.Overlay.Text;
using Element.Presentation.Overlay.Values;
using TMPro;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;

namespace Element.Editor
{
  public static partial class SettingsPreview
  {
    // Repeatable Mono workload. Keep timing separate from GC.Alloc sampling.
    private static void CheckOverlayPerformance()
    {
      var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MAPLESTORY_OTF_BOLD SDF.asset");
      var settings = new ElementSettings();
      SettingsMigrator.Migrate(settings);
      var catalog = new OverlayFontCatalog(
        _fonts,
        new PreviewFontPicker(VerdanaFile),
        Debug.LogWarning,
        (action, exception) => Debug.LogException(exception)
      );
      using var fonts = new OverlayFonts(font, font.material, catalog, catalog);
      using var host = new OverlayCanvasHost();
      host.SetFonts(fonts);
      host.ConfigureLayouts(settings.OverlayLayouts);
      host.SetVisible(true);
      host.ApplyLayouts();
      Settle();
      Assert(host.LayoutTargets.Count > 0, "Performance fixture has default elements");
      Debug.Log("ELEMENT_PERF targets=" + host.LayoutTargets.Count);
      int frame = 0;
      var values = new OverlayValues();
      var clock = new ClockValues(values);
      MeasureLoop("calibration", () => GC.KeepAlive(new byte[128]), 512);
      MeasureLoop("clock", () => clock.Tick(++frame));
      MeasureLoop("same-frame clock", () => clock.Tick(frame));
      MeasureLoop("idle canvas", host.Tick);
      MeasureLoop("storage", host.Storages.Step);
      MeasureLoop("value stamps", () => values.ChangedSince(values.Stamp - 1));
      MeasureLoop(
        "advancing frame",
        () =>
        {
          host.Tick(++frame);
        }
      );
      var clockBit = OverlayValueCatalog.Bit(OverlayValueId.Clock);
      foreach (var target in host.LayoutTargets)
        if (target is OverlayElementTarget element)
          MeasureLoop("clock target " + target.Id, () => element.Refresh(clockBit, false), 512);
      var count = new System.Text.StringBuilder(24);
      int combo = 0;
      MeasureLoop(
        "combo",
        () =>
        {
          combo = (combo + 1) % 9999;
          host.Values.Set(OverlayValueId.Combo, count.Clear().AppendInt(combo), combo);
          host.Tick();
        },
        1000
      );
      CheckFormulaSizes(host);
      MeasureStorages();
      MeasureMovingNotes();
    }

    private static void MeasureMovingNotes()
    {
      var mesh = new KeyViewerNoteMesh();
      var paint = new KeyViewerNotePaint(
        new KeyViewerNoteStyle
        {
          Opacity = 80,
          Radius = 1,
          Glow = true,
          GlowSize = 10,
          BorderWidth = 1,
          BorderOpacity = 0,
        }
      );
      var tracks = Enumerable
        .Range(0, 16)
        .Select(i => new KeyViewerTrack(new Vector2(30 + i * 71, 330), new Vector2(0, -1), 300, 65))
        .ToArray();
      int frame = 0;
      void Draw()
      {
        mesh.Clear();
        for (int i = 0; i < 300; i++)
        {
          float near = (i * 7 + frame * 3) % 280;
          mesh.Add(tracks[i % tracks.Length], paint, near, near + 15, false, 50, 0, 1);
        }
        frame++;
      }
      MeasureLoop("CPU notes", Draw, 64);
      Assert(mesh.Drawn == 300 && mesh.Positions.Count == mesh.Colors.Count, "All moving notes fit the CPU mesh");
    }

    private static void CheckFormulaSizes(OverlayCanvasHost host)
    {
      var target = host.LayoutTargets.OfType<TextOverlayElement>().Single(t => t.Id == "combo");
      var tmp = Field<TextMeshProUGUI>(target, "_text");
      var count = new System.Text.StringBuilder(12);
      var bit = OverlayValueCatalog.Bit(OverlayValueId.Combo);
      void Update(int value)
      {
        host.Values.Set(OverlayValueId.Combo, count.Clear().AppendInt(value), value);
        target.Refresh(bit);
      }
      var pulse = OverlayTextRun.Literal("1024", new OverlayColorSettings());
      pulse.SizeFormula = "if(all({combo}>=100);87;78)";
      target.Settings.Text.Runs = new() { pulse };
      target.Apply();
      int step = 0;
      MeasureLoop("pulse size", () => Update(99 + (step++ & 1)), 1000);
      Update(99);
      string pulseText = tmp.text;
      var smallBounds = tmp.GetPreferredValues();
      Update(100);
      Assert(ReferenceEquals(pulseText, tmp.text), "A whole-text pulse reuses its existing text");
      var bigBounds = tmp.GetPreferredValues();
      Assert(bigBounds.x > smallBounds.x && bigBounds.y > smallBounds.y, "The pulse still changes the fitted size");
      // Compare the live TMP geometry with the original size tags at fractional
      // scales, including mixed fonts and an explicit second line.
      foreach (string words in new[] { "1024", "퍼펙트 24", "100\n9" })
      foreach (string amount in new[] { "14.18", "25", "78", "87", "131.75" })
      {
        var sample = OverlayTextRun.Literal(words, new OverlayColorSettings());
        sample.SizeFormula = "if(all({combo}>=100);" + amount + ";40)";
        target.Settings.Text.Runs = new() { sample };
        target.Apply();
        Update(100);
        tmp.ForceMeshUpdate();
        Assert(tmp.textInfo.characterCount > 0, "The size test draws glyphs");
        var pulseBounds = tmp.textBounds;
        var preferred = tmp.GetPreferredValues();
        string size = tmp.fontSize.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string richText = tmp.text;
        tmp.fontSize = OverlayElementDefaults.TextSize;
        tmp.text = $"<size={size}>" + richText + "</size>";
        tmp.ForceMeshUpdate();
        Assert(
          (tmp.GetPreferredValues() - preferred).sqrMagnitude < .0001f,
          "Pulse and size tags have the same preferred size for " + words + " at " + size
        );
        Assert(
          (tmp.textBounds.center - pulseBounds.center).sqrMagnitude < .0001f
            && (tmp.textBounds.size - pulseBounds.size).sqrMagnitude < .0001f,
          "Pulse and size tags have the same glyph bounds for " + words + " at " + size
        );
      }
      var leading = OverlayTextRun.Literal("Hits ", new OverlayColorSettings());
      var trailing = OverlayTextRun.Literal("x", new OverlayColorSettings());
      trailing.SizeFormula = "if(all({combo}>=100);60;40)";
      target.Settings.Text.Runs = new() { leading, trailing };
      target.Apply();
      Assert(tmp.fontSize == OverlayElementDefaults.TextSize, "A multi-run edit restores the original font size");
      Update(98);
      string small = tmp.text;
      Update(99);
      Assert(ReferenceEquals(tmp.text, small), "A stable size preserves the existing TMP text");
      Update(100);
      Assert(tmp.text != small && tmp.text.Contains("Hits "), "A size change in a later run replaces the rich text");
      Update(20);
      Assert(tmp.text == small, "A pulse returning to its initial size recomposes the text");
      leading.Value = "combo";
      target.Apply();
      Update(21);
      Assert(target.Words.Contains("21"), "Text and size can depend on the same value");
      Update(22);
      Assert(target.Words.Contains("22"), "A steady conditional size must not swallow changes in text");
    }

    private static void MeasureStorages()
    {
      var values = new OverlayValues();
      var storages = new OverlayStorages(values);
      var buffer = new System.Text.StringBuilder(32);
      var key = new OverlayStorageSettings { Key = "@perf|key", Initial = "key(\"J\")" };
      storages.Configure(new() { key });
      var reference = OverlayVariable.Parse("{@perf|key}");
      Assert(
        OverlayVariableEvaluator.TryAppendText(buffer.Clear(), reference, values) && buffer.ToString() == "J",
        "Stored key is displayed in the measurement"
      );
      MeasureLoop("stored key", () => OverlayVariableEvaluator.TryAppendText(buffer.Clear(), reference, values));

      void Rule(string name, string first, string second)
      {
        var settings = new OverlayStorageSettings
        {
          Key = "@perf|rule",
          Initial = first,
          Rules =
          {
            new OverlayStorageRule { When = "true", Value = $"if(all({{combo}}=1);{first};{second})" },
          },
        };
        storages.Configure(new() { settings });
        int combo = 0;
        void Change()
        {
          combo ^= 1;
          values.Set(OverlayValueId.Combo, buffer.Clear().AppendInt(combo), combo);
          storages.Step();
        }
        Change();
        storages.MarkSaved();
        storages.Step();
        Assert(!storages.HasUnsavedValues, "Stable " + name);
        Change();
        Assert(storages.HasUnsavedValues && settings.Current != null, "Changing " + name);
        MeasureLoop("steady " + name, storages.Step, 1000);
        MeasureLoop("changing " + name, Change, 1000);
      }
      Rule("number", "1", "2");
      Rule("text", "\"Perfect\"", "\"Miss\"");
      Rule("color", "#F9CB51", "#FF3A63");
      Rule("list", "list(1;\"Combo\";#F9CB51)", "list(2;\"Combo\";#F9CB51)");
      Rule("points", "list(at(Auto);at(Top))", "list(at(Center);at(TopLeft))");
      storages.Configure(new());
    }

    private static void MeasureLoop(string name, Action body, int n = 4096)
    {
      for (int i = 0; i < 250; i++)
        body();
      const int capacity = 64000;
      using var recorder = ProfilerRecorder.StartNew(
        ProfilerCategory.Memory,
        "GC.Alloc",
        capacity,
        ProfilerRecorderOptions.CollectOnlyOnCurrentThread
      );
      for (int i = 0; i < n; i++)
        body();
      recorder.Stop();
      long allocations = 0;
      for (int i = 0; i < recorder.Count; i++)
        allocations += recorder.GetSample(i).Count;
      if (!recorder.Valid || recorder.Count >= capacity)
        allocations = -1;
      var times = new double[7];
      var timer = new System.Diagnostics.Stopwatch();
      for (int run = 0; run < times.Length; run++)
      {
        timer.Restart();
        for (int i = 0; i < n; i++)
          body();
        timer.Stop();
        times[run] = timer.Elapsed.TotalMilliseconds * 1000 / n;
      }
      Array.Sort(times);
      Debug.Log($"ELEMENT_PERF {name}: {times[3]:F3} us, {allocations} allocations / {n}");
      if (name == "calibration")
        Assert(allocations == n, "Known allocations to validate profiler");
      if (
        name
          is "clock"
            or "same-frame clock"
            or "idle canvas"
            or "advancing frame"
            or "stored key"
            or "CPU notes"
            or "pulse size"
        || name.StartsWith("steady ", StringComparison.Ordinal)
        || name.StartsWith("changing ", StringComparison.Ordinal)
      )
        Assert(allocations == 0, name + " must not allocate after warm-up");
    }
  }
}
