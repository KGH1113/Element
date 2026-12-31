using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.Overlay.KeyViewer;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Presentation.Overlay;

internal static class KeyViewerRainCoverTests
{
  [Suite("key viewer rain masks preserve transparent borders, hollow ghosts, glow, fades and rotation")]
  public static void Contours()
  {
    GridCoverage();
    KeyViewerRainCover cover = new();
    ViewerCoverRuns rows = new();
    KeyViewerNoteStyle style = new()
    {
      Opacity = 100,
      Radius = 4,
      BorderWidth = 1,
      BorderOpacity = 0,
    };
    KeyViewerTrack track = new(new Vector2(50, 80), new Vector2(0, -1), 80, 40);
    KeyViewerNote note = new(0, false, 0, 60);
    Matrix4x4 matrix = Matrix4x4.Translate(new Vector3(0, 100, 0));

    void Draw(bool reverse = false, float fadeTop = 0, float fadeBottom = 0, float feather = 1)
    {
      rows.Reset(0, 0, 100, 100);
      cover.Add(track, new KeyViewerNotePaint(style), note, reverse, fadeTop, fadeBottom, feather, matrix, 100, rows);
    }

    bool Covers(int x, int y)
    {
      for (int i = 0; i < rows.Count; i++)
      {
        rows.Run(i, out int row, out int start, out int end);
        if (row == y && start <= x && x < end)
          return true;
      }
      return false;
    }

    Draw();
    Check(Covers(31, 50) && !Covers(30, 50) && !Covers(69, 50), "a transparent border leaves its full width open");
    Check(!Covers(30, 20) && Covers(34, 20), "rounded corners leave the background visible");
    style.Opacity = 0;
    style.BorderWidth = 3;
    style.BorderOpacity = 90;
    style.Glow = true;
    style.GlowSize = 12;
    Draw();
    Check(Covers(31, 50) && Covers(50, 21) && !Covers(50, 50) && !Covers(27, 50), "only the ghost outline covers");
    Check(!Covers(29, 50) && Covers(32, 50) && !Covers(33, 50) && Covers(50, 19), "only the moving end feathers");
    Check(!Covers(29, 23) && Covers(30, 23), "the corner stays within the straight side");
    Draw(feather: 0);
    Check(Covers(30, 50) && !Covers(33, 50) && !Covers(50, 19) && Covers(50, 20), "AA off clips both axes");
    Check(!Covers(30, 20) && Covers(34, 20), "turning AA off preserves rounded corners");

    style.Opacity = 100;
    style.BorderWidth = 0;
    style.GlowOpacity = 70;
    Draw();
    Check(Covers(21, 50) && !Covers(19, 50), "a 12px glow crosses the alpha cut between 9 and 10 pixels");
    Draw(feather: 0);
    Check(Covers(21, 50) && !Covers(19, 50), "glow survives with AA off");
    style.Glow = false;
    Draw(fadeBottom: 60);
    Check(!Covers(50, 79) && Covers(50, 77), "the key end fades");
    Draw(reverse: true, fadeTop: 60);
    Check(!Covers(50, 79) && Covers(50, 77), "the opposite fade applies on a reversed track");
    Draw(reverse: true, fadeBottom: 60);
    Check(Covers(50, 79), "the far end remains visible when only the reversed key end fades");

    track = new KeyViewerTrack(new Vector2(10, 50), new Vector2(1, 0), 80, 40);
    Draw();
    Check(Covers(12, 50) && Covers(65, 50) && !Covers(50, 25), "the mask rotates with its track");
    Check(Covers(50, 30) && !Covers(50, 29) && Covers(70, 50), "horizontal rain keeps only its ends soft");
  }

  // Compare the union of covered pixels with clipping the original triangles
  // separately, including a second note whose grid starts in the same mesh.
  private static void GridCoverage()
  {
    var mesh = new KeyViewerNoteMesh();
    var expected = new ViewerCoverRuns();
    var actual = new ViewerCoverRuns();
    var random = new System.Random(86253);
    var before = new bool[10000];
    var after = new bool[10000];
    var axes = new[] { new Vector2(0, -1), new Vector2(1, 0), new Vector2(.6f, -.8f), new Vector2(-.8f, .6f) };
    for (int i = 0; i < 1024; i++)
    {
      mesh.Clear();
      for (int j = 0; j < 2; j++)
      {
        var paint = new KeyViewerNotePaint(
          new KeyViewerNoteStyle
          {
            Opacity = (i % 7) == 0 ? 0 : random.Next(101),
            Radius = random.Next(15),
            BorderWidth = random.Next(6),
            BorderOpacity = random.Next(101),
            BorderSide = (KeyViewerNoteBorderSide)(i % 3),
            Glow = (i & 2) == 0,
            GlowOpacity = random.Next(101),
            GlowSize = random.Next(1, 17),
          }
        );
        var track = new KeyViewerTrack(new Vector2(25 + j * 31, 65), axes[(i + j) % 4], 84, random.Next(2, 56));
        mesh.Add(
          track,
          paint,
          random.Next(10),
          random.Next(11, 90),
          (i & 1) != 0,
          random.Next(40),
          random.Next(18),
          (i >> 2) & 1
        );
      }
      var matrix = Matrix4x4.Translate(new Vector3(i % 5 * .25f, 100 - i % 3 * .5f, 0));
      expected.Reset(4, 5, 94, 91);
      actual.Reset(4, 5, 94, 91);
      ViewerDrawingCover.Trace(mesh.Positions, mesh.Colors, mesh.Triangles, matrix, 100, expected);
      ViewerDrawingCover.Trace(mesh, matrix, 100, actual);
      Paint(expected, before);
      Paint(actual, after);
      for (int p = 0; p < before.Length; p++)
        if (before[p] != after[p])
          Check(false, $"note grid {i} changed mask at ({p % 100}, {p / 100}), expected {before[p]}");
    }

    static void Paint(ViewerCoverRuns runs, bool[] pixels)
    {
      System.Array.Clear(pixels, 0, pixels.Length);
      for (int i = 0; i < runs.Count; i++)
      {
        runs.Run(i, out int y, out int left, out int right);
        for (int x = left; x < right; x++)
          pixels[100 * y + x] = true;
      }
    }
  }
}
