using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Element.Application.Attempts;
using Element.Domain.Attempts;
using Element.Domain.Overlay.Values;
using Element.Infrastructure.Storage;
using Element.Presentation.Overlay.Values;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Application.Attempts;

/// <summary>Best progress per start and speed, which plays set it, and Bests.dat.</summary>
internal static class BestTests
{
  private static readonly MapId MapA = new(1, 2);
  private static readonly MapId MapB = new(3, 4);
  private static readonly AttemptKey Start = new(0, 1);

  [Suite("best progress rises with a play per start and speed, never with autoplay or no-fail, and persists")]
  public static void Run()
  {
    Book();
    RisesAndIsSaved();
    StartsAndSpeedsAreApart();
    UncountedPlaysSetNoRecord();
    HelpMidPlayStopsTheRecord();
    UnreadablePlays();
    Shown();
    Codec();
    FileStore();
  }

  private static void Book()
  {
    BestBook book = new();
    Check(book.Read(MapA, Start) == null, "no play yet means no record");
    book.Raise(MapA, Start, .4f);
    book.Raise(MapA, Start, .3f);
    Check(book.Read(MapA, Start) == .4f, "a shorter play leaves the record");
    book.Raise(MapA, Start, 1.2f);
    Check(book.Read(MapA, Start) == 1f, "a record never passes 100%");
    book.Raise(MapB, Start, float.NaN);
    book.Raise(MapB, Start, 0f);
    Check(book.Maps.Count == 1, "nothing reached keeps nothing");
  }

  private static void RisesAndIsSaved()
  {
    Game game = new();
    game.Begin(0);
    Best(game, .01f, "with no record, the best is where the play starts");
    Check(game.Store.Saves == 0, "starting a play writes nothing");
    game.Reach(.02f);
    game.Reach(.5f);
    Best(game, .5f, "the best rises with a play that passes it");
    Check(game.Store.Saves == 0, "no tile waits for the file");
    game.Attempts.End();
    Check(game.Store.Saves == 1, "a new record is saved when the play ends");
    Best(game, .5f, "the ended play still shows its best");
    game.Reach(.9f);
    Best(game, .5f, "an ended play sets no more records");

    game.Begin(0);
    Best(game, .5f, "the next play starts with the record");
    game.Reach(.3f);
    Best(game, .5f, "and keeps it until it gets farther");
    game.Attempts.End();
    Check(game.Store.Saves == 1, "a play short of the record writes nothing");

    game.Begin(0);
    game.Reach(1f);
    game.Attempts.Dispose();
    Check(game.Store.Saves == 2 && game.Store.Flushes == 1, "stopping the mod saves the record in progress");
    Best(game, 1f, "a clear is 100%");
  }

  private static void StartsAndSpeedsAreApart()
  {
    Game game = new();
    game.Begin(0);
    game.Reach(.3f);
    game.Begin(80);
    Best(game, .81f, "a checkpoint start has its own best, from its start tile on");
    game.Reach(1f);
    game.Begin(0);
    Best(game, .3f, "clearing from a checkpoint is no record from the start");
    game.Speed = 1.1;
    game.Begin(0);
    Best(game, .01f, "another speed has its own best");
    game.Speed = 1;
    game.Map = MapB;
    game.Begin(0);
    Best(game, .01f, "and so has another map");
  }

  private static void UncountedPlaysSetNoRecord()
  {
    Game game = new();
    game.Begin(0);
    game.Reach(.3f);
    game.Counted = false;
    game.Begin(0);
    Best(game, .3f, "autoplay and no-fail show the record");
    game.Reach(.9f);
    game.Attempts.End();
    Best(game, .3f, "without setting one");

    game.Counted = true;
    bool replaying = true;
    game.Rules.Set("Replay", () => replaying);
    game.Begin(0);
    game.Reach(.9f);
    Best(game, .3f, "a play another mod keeps out of the count sets no record");
    replaying = false;
    game.Begin(0);
    game.Reach(.9f);
    Best(game, .9f, "the next one does");
  }

  private static void HelpMidPlayStopsTheRecord()
  {
    Game game = new();
    game.Begin(0);
    game.Reach(.3f);
    game.Progress.Helped = true;
    game.Reach(.4f);
    game.Progress.Helped = false;
    game.Reach(.9f);
    Best(game, .3f, "once autoplay was on, the rest of the play sets no record");
    game.Attempts.End();
    Check(game.Store.Saves == 1 && game.Book.Read(MapA, Start) == .3f, "what was reached before it is kept");
    game.Begin(0);
    game.Reach(.5f);
    Best(game, .5f, "the next play sets records again");
  }

  private static void UnreadablePlays()
  {
    Game game = new();
    game.Begin(0);
    game.Reach(.3f);
    game.Readable = false;
    game.Begin(0);
    Check(game.Bests.Read() == null, "a play the game can't describe has no known best");
    Check(game.Store.Saves == 1, "the play before it is saved");
    game.Reach(.9f);
    Check(game.Bests.Read() == null, "and sets none");
  }

