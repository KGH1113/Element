using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Element.Application.ElementNoteMod;
using Element.Configuration;
using Element.Configuration.Overlay;
using Element.Domain.ElementNoteMod;
using Element.Infrastructure.ElementNoteMod;
using Element.Tests.Infrastructure.ElementNoteMod;
using Element.Tests.Support;
using static Element.Tests.Domain.ElementNoteMod.ElementNoteViewerMoveTests;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Application.ElementNoteMod;

/// <summary>
/// The move window's flow: who is asked at start (again at every start until
/// ElementNoteMod is there), the install with its viewers moved once it is in,
/// what passes by itself (a dropped connection, a broken download) and what the
/// player is told: no network, a mod for another Element, unsaved viewers.
/// </summary>
internal static class ElementNoteModMoveTests
{
  [Suite("ElementNoteMod move: asked until installed, moments that pass are retried quietly, every stop says why")]
  public static void Run()
  {
    AsksOnlyPlayersWhoHadAViewer();
    AsksAgainUntilInstalled();
    MovesWithoutAskingWhenAlreadyInstalled();
    InstallsAndMovesTheViewers();
    FailsAndTriesAgain();
    RefusesAModForAnotherElement();
    WaitsForTheNetwork();
    GoesOnAfterADroppedConnection();
    DownloadsABrokenPackageOnceMore();
    SaysWhenTheViewersWerentSaved();
    CancelsBackToTheQuestion();
    QuitsOnlyWithTheMoveSaved();
  }

  private static void AsksOnlyPlayersWhoHadAViewer()
  {
    using TempFolder mods = new("element-enm-ask-", "Mods");
    ElementSettings fresh = new();
    Check(!Move(fresh, mods.Path, "none").ShouldAsk(), "A new player isn't asked.");
    Equal(ElementNoteModNotice.NotNeeded, fresh.ElementNoteModNotice);
    // Once settled, the old viewers ElementNote's code adds later never bring the question.
    fresh.OverlayLayouts.Add(Viewer(OverlayElementKinds.HandKeyViewer, "dmnote-hand", true));
    Check(!Move(fresh, mods.Path, "none").ShouldAsk(), "…not even after old viewers appear.");
    ElementSettings off = With(Viewer(OverlayElementKinds.HandKeyViewer, "dmnote-hand", false));
    Check(!Move(off, mods.Path, "none").ShouldAsk(), "A player whose viewers were off isn't asked.");
  }

  private static void AsksAgainUntilInstalled()
  {
    using TempFolder mods = new("element-enm-again-", "Mods");
    ElementSettings settings = With(Viewer(OverlayElementKinds.FootKeyViewer, "dmnote-foot", true));
    ElementNoteModMove move = Move(settings, mods.Path, "none");
    Check(move.ShouldAsk(), "A player who had a viewer on is asked.");
    Check(move.HadFoot && !move.HadHand, "The window knows which viewers come back.");
    // Later only closes the window: nothing is remembered.
    Equal(ElementNoteModNotice.Pending, settings.ElementNoteModNotice);
    Check(Move(settings, mods.Path, "none").ShouldAsk(), "The next start asks again.");
    settings.ElementNoteModNotice = ElementNoteModNotice.Moved;
    Check(!Move(settings, mods.Path, "none").ShouldAsk(), "Once moved, never again.");
  }

  private static void MovesWithoutAskingWhenAlreadyInstalled()
  {
    using TempFolder mods = new("element-enm-had-", "Mods");
    ElementNoteModInstallTests.WriteInstalled(mods.Path);
    ElementSettings settings = With(Viewer(OverlayElementKinds.HandKeyViewer, "dmnote-hand", true));
    int saved = 0;
    ElementNoteModMove move = Move(settings, mods.Path, "none", () => saved++);
    Check(!move.ShouldAsk(), "A player who already has ElementNoteMod isn't asked.");
    Equal(ElementNoteModNotice.Moved, settings.ElementNoteModNotice);
    Equal(ElementNoteModViewer.TemplateId, settings.OverlayLayouts[1].TemplateId);
    Equal(1, saved);
  }

