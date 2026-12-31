using System;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.KeyViewer;
using UnityEngine;
using Clock = System.Diagnostics.Stopwatch;

namespace Element.Editor
{
  // UI_PREVIEW_ONLY=rain ./scripts/run.sh ui-check
  public static partial class SettingsPreview
  {
    // Read real canvas pixels from a full-length hold and a separate ghost tap. The GPU uses the
    // same style rows after idle, a layout change and a reversal, even if the note list is unchanged.
    private static void CheckRainPixels(RectTransform overlay, OverlayCanvasHost host, Camera camera, RenderTexture target, bool gpu)
    {
      var tab = new KeyViewerTab { Id = "rain-pixels" };
      var key = new KeyViewerKey { Id = "X", Binding = "X", Width = 80 };
      tab.Keys.Add(key);
      key.Note.Color = new Color(.5f, .25f, .1f);
      key.Note.Opacity = 80;
      key.Note.Glow = true;
      key.Note.GlowSize = 12;
      key.Note.GlowOpacity = 70;
      key.Ghost.Enabled = true;
      key.Ghost.Binding = "Y";
      key.Ghost.Note.Color = Color.cyan;
      key.Ghost.Note.Opacity = 100;
      key.Ghost.Note.OffsetX = 120;
      var notes = new KeyViewerNoteSettings { Speed = 300, TrackHeight = 240, FadeTop = 0, ReverseFadeBottom = 0 };
      using var view = new KeyViewerDrawing(overlay, host.Fonts, host.Images, gpu ? host.ViewerRainShader : null);
      var play = new KeyViewerPlay(tab, notes);
      view.Show(tab, notes, 0);
      view.Root.anchoredPosition = new Vector2(140, -100);
      play.Press("X", 0);
      void Tick(double now)
      {
        play.Advance(now);
        view.Tick(play);
        Canvas.ForceUpdateCanvases();
      }

      Tick(1);
      Color center = ViewerPaint(view, camera, target, 40, -120);
      Assert(Mathf.Abs(center.r - .68f) < .02f && Mathf.Abs(center.g - .34f) < .02f
        && Mathf.Abs(center.b - .136f) < .02f, "the glow adds color inside its note: " + center);
      Color glow = ViewerPaint(view, camera, target, 84, -120);
      Assert(glow.r > camera.backgroundColor.r + .05f && glow.r < .4f, "the outer glow fades: " + glow);
      int held = view.NotesDrawnVersion;
      Tick(1.1);
      Tick(1.2);
      Assert(view.NotesDrawnVersion == held, "stationary holds do not rebuild their canvas");

      Tap(play, "Y", 1.3, 1.5);
      Tick(1.6);
      Color ghost = ViewerPaint(view, camera, target, 160, -60);
      Assert(view.NotesDrawn == 2 && ghost.r < .05f && ghost.g > .95f && ghost.b > .95f,
        "the ghost has its own color and offset: " + ghost);
      Tick(2.4);
      Assert(view.NotesDrawn == 1, "the ghost disappears without disturbing the hold");

      key.Note.Glow = false;
      key.Note.Gradient = true;
      key.Note.GradientTop = Color.red;
      key.Note.GradientBottom = Color.blue;
      key.Note.Opacity = 100;
      key.Note.BorderSide = KeyViewerNoteBorderSide.Vertical;
      key.Note.BorderColor = Color.green;
      key.Note.BorderWidth = 8;
      notes.Reverse = true;
      notes.ReverseFadeTop = 36;
      view.Show(tab, notes, 0);
      Tick(2.5);
      Color top = ViewerPaint(view, camera, target, 40, -190);
      Color bottom = ViewerPaint(view, camera, target, 40, -4);
      Color side = ViewerPaint(view, camera, target, 4, -120);
      Color faded = ViewerPaint(view, camera, target, 40, -236);
      Assert(top.r > .7f && bottom.b > .9f && side.g > .9f && faded.r < .3f,
        $"reverse keeps the gradient, fades and vertical border ({top}, {bottom}, {side}, {faded})");
      play.Release("X", 2.5);
      Tick(3.5);
      Assert(view.NotesDrawn == 0 && ViewerPaint(view, camera, target, 40, -120).r < .15f,
        "the last released note clears its mesh");
      int empty = view.NotesDrawnVersion;
      Tick(4);
      Assert(view.NotesDrawnVersion == empty, "empty tracks stay idle");
      CheckRainEdges(overlay, host, camera, target, gpu);
    }

