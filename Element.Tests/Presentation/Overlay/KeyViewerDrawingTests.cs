using System;
using System.Linq;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.Overlay.KeyViewer;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Presentation.Overlay;

/// <summary>
/// The parts of a key viewer's drawing that need no Unity: the count's bounce,
/// key labels, where labels and counts sit, and the notes' mesh, which is
/// built every frame without allocating.
/// </summary>
internal static class KeyViewerDrawingTests
{
  [Suite("key viewer drawing: bounce, labels, count places and an allocation-free note mesh")]
  public static void Run()
  {
    Bounce();
    Labels();
    CountPlaces();
    NoteShape();
    NoteColorsAndFades();
    NoteGlowAndBorder();
    NoteMirrors();
    NotesWithoutAllocating();
  }

  private static void Bounce()
  {
    // Reference values of CSS cubic-bezier, solved by bisection.
    Equal(.4534f, KeyViewerBounce.Ease(.25f, .25f, .46f, .45f, .94f), .002f, "ease-out at a quarter");
    Equal(.7713f, KeyViewerBounce.Ease(.5f, .25f, .46f, .45f, .94f), .002f, "ease-out halfway");
    Equal(1.0874f, KeyViewerBounce.Ease(.5f, .34f, 1.56f, .64f, 1f), .002f, "overshoot past the end halfway");
    KeyViewerCounterStyle style = new() { Animated = true };
    Equal(1.1f, KeyViewerBounce.Scale(style, 10, 10), 1e-4f, "the count jumps to its scale when it goes up");
    Equal(1f, KeyViewerBounce.Scale(style, 10.3, 10), 1e-4f, "and is back after the duration");
    Check(KeyViewerBounce.Scale(style, 10.15, 10) is > 1f and < 1.1f, "and on its way back between");
    Check(
      !KeyViewerBounce.Bouncing(style, 10.31, 10) && KeyViewerBounce.Bouncing(style, 10.01, 10),
      "bouncing only during the duration"
    );
    style.Animated = false;
    Check(
      KeyViewerBounce.Scale(style, 10, 10) == 1 && !KeyViewerBounce.Bouncing(style, 10, 10),
      "no bounce when it is off"
    );
    Check(KeyViewerBounce.Scale(new KeyViewerCounterStyle { Animated = true }, 1, -1) == 1, "never counted: no bounce");
  }

  private static void Labels()
  {
    Equal("LCtrl", KeyViewerKeyNames.Display("LEFT CTRL"));
    Equal("=", KeyViewerKeyNames.Display("EQUALS"));
    Equal("RAlt", KeyViewerKeyNames.Display("21"));
    Equal("\\", KeyViewerKeyNames.Display("BACKSLASH"));
    Equal("Q", KeyViewerKeyNames.Display("Q"));
    Equal("LShift+J", KeyViewerKeyNames.Display("LEFT SHIFT+J"));
    Equal("Q|[", KeyViewerKeyNames.Display("Q|SQUARE BRACKET OPEN"));
    Equal("+", KeyViewerKeyNames.Display("+"));
  }

  private static void CountPlaces()
  {
    Rect content = new(3, 3, 59, 59);
    Vector2 label = new(20, 24),
      count = new(10, 19);
    // the default-run keys: count on top, both in the middle, 6 apart.
    KeyViewerCounterLayout.Inside(
      content,
      KeyViewerCounterSide.Top,
      KeyViewerCounterArrangement.Center,
      6,
      label,
      count,
      out Rect l,
      out Rect c
    );
    Equal(3 + (59 - 49) / 2f, c.y, 1e-3f, "the count starts the centered column");
    Equal(c.yMax + 6, l.y, 1e-3f, "the label follows the gap");
    Equal(content.center.x, l.center.x, 1e-3f, "both are centered across");
    // The KPS box: label left, count right, each the gap from the ends.
    KeyViewerCounterLayout.Inside(
      new Rect(0, 0, 561, 35),
      KeyViewerCounterSide.Right,
      KeyViewerCounterArrangement.Between,
      6,
      label,
      count,
      out l,
      out c
    );
    Check(
      l.x == 6 && c.xMax == 555 && Math.Abs(c.center.y - 17.5f) < 1e-3f,
      "between puts them at the ends: " + l + " " + c
    );
    Rect box = new(100, 100, 60, 60);
    Rect top = KeyViewerCounterLayout.Outside(box, KeyViewerCounterSide.Top, 6, count);
    Check(
      top.yMax == 94 && top.width == 60 && top.center.x == 130,
      "outside above: the gap above, as wide as the box: " + top
    );
    Rect right = KeyViewerCounterLayout.Outside(box, KeyViewerCounterSide.Right, 6, count);
    Check(right.x == 166 && Math.Abs(right.center.y - 130) < 1e-3f, "outside right: " + right);
  }

