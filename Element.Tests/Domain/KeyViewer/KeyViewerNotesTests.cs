using System;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.KeyViewer;

internal static class KeyViewerNotesTests
{
  private static KeyViewerTab Tab() =>
    new()
    {
      Keys =
      {
        new KeyViewerKey
        {
          Binding = "A",
          Ghost = new KeyViewerGhost { Enabled = true, Binding = "B" },
        },
      },
    };

  [Suite("notes use press time, detach at release, clip and expire with 50 ms slack")]
  public static void Travel()
  {
    var play = new KeyViewerPlay(Tab(), new() { Speed = 100, TrackHeight = 100 });
    play.Press("A", 1);
    int revision = play.Revision;
    Span(play, 1.25, 0, 25);
    Equal(revision, play.Revision);
    Span(play, 2.1, 0, 100);
    play.Release("A", 2.2);
    Span(play, 2.3, 10, 100);
    Span(play, 3.249, 100, 100);
    play.Advance(3.25);
    Equal(0, play.NoteCount);
    play.Press("B", 4);
    play.Release("B", 4.1);
    Span(play, 4.2, 10, 20);
    Check(play.Note(0).Ghost, "ghost styling follows the press");
  }

  [Suite("key delay moves the light and counter independently from the rising note")]
  public static void Delay()
  {
    var tab = Tab();
    tab.Keys[0].Ghost.Note.Enabled = false;
    var play = new KeyViewerPlay(tab, new() { Speed = 100, KeyDisplayDelayMs = 100 });
    play.Press("A", 1);
    play.Release("A", 1.05);
    play.Press("B", 1.06);
    Span(play, 1.08, 3, 8);
    Equal(0, play.Count(0));
    play.Advance(1.1);
    Check(play.IsDown(0), "delayed light");
    Equal(1.1, play.CountedAt(0));
    play.Advance(1.16);
    Check(!play.IsDown(0) && play.GhostDown(0), "delayed release and ghost press");
    Equal(1, play.NoteCount);
  }

  [Suite("short notes grow to a minimum then blend into unmodified long holds")]
  public static void ShortNotes()
  {
    KeyViewerNoteSettings notes = new()
    {
      Speed = 1000,
      DelayedNotes = true,
      ShortNoteMinLength = 20,
      ShortNoteThresholdMs = 100,
    };
    var play = new KeyViewerPlay(Tab(), notes);
    play.Press("A", 0);
    play.Release("A", .01);
    play.Advance(.039);
    Equal(0, play.NoteCount);
    Span(play, .05, 0, 10);
    Span(play, .09, 30, 50);
    play.Press("A", 1);
    play.Release("A", 1.07);
    Span(play, 1.2, 123.75f, 160);
    play.Press("A", 2);
    play.Release("A", 2.15);
    Span(play, 2.2, 10, 160);
    notes.ShortNoteMinLength = 500;
    notes.TrackHeight = 120;
    play = new KeyViewerPlay(Tab(), notes);
    play.Press("A", 1);
    play.Release("A", 1.01);
    Span(play, 1.15, 30, 120);
  }

  [Suite("overlapping rain follows the key stack, with the ghost and owner in press order on their shared layer")]
  public static void LayerOrder()
  {
    var tab = Tab();
    tab.Keys.Add(new KeyViewerKey { Binding = "C" });
    tab.Keys.Add(new KeyViewerKey { Binding = "D" });
    var play = new KeyViewerPlay(tab, new() { Speed = 100, TrackHeight = 100 });
    // The front key is pressed first. Presses and releases can all arrive before the next frame.
    play.Press("D", 0);
    play.Press("C", .02);
    play.Release("C", .05);
    play.Press("B", .1);
    play.Press("A", .15);
    play.Press("C", .2);
    play.Release("D", .25);
    play.Release("B", .3);
    play.Advance(.4);
    Equal(5, play.NoteCount);
    Note(0, 0, true, 10, 30);
    Note(1, 0, false, 0, 25);
    Note(2, 1, false, 35, 38);
    Note(3, 1, false, 0, 20);
    Note(4, 2, false, 15, 40);

    // Expiring the first C note must leave the second one bound to its release.
    play.Advance(1.11);
    Equal(4, play.NoteCount);
    play.Release("C", 1.2);
    play.Press("B", 1.21);
    play.Advance(1.4);
    Equal(3, play.NoteCount);
    Note(0, 0, false, 0, 100);
    Note(1, 0, true, 0, 19);
    Note(2, 1, false, 20, 100);

    void Note(int i, int key, bool ghost, float near, float far)
    {
      var note = play.Note(i);
      Equal(key, note.Key);
      Equal(ghost, note.Ghost);
      Equal(near, note.Near, .001f, "each release stays with its press");
      Equal(far, note.Far, .001f, "each press retains its time");
    }
  }

  [Suite("sixteen simultaneous lanes in reverse stack order allocate nothing and release independently")]
  public static void Chords()
  {
    var rain = new KeyViewerNotes(new() { Speed = 100, TrackHeight = 100 }, 32);
    void Chord(double now)
    {
      for (int key = 15; key >= 0; key--)
        rain.Press(2 * key, now);
      for (int key = 0; key < 16; key++)
        rain.Release(2 * key, now + key * .01);
      rain.Advance(now + .2);
    }
    for (int i = 0; i < 100; i++)
      Chord(i * 2);
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 100; i < 1100; i++)
      Chord(i * 2);
    Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
    Equal(16, rain.Count);
    for (int i = 0; i < 16; i++)
    {
      Equal(i, rain.Note(i).Key);
      Equal(20 - i, rain.Note(i).Near, .001f, "each key released at its own time");
    }
  }

  [Suite("a full viewer keeps its oldest 2048 notes and still counts the next press")]
  public static void Capacity()
  {
    var play = new KeyViewerPlay(Tab(), new());
    for (int i = 0; i < 2048; i++)
    {
      play.Press("A", i * .00001);
      play.Release("A", i * .00001 + .000005);
    }
    play.Press("B", .03);
    play.Advance(.04);
    Equal(2048, play.NoteCount);
    Check(!play.Note(2047).Ghost, "drop newest");
    Check(play.Note(0).Far > play.Note(2047).Far, "oldest first");
    Equal(1, play.GhostCount(0));
    play.Advance(2);
    Equal(0, play.NoteCount);
  }

  private static void Span(KeyViewerPlay play, double now, float near, float far)
  {
    play.Advance(now);
    Equal(1, play.NoteCount);
    Equal(near, play.Note(0).Near, .001f, "near edge");
    Equal(far, play.Note(0).Far, .001f, "far edge");
  }
}