  private static void InstallsAndMovesTheViewers()
  {
    using TempFolder mods = new("element-enm-flow-", "Mods");
    string package = ElementNoteModInstallTests.WritePackage(Path.Combine(mods.Path, "..", "package.zip"));
    ElementSettings settings = With(Viewer(OverlayElementKinds.HandKeyViewer, "dmnote-hand", true));
    int saved = 0,
      reloaded = 0;
    ElementNoteModMove move = Move(settings, mods.Path, package, () => saved++, () => reloaded++);
    Check(move.ShouldAsk(), "Asked first.");
    Equal(ElementNoteModStep.Ask, move.Step);
    move.Install();
    Equal(ElementNoteModStep.Installing, move.Step);
    Finish(move);
    Equal(ElementNoteModStep.Installed, move.Step);
    Check(move.Received == new FileInfo(package).Length && move.Total == move.Received, "Every byte arrived.");
    Check(File.Exists(Path.Combine(mods.Path, "ElementNoteMod", "Info.json")), "ElementNoteMod is in the Mods folder.");
    Equal(1, Directory.GetFileSystemEntries(mods.Path).Length);
    Equal(ElementNoteModNotice.Moved, settings.ElementNoteModNotice);
    Equal(ElementNoteModViewer.TemplateId, settings.OverlayLayouts[1].TemplateId);
    Check(saved == 1 && reloaded == 1, "The moved viewers are saved and shown.");
    move.Install();
    Equal(ElementNoteModStep.Installed, move.Step);
  }

  private static void FailsAndTriesAgain()
  {
    using TempFolder mods = new("element-enm-fail-", "Mods");
    string package = Path.Combine(mods.Path, "..", "later.zip");
    ElementSettings settings = With(Viewer(OverlayElementKinds.HandKeyViewer, "dmnote-hand", true));
    Exception logged = null;
    ElementNoteModMove move = new(
      () => settings,
      new LocalElementNoteModSource(package),
      new ModsFolderElementNoteMod(mods.Path),
      () => true,
      null,
      (_, exception) => logged = exception
    );
    move.Install();
    Finish(move);
    Equal(ElementNoteModStep.Failed, move.Step);
    Check(move.Failure.Problem == ElementNoteModProblem.NotPublished, "A package that isn't there isn't out yet.");
    Check(logged is ElementNoteModException, "What went wrong is logged.");
    Equal(ElementNoteModNotice.Pending, settings.ElementNoteModNotice);
    Equal(0, Directory.GetFileSystemEntries(mods.Path).Length);
    ElementNoteModInstallTests.WritePackage(package);
    move.Install();
    Finish(move);
    Equal(ElementNoteModStep.Installed, move.Step);
  }

  private static void RefusesAModForAnotherElement()
  {
    using TempFolder mods = new("element-enm-kit-", "Mods");
    string package = ElementNoteModInstallTests.WritePackage(Path.Combine(mods.Path, "..", "kit.zip"));
    foreach (int? builtWith in new int?[] { null, 2 })
    {
      ElementNoteModMove move = new(
        () => With(Viewer(OverlayElementKinds.HandKeyViewer, "dmnote-hand", true)),
        new LocalElementNoteModSource(package, null, builtWith),
        new ModsFolderElementNoteMod(mods.Path),
        () => true,
        null,
        null,
        kitVersion: 1
      );
      move.Install();
      Finish(move);
      Check(
        move.Step == ElementNoteModStep.Failed && move.Failure.Problem == ElementNoteModProblem.NoMatchingVersion,
        "A package built for " + (builtWith?.ToString() ?? "an Element before ElementKit 1") + " isn't installed in ElementKit 1."
      );
      Check(!new ModsFolderElementNoteMod(mods.Path).IsInstalled, "Nothing was put into the Mods folder.");
    }
  }

  private static void WaitsForTheNetwork()
  {
    using TempFolder mods = new("element-enm-online-", "Mods");
    string package = ElementNoteModInstallTests.WritePackage(Path.Combine(mods.Path, "..", "online.zip"));
    bool online = false;
    ElementNoteModMove move = new(
      () => With(Viewer(OverlayElementKinds.HandKeyViewer, "dmnote-hand", true)),
      new LocalElementNoteModSource(package),
      new ModsFolderElementNoteMod(mods.Path),
      () => true,
      null,
      null,
      () => online
    );
    move.Install();
    Check(move.Step == ElementNoteModStep.Failed && move.Failure.Problem == ElementNoteModProblem.Offline, "Offline, it says so at once.");
    Check(move.Running == null, "Nothing is tried while there is no network.");
    move.Tick();
    Equal(ElementNoteModStep.Failed, move.Step);
    online = true;
    move.Tick();
    Equal(ElementNoteModStep.Installing, move.Step);
    Finish(move);
    Equal(ElementNoteModStep.Installed, move.Step);
  }