  private static readonly KeyViewerTrack Track = new(new Vector2(100, 400), new Vector2(0, -1), 300, 50);

  private static void NoteShape()
  {
    KeyViewerNoteMesh mesh = new();
    KeyViewerNotePaint flat = new(new KeyViewerNoteStyle { Opacity = 80, Radius = 0 });
    mesh.Add(Track, flat, 0, 100, false, 0, 0, 1);
    Check(
      mesh.Drawn == 1 && mesh.Positions.Count == 8,
      "a plain note has two hard sides and four rows for its soft ends, " + mesh.Positions.Count
    );
    Check(mesh.Triangles.Count == 3 * 6, "three cells of two triangles");
    // Row 1 is the near end (s = 0), column 0 the left edge (c = -25): (75, 400) → (75, -400).
    Vector3 corner = mesh.Positions[2];
    Check(
      Math.Abs(corner.x - 75) < 1e-3f && Math.Abs(corner.y + 400) < 1e-3f,
      "positions follow the track, y up: " + corner
    );
    Check(mesh.Colors[2].a == 204 && mesh.Colors[5].a == 204, "the note's edge has its opacity");
    Check(mesh.Colors[0].a == 0 && mesh.Colors[7].a == 0, "the soft ends outside are clear");
    mesh.Clear();
    mesh.Add(Track, flat, 0, 100, false, 0, 0, 0);
    Check(mesh.Positions.Count == 4 && mesh.Colors.All(c => c.a == 204), "no feather with AA off");
    // Culled past the track, nothing for an invisible style.
    mesh.Clear();
    mesh.Add(Track, flat, 300, 400, false, 0, 0, 1);
    mesh.Add(Track, new KeyViewerNotePaint(new KeyViewerNoteStyle { Opacity = 0 }), 0, 100, false, 0, 0, 1);
    mesh.Add(Track, new KeyViewerNotePaint(new KeyViewerNoteStyle { Enabled = false }), 0, 100, false, 0, 0, 1);
    Check(mesh.Drawn == 0 && mesh.Positions.Count == 0, "notes past the track or without a body draw nothing");
    KeyViewerNotePaint rounded = new(new KeyViewerNoteStyle { Opacity = 80, Radius = 2 });
    mesh.Add(Track, rounded, 0, 100, false, 0, 0, 1);
    Check(mesh.Positions.Count == 48, "rounded corners add lines where they end: " + mesh.Positions.Count);
    Check(mesh.Colors[8 + 2].a < 204 / 2, "a rounded corner fades its corner point");
    Check(mesh.Colors[16 + 2].a == 204 && mesh.Colors[8 + 3].a == 204, "and only its corner");
    Check(mesh.Positions[17].x == mesh.Positions[18].x && mesh.Colors[17].a == 0, "the side has no alpha ramp");
    mesh.Clear();
    mesh.Add(Track, rounded, 0, 100, false, 0, 0, 0);
    Check(mesh.Colors.All(c => c.a == 204) && mesh.Positions[0].x == 77, "AA off keeps a hard rounded corner");
  }