    // Hold the same notes through live AA changes, including two 50px lanes 54px apart.
    private static void CheckRainEdges(RectTransform overlay, OverlayCanvasHost host, Camera camera, RenderTexture target, bool gpu)
    {
      var tab = new KeyViewerTab { Id = "rain-edges" };
      void Add(string binding, float x, float rotation)
      {
        var key = new KeyViewerKey { Id = binding, Binding = binding, X = x, Width = 50, Height = 50, Rotation = rotation };
        key.Note.AutoYCorrection = false;
        key.Note.Opacity = 100;
        key.Note.Radius = 6;
        key.Note.Color = Color.blue;
        key.Note.BorderWidth = 5;
        key.Note.BorderColor = Color.green;
        tab.Keys.Add(key);
      }
      Add("A", 0, 0);
      Add("B", 54, 0);
      tab.Keys[1].Note.BorderSide = KeyViewerNoteBorderSide.Vertical;
      Add("C", 140, 90);
      Add("D", 480, 45);
      var notes = new KeyViewerNoteSettings { Speed = 300, TrackHeight = 240, FadeTop = 0 };
      using var view = new KeyViewerDrawing(overlay, host.Fonts, host.Images, gpu ? host.ViewerRainShader : null);
      var play = new KeyViewerPlay(tab, notes);
      view.Show(tab, notes, 0);
      view.Root.anchoredPosition = new Vector2(140, -100);
      foreach (var key in tab.Keys)
        play.Press(key.Binding, 0);
      play.Advance(.5);
      Color Read(float x, float y) => ViewerPaint(view, camera, target, x, y);
      int saved = QualitySettings.antiAliasing;
      try
      {
        foreach (int samples in new[] { 4, 0, 2, 8 })
        {
          QualitySettings.antiAliasing = samples;
          view.Tick(play);
          Canvas.ForceUpdateCanvases();
          string label = $"rain gpu={gpu} samples={samples}";
          for (int x = 44; x <= 59; x++)
          {
            Color pixel = Read(x, -80);
            bool expected = x == 44 || x == 59 ? pixel.b > .98f
              : x >= 50 && x < 54 ? pixel.g < .16f && pixel.b < .19f : pixel.g > .98f;
            Assert(expected, $"{label} straight side at {x}: {pixel}");
          }
          Assert(Read(270, 0).g < .16f && Read(270, 5).g > .98f && Read(270, 6).b > .98f,
            label + " horizontal sides stay sharp");
          Color end = Read(25, -150);
          Color corner = Read(4, -150);
          Color diagonal = Read(593, -27);
          Assert(samples == 0 ? end.g < .16f : end.g > .3f && end.g < .8f, label + " moving end " + end);
          Assert(samples == 0 ? corner.g < .16f : corner.g > .2f && corner.g < .8f, label + " rounded corner " + corner);
          Assert(Read(50, -144).g < .16f && Read(49, -144).g > .95f,
            label + " rounded corner stays within the straight side");
          Assert(samples == 0 ? diagonal.g < .16f : diagonal.g > .3f && diagonal.g < .8f,
            label + " tilted side " + diagonal);
          view.Root.anchoredPosition = new Vector2(140.25f, -100);
          Assert(Read(49, -80).g > .98f && Read(50, -80).g < .16f, label + " fractional placement");
          view.Root.anchoredPosition = new Vector2(140, -100);
        }
      }
      finally
      {
        QualitySettings.antiAliasing = saved;
      }
    }

