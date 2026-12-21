using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.KeyViewer;

internal static class KeyViewerTracksTests
{
  [Suite("first-run 16K keys share a start line across both rows")]
  public static void FirstRun()
  {
    var settings = KeyViewerFirstRun.Settings();
    var tab = settings.Find(KeyViewerFirstRun.HandTab);
    var tracks = KeyViewerTracks.Build(tab, tab.NotesOr(settings.Notes), settings.Padding);
    // The 16K graph begins one pixel to the left of the keys in ElementNote.
    Start(tracks.Track(0), 63.5f, 330, 65);
    Start(tracks.Track(2, true), 205.5f, 330, 65);
    Start(tracks.Track(9), 134.5f, 330, 50);
    Equal(300f, tracks.Track(0).Length);
    Equal(-1f, tracks.Track(0).Along.y);
    tab.OwnNotes = true;
    tab.Notes.Reverse = true;
    tab.Notes.Speed = 300;
    var reversed = KeyViewerTracks.Build(tab, settings.Notes, settings.Padding).Track(0);
    Start(reversed, 63.5f, 30, 65);
    Equal(1f, reversed.Along.y);
    var play = new KeyViewerPlay(tab, settings.Notes);
    play.Press("TAB", 1);
    play.Advance(1.2);
    Equal(90f, reversed.At(play.Note(0).Far).y, .001f, "falls toward the key");
  }

  [Suite("tracks respect stats, hidden keys, ghost styles and local offsets after rotation")]
  public static void Geometry()
  {
    var key = new KeyViewerKey
    {
      X = 10,
      Y = 30,
      Width = 60,
      Height = 40,
    };
    var tab = new KeyViewerTab
    {
      Keys =
      {
        key,
        new KeyViewerKey { Hidden = true, Y = -100 },
      },
      Stats =
      {
        new KeyViewerStat { X = 10, Y = 0 },
      },
    };
    key.Note.Alignment = KeyViewerNoteAlignment.Right;
    key.Note.Width = 20;
    key.Note.OffsetX = 5;
    key.Note.OffsetY = -2;
    key.Ghost.Note.Alignment = KeyViewerNoteAlignment.Left;
    key.Ghost.Note.Width = 10;
    key.Ghost.Note.AutoYCorrection = false;
    var tracks = KeyViewerTracks.Build(tab, new(), 10);
    Start(tracks.Track(0), 65, 308, 20);
    Start(tracks.Track(0, true), 15, 340, 10);
    key.Rotation = 90;
    tracks = KeyViewerTracks.Build(tab, new(), 10);
    Start(tracks.Track(0), 62, 385, 20);
    tab.Keys.Add(
      new KeyViewerKey
      {
        X = 80,
        Y = 0,
        Width = 60,
        Height = 40,
        Rotation = 90,
      }
    );
    tracks = KeyViewerTracks.Build(tab, new(), 10);
    Start(tracks.Track(0), 132, 385, 20);
    Start(tracks.Track(0, true), 60, 335, 10);
  }

  [Suite("moving keys reuses the note tracks and preserves flow groups across rotation, hiding and removal")]
  public static void Dragging()
  {
    var settings = KeyViewerFirstRun.Settings();
    var tab = settings.Find(KeyViewerFirstRun.HandTab);
    var tracks = KeyViewerTracks.Build(tab, settings.Notes, settings.Padding);
    for (int pass = 0; pass < 3; pass++)
    {
      tab.Keys[0].Rotation = pass == 1 ? 15 : 0;
      tab.Keys[1].Rotation = pass == 1 ? 15.2f : 0;
      for (int i = 0; i < 32; i++)
        Move(i);
      long before = System.GC.GetAllocatedBytesForCurrentThread();
      for (int i = 0; i < 512; i++)
        Move(i);
      Equal(0L, System.GC.GetAllocatedBytesForCurrentThread() - before);
      Check();
      tab.Keys[1].Hidden = true;
      Check();
      tab.Keys[1].Hidden = false;
    }
    tab.Keys.RemoveAt(0);
    Check();

    void Move(int i)
    {
      tab.Keys[0].X = i % 100 - 30;
      tab.Keys[1].Y = 13 - i % 110;
      tracks = KeyViewerTracks.Build(tab, settings.Notes, settings.Padding, tracks);
    }

    void Check()
    {
      Move(90);
      var expected = KeyViewerTracks.Build(tab, settings.Notes, settings.Padding);
      Equal(expected.Bounds.Size, tracks.Bounds.Size);
      Equal(expected.Bounds.Origin, tracks.Bounds.Origin);
      for (int i = 0; i < tab.Keys.Count; i++)
      {
        Equal(expected.Track(i), tracks.Track(i));
        Equal(expected.Track(i, true), tracks.Track(i, true));
      }
    }
  }

  private static void Start(KeyViewerTrack track, float x, float y, float width)
  {
    Equal(x, track.Start.x, .001f, "track x");
    Equal(y, track.Start.y, .001f, "track y");
    Equal(width, track.Width);
  }
}
