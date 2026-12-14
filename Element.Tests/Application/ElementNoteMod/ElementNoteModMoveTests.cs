using System;
using System.IO;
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
/// ElementNoteMod is there), the install in bytes, the viewers moved once it
/// is in, and a failure that can be tried again.
/// </summary>
internal static class ElementNoteModMoveTests
{
  [Suite(
    "ElementNoteMod move: asked at each start until installed, installed with its viewers moved, failures retried"
  )]
  public static void Run()
  {
    AsksOnlyPlayersWhoHadAViewer();
    AsksAgainUntilInstalled();
    MovesWithoutAskingWhenAlreadyInstalled();
    InstallsAndMovesTheViewers();
    FailsAndTriesAgain();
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
    Check(Move(settings, mods.Path, "none").ShouldAsk(), "A player who had a viewer on is asked.");
    // Later only closes the window: nothing is remembered.
    Equal(ElementNoteModNotice.Pending, settings.ElementNoteModNotice);
    Check(Move(settings, mods.Path, "none").ShouldAsk(), "The next start asks again.");
    settings.ElementNoteModNotice = ElementNoteModNotice.Moved;
    Check(!Move(settings, mods.Path, "none").ShouldAsk(), "Once moved, never again.");
  }

  private static void MovesWithoutAskingWhenAlreadyInstalled()
  {
    using TempFolder mods = new("element-enm-had-", "Mods");
    Directory.CreateDirectory(Path.Combine(mods.Path, "ElementNoteMod"));
    File.WriteAllText(Path.Combine(mods.Path, "ElementNoteMod", "Info.json"), "{}");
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
    move.Running.Wait(TimeSpan.FromSeconds(30));
    move.Tick();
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
    move.Running.ContinueWith(_ => { }).Wait(TimeSpan.FromSeconds(30));
    move.Tick();
    Equal(ElementNoteModStep.Failed, move.Step);
    Check(logged is FileNotFoundException, "What went wrong is logged.");
    Equal(ElementNoteModNotice.Pending, settings.ElementNoteModNotice);
    Equal(0, Directory.GetFileSystemEntries(mods.Path).Length);
    ElementNoteModInstallTests.WritePackage(package);
    move.Install();
    move.Running.Wait(TimeSpan.FromSeconds(30));
    move.Tick();
    Equal(ElementNoteModStep.Installed, move.Step);
  }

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
}