    private static void MeasureRain(RectTransform overlay, OverlayCanvasHost host, KeyViewerTab hand,
      KeyViewerSettings settings, Camera camera, RenderTexture target)
    {
      foreach (bool gpu in new[] { false, true })
      foreach (bool styled in new[] { false, true })
      foreach (int count in new[] { 16, 64, 192, 512, 2048 })
      {
        var layout = hand.Clone();
        for (int i = 0; i < layout.Keys.Count; i++)
        {
          var note = layout.Keys[i].Note;
          note.Glow = styled;
          if (!styled) continue;
          note.Gradient = true;
          note.GradientTop = Color.Lerp(new Color(.15f,.55f,1), new Color(1,.32f,.19f), i / 15f);
          note.GradientBottom = note.Color;
          note.Radius = 2 + i % 6;
          note.BorderWidth = 1 + i % 3;
          note.BorderOpacity = 70;
          note.GlowSize = 5 + i;
        }

        using var view = new KeyViewerDrawing(overlay, host.Fonts, host.Images, gpu ? host.ViewerRainShader : null);
        view.Show(layout, settings.Notes, settings.Padding);
        view.Root.anchoredPosition = new Vector2(40, -40);
        var play = new KeyViewerPlay(layout, settings.Notes);
        for (int i = 0; i < count; i++)
        {
          double press = .43 + .55 * i / count;
          double duration = (0.16 + .68 * ((i * 37) % 29) / 29) * .55 * 16 / count;
          Tap(play, layout.Keys[i % 16].Binding, press, press + duration);
        }
        var cover = new KeyViewerRainCover();
        var runs = new ViewerCoverRuns();
        var matrix = Matrix4x4.Translate(new Vector3(40, 1040, 0));
        const int frames = 61;
        var advance = new long[frames];
        var draw = new long[frames];
        var canvas = new long[frames];
        var total = new long[frames];
        var trace = new long[frames];
        long bytes = 0;
        for (int i = -12; i < frames; i++)
        {
          long before = GC.GetAllocatedBytesForCurrentThread();
          long start = Clock.GetTimestamp();
          play.Advance(1 + (i + 12) * .0004);
          long a = Clock.GetTimestamp();
          view.Tick(play);
          long b = Clock.GetTimestamp();
          Canvas.ForceUpdateCanvases();
          long c = Clock.GetTimestamp();
          long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
          // Optional screen surfaces use the note contours. Time them separately.
          runs.Reset(0, 0, 1920, 1080);
          for (int g = 0; g < view.NoteMeshes; g++)
          {
            var graphic = view.NotesGraphics[g];
            if (graphic.Rain != null)
              graphic.Rain.Trace(cover, matrix, 1080, runs);
            else
              ViewerDrawingCover.Trace(graphic.Notes, matrix, 1080, runs);
          }
          long d = Clock.GetTimestamp();
          if (i < 0) continue;
          bytes += allocated;
          advance[i] = a - start;
          draw[i] = b - a;
          canvas[i] = c - b;
          total[i] = c - start;
          trace[i] = d - c;
        }
        int vertices = 0;
        foreach (var graphic in view.NotesGraphics)
          vertices += graphic.canvasRenderer.GetMesh().vertexCount;
        double Ms(long[] ticks, int index = 30)
        {
          Array.Sort(ticks);
          return ticks[index] * 1000d / Clock.Frequency;
        }
        string style = styled ? "styled" : "plain";
        string renderer = gpu ? "shader" : "fallback";
        Debug.Log($"KV_RAIN {renderer} {style} {count} notes={view.NotesDrawn} vertices={vertices} meshes={view.NoteMeshes} " +
          $"advance={Ms(advance):F4} draw={Ms(draw):F4} canvas={Ms(canvas):F4} total={Ms(total):F4} p95={Ms(total,57):F4} cover={Ms(trace):F4} bytes={bytes}");
        Assert(view.NotesDrawn == count, "all varied notes drawn");
        Assert(runs.Count > 0, "rain still masks the native layers below it");
        if (gpu)
          Assert(vertices == count * 4 && view.NoteMeshes == 1, "all rain shares one mesh with four corners per note");
        else if (count == 2048 && styled)
          Assert(view.NoteMeshes > 1, "the fallback still splits oversized meshes");
        Assert(bytes == 0, "no per-frame allocations while raining: " + bytes);
        if (count == 64 || count == 192)
          Frame(camera, target, "rain-" + renderer + "-" + style + "-" + count);
      }
      MeasureRainInput(overlay, host, hand, settings, camera, target);
    }