  private static void Shown()
  {
    OverlayValues values = new();
    BestValues view = new(values);
    view.Render(.7299f);
    Check(Text(values) == "72", "the best is floored as the progress is");
    Check(values.TryGetNumber(OverlayValueId.BestProgress, out double number) && number > 72.9, "and calculates whole");
    view.Render(null);
    Check(Text(values) == "-", "an unknown best shows as -");
    Check(!values.TryGetNumber(OverlayValueId.BestProgress, out _), "a formula with it shows nothing, not zero");
    view.Render(.7299f);
    Check(Text(values) == "72", "the number comes back");
    view.Hide();
    Check(Text(values) == null, "no play, no best");
  }

  private static void Codec()
  {
    BestBook book = new();
    book.Raise(MapA, Start, .25f);
    book.Raise(MapA, new AttemptKey(12, 1.1d), .5f);
    book.Raise(MapB, new AttemptKey(3, .9d), 1f);
    byte[] data = BestBookCodec.Encode(book);
    BestBook read = BestBookCodec.Decode(data);
    Check(
      read.Read(MapA, Start) == .25f
        && read.Read(MapA, new AttemptKey(12, 1.1d)) == .5f
        && read.Read(MapB, new AttemptKey(3, .9d)) == 1f,
      "every start, speed and map survives a save"
    );
    Throws<InvalidDataException, EndOfStreamException>(
      () => BestBookCodec.Decode(AttemptBookCodec.Encode(new AttemptBook())),
      "an attempt file is not a best file"
    );
    byte[] cut = new byte[data.Length - 3];
    Array.Copy(data, cut, cut.Length);
    Throws<InvalidDataException, EndOfStreamException>(() => BestBookCodec.Decode(cut), "a cut-off file is rejected");
  }

  private static void FileStore()
  {
    using TempFolder folder = new("element-bests-");
    List<string> errors = new();
    List<string> warnings = new();
    BestFileStore store = new(folder.Path, (context, _) => errors.Add(context), warnings.Add);
    Check(store.Load().Maps.Count == 0, "no file means no records yet");
    BestBook book = new();
    book.Raise(MapA, Start, .4f);
    store.Save(book);
    book.Raise(MapA, Start, .6f);
    store.Save(book);
    store.Flush();
    Check(store.Load().Read(MapA, Start) == .6f, "the latest save is on disk after a flush");
    Check(
      File.Exists(Path.Combine(folder.Path, "Bests.dat")) && !File.Exists(Path.Combine(folder.Path, "Attempts.dat")),
      "records have a file of their own, so an older Element keeps reading Attempts.dat"
    );
    Check(errors.Count == 0 && warnings.Count == 0, "saving reports no trouble");

    string path = Path.Combine(folder.Path, BestFileStore.FileName);
    File.WriteAllBytes(path, new byte[] { 9, 9 });
    Check(store.Load().Maps.Count == 0, "an unreadable file starts over");
    Check(
      File.Exists(path + ".broken") && errors.Count == 1 && errors[0].Contains("Bests.dat.broken"),
      "the unreadable file is kept aside and the log says where"
    );
  }

  private static void Best(Game game, float expected, string message) =>
    Equal(expected, game.Bests.Read() ?? -1f, .00001f, message);

  private static string Text(OverlayValues values) =>
    values.TryGet(OverlayValueId.BestProgress, out StringBuilder text) ? text.ToString() : null;

  /// <summary>A level of 100 tiles, played through the attempt tracker as the game does.</summary>
  private sealed class Game : IAttemptRunSource
  {
    public readonly FakeProgress Progress = new();
    public readonly MemoryStore Store = new();
    public readonly AttemptSkipRules Rules = new();
    public readonly BestTracker Bests;
    public readonly AttemptTracker Attempts;
    public MapId Map = MapA;
    public double Speed = 1;
    public bool Counted = true;
    public bool Readable = true;

    public Game()
    {
      Bests = new BestTracker(Progress, Store);
      Attempts = new AttemptTracker(this, new NoAttempts(), Rules, null, Bests);
    }

    public BestBook Book => Store.Book;

    public void Begin(int tile) => Attempts.Begin(tile);

    public void Reach(float progress)
    {
      Progress.Value = progress;
      Attempts.MarkPlayed();
      Bests.Reach();
    }

    public bool TryRead(int startFloor, out AttemptRun run)
    {
      run = new AttemptRun(Map, new AttemptKey(startFloor, Speed), Counted, (startFloor + 1) / 100f);
      return Readable;
    }
  }

  private sealed class FakeProgress : IPlayProgressSource
  {
    public float Value;
    public bool Helped;

    public bool TryRead(out float progress)
    {
      progress = Value;
      return !Helped;
    }
  }

  private sealed class MemoryStore : IBestStore
  {
    public readonly BestBook Book = new();
    public int Saves;
    public int Flushes;

    public BestBook Load() => Book;

    public void Save(BestBook book) => Saves++;

    public void Flush() => Flushes++;
  }

  private sealed class NoAttempts : IAttemptStore
  {
    public AttemptBook Load() => new();

    public void Save(AttemptBook book) { }

    public void Flush() { }
  }
}