  private static void NoteColorsAndFades()
  {
    KeyViewerNoteMesh mesh = new();
    KeyViewerNotePaint gradient = new(
      new KeyViewerNoteStyle
      {
        Gradient = true,
        GradientTop = Color.red,
        GradientBottom = Color.blue,
        Opacity = 100,
        Radius = 0,
      }
    );
    // The color runs from the far end (top) to the key (bottom) along the track, not the note.
    mesh.Add(Track, gradient, 100, 150, false, 0, 0, 1);
    Color32 near = mesh.Colors[2];
    Check(Math.Abs(near.r - 85) <= 1 && Math.Abs(near.b - 170) <= 1, "a third up the track: " + near);
    // Fades: the far end fades out over 50, its alpha reaches 0 at the track's end.
    mesh.Clear();
    mesh.Add(Track, gradient, 200, 300, false, 50, 0, 1);
    int rows = mesh.Positions.Count / 2;
    Check(rows == 5, "a fade adds a row where it starts: " + rows);
    Check(mesh.Colors[(rows - 2) * 2].a == 0, "the note is clear at the track's far end");
    Check(mesh.Colors[2 * 2].a == 255, "and whole before the fade starts");
    // Reversed, the key is at the track's end: a fade at the key clears the end there.
    mesh.Clear();
    mesh.Add(Track, gradient, 250, 300, true, 0, 50, 1);
    Color32 keyEnd = mesh.Colors[mesh.Positions.Count - 4];
    Check(keyEnd.a == 0, "reversed, the key's end fades");
    Check(keyEnd.b > 250 && keyEnd.r < 5, "reversed, the key's end has the bottom color: " + keyEnd);
  }

  private static void NoteGlowAndBorder()
  {
    KeyViewerNoteMesh mesh = new();
    KeyViewerNotePaint glow = new(
      new KeyViewerNoteStyle
      {
        Opacity = 80,
        Radius = 0,
        Glow = true,
        GlowSize = 20,
        GlowOpacity = 50,
        BorderWidth = 3,
        BorderColor = Color.red,
        BorderOpacity = 100,
      }
    );
    mesh.Add(Track, glow, 0, 100, false, 0, 0, 1);
    int columns = 12;
    Check(mesh.Positions.Count % columns == 0, "glow, sharp edge and border lines across: " + mesh.Positions.Count);
    int row = (mesh.Positions.Count / columns) / 2;
    Color32 reach = mesh.Colors[row * columns];
    Color32 middle = mesh.Colors[row * columns + 1];
    Color32 border = mesh.Colors[row * columns + 3];
    Color32 body = mesh.Colors[row * columns + 5];
    Check(reach.a == 0, "the glow is gone at its reach");
    // Halfway out the glow is a quarter strong, scaled by the note's opacity: .5 × .8 × .25.
    Check(Math.Abs(middle.a - 26) <= 1, "the glow falls with the square of the distance: " + middle.a);
    // A full red border plus 50% white glow at 80% opacity. Clamp the combined alpha, keep the added light.
    Check(
      border.r == 255 && Math.Abs(border.g - 102) <= 1 && border.g == border.b && border.a == 255,
      "the border keeps both its red and the glow: " + border
    );
    Check(body.a == 255 && body.g > 200, "inside, the glow adds to the body: " + body);

    mesh.Clear();
    Color orange = new(186 / 255f, 113 / 255f, 43 / 255f);
    mesh.Add(
      Track,
      new KeyViewerNotePaint(
        new KeyViewerNoteStyle
        {
          Color = orange,
          Opacity = 80,
          Glow = true,
          GlowSize = 10,
          GlowOpacity = 70,
          Radius = 0,
          BorderWidth = 0,
        }
      ),
      0,
      100,
      false,
      0,
      0,
      1
    );
    Check(
      mesh.Colors.Any(c =>
        c.a == 255 && Math.Abs(c.r - 253) <= 1 && Math.Abs(c.g - 154) <= 1 && Math.Abs(c.b - 58) <= 1
      ),
      "orange body gains the light inside its glow"
    );
  }