    // Continuous input changes the boxes, counts and KPS too. Include a second, synchronous
    // measurement through camera rendering and a one-pixel readback, separate from CPU timings.
    private static void MeasureRainInput(RectTransform overlay, OverlayCanvasHost host, KeyViewerTab hand,
      KeyViewerSettings settings, Camera camera, RenderTexture target)
    {
      var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
      var previous = RenderTexture.active;
      try
      {
        foreach (bool gpu in new[] { false, true })
        {
          var tab = hand.Clone();
          for (int i = 0; i < tab.Keys.Count; i++)
          {
            var key = tab.Keys[i];
            key.Rotation = (i % 5 - 2) * 3;
            key.Note.Glow = i % 3 != 0;
            key.Note.GlowSize = 5 + i;
            key.Note.BorderSide = (KeyViewerNoteBorderSide)(i % 3);
            key.Note.BorderOpacity = 70;
            key.Note.Radius = 1 + i % 6;
            key.Note.Gradient = true;
            key.Note.GradientTop = Color.HSVToRGB(i / 16f, .7f, .9f);
            key.Note.GradientBottom = key.Note.Color;
          }
          using var view = new KeyViewerDrawing(overlay, host.Fonts, host.Images, gpu ? host.ViewerRainShader : null);
          var play = new KeyViewerPlay(tab, settings.Notes);
          view.Show(tab, settings.Notes, settings.Padding);
          view.Root.anchoredPosition = new Vector2(80, -80);
          var release = new int[16];
          const int frames = 121;
          var cpu = new long[frames];
          var sync = new long[frames];
          long bytes = 0;
          for (int f = 1; f <= 240 + frames; f++)
          {
            double now = f / 240d;
            long before = GC.GetAllocatedBytesForCurrentThread();
            long start = Clock.GetTimestamp();
            for (int i = 0; i < 16; i++)
              if (release[i] == f)
                play.Release(tab.Keys[i].Binding, now);
            int lane = (f * 7) % 16;
            play.Press(tab.Keys[lane].Binding, now);
            release[lane] = f + 1 + (f * 37) % 14;
            play.Advance(now);
            view.Tick(play);
            Canvas.ForceUpdateCanvases();
            long elapsed = Clock.GetTimestamp() - start;
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            if (f <= 230) continue;
            camera.Render();
            RenderTexture.active = target;
            pixel.ReadPixels(new Rect(200, 750, 1, 1), 0, 0, false);
            if (f <= 240) continue;
            cpu[f - 241] = elapsed;
            sync[f - 241] = Clock.GetTimestamp() - start;
            bytes += allocated;
          }
          Array.Sort(cpu);
          Array.Sort(sync);
          double ms = 1000d / Clock.Frequency;
          string path = gpu ? "shader" : "fallback";
          Debug.Log($"KV_RAIN input {path} notes={view.NotesDrawn} cpu={cpu[60]*ms:F4} p95={cpu[114]*ms:F4} " +
            $"renderSync={sync[60]*ms:F4} sync95={sync[114]*ms:F4} bytes={bytes}");
          Assert(view.NotesDrawn > 150 && view.NotesDrawn < 180, "continuous diverse input stays on screen");
          Assert(bytes == 0, "live inputs and animated counts allocate nothing: " + bytes);
        }
      }
      finally
      {
        RenderTexture.active = previous;
        UnityEngine.Object.DestroyImmediate(pixel);
      }
    }
  }
}