  private static void GoesOnAfterADroppedConnection()
  {
    using TempFolder mods = new("element-enm-drop-", "Mods");
    byte[] bytes = File.ReadAllBytes(ElementNoteModInstallTests.WritePackage(Path.Combine(mods.Path, "..", "drop.zip")));
    ScriptedSource twice = new(bytes) { Interruptions = 2 };
    ElementNoteModMove quiet = Scripted(mods.Path, twice);
    quiet.Install();
    Finish(quiet);
    Check(quiet.Step == ElementNoteModStep.Installed, "Two dropped connections pass by themselves.");
    Check(twice.StartedAt.Count == 3 && twice.StartedAt[1] > 0 && twice.StartedAt[2] > twice.StartedAt[1], "Each try goes on from what arrived.");

    using TempFolder other = new("element-enm-drop3-", "Mods");
    ScriptedSource thrice = new(bytes) { Interruptions = 3 };
    ElementNoteModMove told = Scripted(other.Path, thrice);
    told.Install();
    Finish(told);
    Check(told.Step == ElementNoteModStep.Failed && told.Failure.Problem == ElementNoteModProblem.Interrupted, "A third drop is shown.");
    Check(told.Failure.Received > 0 && told.Failure.Received < bytes.Length, "It says how much arrived.");
    long kept = told.Failure.Received;
    told.Resume();
    Finish(told);
    Check(told.Step == ElementNoteModStep.Installed && thrice.StartedAt[^1] == kept, "Resume goes on from the bytes kept.");
  }

  private static void DownloadsABrokenPackageOnceMore()
  {
    using TempFolder mods = new("element-enm-broken-", "Mods");
    byte[] bytes = File.ReadAllBytes(ElementNoteModInstallTests.WritePackage(Path.Combine(mods.Path, "..", "broken.zip")));
    ScriptedSource once = new(bytes) { Broken = 1 };
    ElementNoteModMove quiet = Scripted(mods.Path, once);
    quiet.Install();
    Finish(quiet);
    Check(quiet.Step == ElementNoteModStep.Installed && once.StartedAt.Count == 2 && once.StartedAt[1] == 0, "A broken package is downloaded again from scratch.");

    using TempFolder other = new("element-enm-broken2-", "Mods");
    ElementNoteModMove told = Scripted(other.Path, new ScriptedSource(bytes) { Broken = 2 });
    told.Install();
    Finish(told);
    Check(told.Step == ElementNoteModStep.Failed && told.Failure.Problem == ElementNoteModProblem.Damaged, "Broken twice, it says so.");
    Equal(0, Directory.GetFileSystemEntries(other.Path).Length);
  }

  private static void SaysWhenTheViewersWerentSaved()
  {
    using TempFolder mods = new("element-enm-unsaved-", "Mods");
    string package = ElementNoteModInstallTests.WritePackage(Path.Combine(mods.Path, "..", "unsaved.zip"));
    ElementSettings settings = With(Viewer(OverlayElementKinds.HandKeyViewer, "dmnote-hand", true));
    bool saves = false;
    ElementNoteModMove move = new(() => settings, new LocalElementNoteModSource(package), new ModsFolderElementNoteMod(mods.Path), () => saves, null, null);
    move.Install();
    Finish(move);
    Check(move.Step == ElementNoteModStep.Failed && move.Failure.Problem == ElementNoteModProblem.LayoutNotSaved, "An unsaved move is said.");
    Check(new ModsFolderElementNoteMod(mods.Path).IsInstalled, "ElementNoteMod is in all the same.");
    saves = true;
    move.Resave();
    Equal(ElementNoteModStep.Installed, move.Step);
    Equal(2, settings.OverlayLayouts.Count);
  }

  private static void CancelsBackToTheQuestion()
  {
    using TempFolder mods = new("element-enm-cancel-", "Mods");
    byte[] bytes = File.ReadAllBytes(ElementNoteModInstallTests.WritePackage(Path.Combine(mods.Path, "..", "cancel.zip")));
    ScriptedSource hanging = new(bytes) { Hang = true };
    ElementNoteModMove move = Scripted(mods.Path, hanging);
    move.Install();
    SpinWait.SpinUntil(() => hanging.StartedAt.Count > 0, TimeSpan.FromSeconds(10));
    Check(move.CanCancel, "A download can be stopped.");
    move.Cancel();
    Finish(move);
    Equal(ElementNoteModStep.Ask, move.Step);
    Equal(0, Directory.GetFileSystemEntries(mods.Path).Length);
  }