  private static void NoteMirrors()
  {
    KeyViewerNoteMesh mesh = new();
    foreach (var side in Enum.GetValues<KeyViewerNoteBorderSide>())
    foreach (float width in new[] { 50f, 3.002f, .005f })
    foreach (bool reverse in new[] { false, true })
    {
      KeyViewerNotePaint paint = new(
        new KeyViewerNoteStyle
        {
          Gradient = true,
          GradientTop = Color.red,
          GradientBottom = Color.blue,
          OpacityTop = 90,
          OpacityBottom = 60,
          Radius = 1.5f,
          BorderWidth = 1.5f,
          BorderColor = Color.green,
          BorderSide = side,
          Glow = true,
          GlowSize = 5,
          GlowOpacity = 70,
        }
      );
      var track = new KeyViewerTrack(Vector2.zero, new Vector2(0, -1), 80, width);
      mesh.Clear();
      // Include both the first row of a new mesh and an offset into it.
      mesh.Add(track, paint, -2, 10, reverse, 12, 12, .5f);
      mesh.Add(track, paint, 65, 83, reverse, 12, 12, .5f);
      int start = 0,
        pairs = 0;
      while (start < mesh.Positions.Count)
      {
        int end = start + 1;
        while (end < mesh.Positions.Count && mesh.Positions[end].y == mesh.Positions[start].y)
          end++;
        for (int i = start, j = end - 1; i < j; i++, j--)
        {
          Check(mesh.Positions[i].x == -mesh.Positions[j].x, "Grid positions mirror across the track");
          Check(mesh.Colors[i].Equals(mesh.Colors[j]), "Mirrored borders and glow share the same color");
          pairs++;
        }
        start = end;
      }
      Check(pairs > 0 && mesh.Drawn == 2, "Two clipped notes have paired grid lines");
    }
  }

  private static void NotesWithoutAllocating()
  {
    KeyViewerNoteMesh mesh = new();
    KeyViewerNotePaint paint = new(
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
    KeyViewerTrack[] tracks = Enumerable
      .Range(0, 16)
      .Select(i => new KeyViewerTrack(new Vector2(30 + i * 71, 330), new Vector2(0, -1), 300, 65))
      .ToArray();
    Build(mesh, tracks, paint, 0);
    Check(mesh.Drawn == 300, "300 notes fit one mesh: " + mesh.Drawn + " (" + mesh.Positions.Count + " vertices)");
    // The warm-up grows three large mesh buffers. A background collection
    // from that growth can finish during frame 1, moving the allocation
    // counter even when no buffer grows. Isolate the entire 200-frame run.
    GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true);
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int frame = 1; frame <= 200; frame++)
      Build(mesh, tracks, paint, frame);
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(allocated == 0, "building 300 moving notes allocated " + allocated + " bytes over 200 frames");
    if (Environment.GetEnvironmentVariable("ELEMENT_BENCHMARK") == "1")
    {
      var timer = new System.Diagnostics.Stopwatch();
      var samples = new double[9];
      for (int run = 0; run < samples.Length; run++)
      {
        timer.Restart();
        for (int frame = 1; frame <= 32; frame++)
          Build(mesh, tracks, paint, frame);
        timer.Stop();
        samples[run] = timer.Elapsed.TotalMilliseconds / 32;
      }
      Array.Sort(samples);
      uint signature = 0;
      foreach (var c in mesh.Colors)
        signature = unchecked(signature * 31u + ((uint)c.a << 24 | (uint)c.b << 16 | (uint)c.g << 8 | c.r));
      Console.WriteLine(
        $"Key viewer CPU mesh: {mesh.Drawn} notes, {mesh.Colors.Count} vertices, {signature:X8}, median {samples[4]:F3} ms/frame"
      );
    }
    // A full mesh says so and keeps what it has: the next note goes into another mesh.
    mesh.Clear();
    int added = 0;
    while (mesh.Add(tracks[0], paint, 10, 40, false, 50, 0, 1))
      added++;
    Check(
      added > 300 && mesh.Positions.Count <= KeyViewerNoteMesh.MaxVertices,
      "a mesh takes notes until it is full: " + added
    );
  }

  private static void Build(KeyViewerNoteMesh mesh, KeyViewerTrack[] tracks, KeyViewerNotePaint paint, int frame)
  {
    mesh.Clear();
    for (int i = 0; i < 300; i++)
    {
      float near = (i * 7 + frame * 3) % 280;
      mesh.Add(tracks[i % tracks.Length], paint, near, near + 15, false, 50, 0, 1);
    }
  }
}
