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

    void Draw(bool reverse = false, float fadeTop = 0, float fadeBottom = 0)
    {
      rows.Reset(0, 0, 100, 100);
      cover.Add(track, new KeyViewerNotePaint(style), note, reverse, fadeTop, fadeBottom, 1, matrix, 100, rows);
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
    Check(Covers(50, 50) && Covers(30, 50) && !Covers(29, 50), "a transparent edge insets the feather");
    Check(!Covers(30, 20) && Covers(34, 20), "rounded corners leave the background visible");
    style.Opacity = 0;
    style.BorderWidth = 3;
    style.BorderOpacity = 90;
    style.Glow = true;
    style.GlowSize = 12;
    Draw();
    Check(Covers(31, 50) && Covers(50, 21) && !Covers(50, 50) && !Covers(27, 50), "only the ghost outline covers");

    style.Opacity = 100;
    style.BorderWidth = 0;
    style.GlowOpacity = 70;
    Draw();
    Check(Covers(21, 50) && !Covers(19, 50), "a 12px glow crosses the alpha cut between 9 and 10 pixels");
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
  }
}