  private static void QuitsOnlyWithTheMoveSaved()
  {
    using TempFolder mods = new("element-enm-quit-", "Mods");
    string package = ElementNoteModInstallTests.WritePackage(Path.Combine(mods.Path, "..", "quit.zip"));
    bool saves = true;
    int quits = 0;
    ElementNoteModMove move = new(
      () => With(Viewer(OverlayElementKinds.HandKeyViewer, "dmnote-hand", true)),
      new LocalElementNoteModSource(package),
      new ModsFolderElementNoteMod(mods.Path),
      () => saves,
      null,
      null,
      quitGame: () => quits++
    );
    move.Install();
    Finish(move);
    Equal(ElementNoteModStep.Installed, move.Step);
    saves = false;
    move.Quit();
    Check(quits == 0 && move.Failure?.Problem == ElementNoteModProblem.LayoutNotSaved, "A failed save keeps the game open and says so.");
    saves = true;
    move.Resave();
    move.Quit();
    Equal(1, quits);
  }

  // Waits for the install to end, then lets the window take its outcome.
  private static void Finish(ElementNoteModMove move)
  {
    move.Running?.ContinueWith(_ => { }).Wait(TimeSpan.FromSeconds(30));
    move.Tick();
  }

  private static ElementNoteModMove Scripted(string mods, ScriptedSource source) =>
    new(
      () => With(Viewer(OverlayElementKinds.HandKeyViewer, "dmnote-hand", true)),
      source,
      new ModsFolderElementNoteMod(mods),
      () => true,
      null,
      null
    );

  private static ElementNoteModMove Move(
    ElementSettings settings,
    string mods,
    string package,
    Action saved = null,
    Action reloaded = null
  ) =>
    new(
      () => settings,
      new LocalElementNoteModSource(package),
      new ModsFolderElementNoteMod(mods),
      () =>
      {
        saved?.Invoke();
        return true;
      },
      reloaded,
      (_, _) => { }
    );

  /// <summary>A package source that drops the connection, breaks the package or hangs as told.</summary>
  private sealed class ScriptedSource : IElementNoteModSource
  {
    private readonly byte[] _bytes;

    public ScriptedSource(byte[] bytes) => _bytes = bytes;

    /// <summary>Downloads that stop a quarter further each time, before one goes through.</summary>
    public int Interruptions { get; set; }

    /// <summary>Checks that fail before one passes.</summary>
    public int Broken { get; set; }

    /// <summary>A download that waits until it is cancelled.</summary>
    public bool Hang { get; set; }

    /// <summary>The bytes already there when each download started.</summary>
    public List<long> StartedAt { get; } = new();

    public Task<ElementNoteModPackage> FindAsync(CancellationToken cancellation) =>
      Task.FromResult(new ElementNoteModPackage("1.7.0", "scripted", _bytes.Length, null, 0, 1));

    public async Task DownloadAsync(
      ElementNoteModPackage package,
      string archive,
      Action<long, long> progress,
      CancellationToken cancellation
    )
    {
      int have = File.Exists(archive) ? (int)new FileInfo(archive).Length : 0;
      StartedAt.Add(have);
      if (Hang)
        await Task.Delay(Timeout.Infinite, cancellation);
      int end = Interruptions > 0 ? Math.Min(_bytes.Length - 1, have + _bytes.Length / 4) : _bytes.Length;
      using (FileStream file = new(archive, FileMode.Append))
        file.Write(_bytes, have, end - have);
      progress?.Invoke(end, _bytes.Length);
      if (Interruptions > 0)
      {
        Interruptions--;
        throw new ElementNoteModException(ElementNoteModProblem.Interrupted, "The connection dropped.");
      }
    }

    public void Verify(ElementNoteModPackage package, string archive)
    {
      if (Broken > 0)
      {
        Broken--;
        throw new ElementNoteModException(ElementNoteModProblem.Damaged, "The package arrived broken.");
      }
      PackageCheck.Verify(package, archive);
    }
  }
}
