using Element.Application.Gameplay;
using Element.Configuration;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Application.Gameplay;

/// <summary>When the overlay and the in-game key viewers show, and what applying settings redoes.</summary>
internal static class GameplaySessionTests
{
  [Suite("record mode, co-op and the layout editor decide what a play shows")]
  public static void Run()
  {
    PlayShowsOverlay();
    RecordModeAndCoopHideOverlay();
    ApplyingRebuildsLayoutsOnlyWhenNeeded();
  }

  private static void PlayShowsOverlay()
  {
    var parts = new Parts();
    parts.Session.Show();
    Check(parts.Overlay.Shown, "a play shows the overlay");
    parts.Session.Hide();
    Check(!parts.Overlay.Shown, "the end of a play hides the overlay");
  }

  private static void RecordModeAndCoopHideOverlay()
  {
    var parts = new Parts();
    parts.Recording.IsActive = true;
    parts.Session.Show();
    Check(!parts.Overlay.Shown, "record mode hides the overlay");
    Check(parts.Recording.Reapplied == 1, "record mode hides the game's UI of the new play again");

    parts = new Parts();
    parts.Play.IsCoop = true;
    parts.Session.Show();
    Check(!parts.Overlay.Shown, "co-op keeps the overlay and key viewers hidden");
  }

  private static void ApplyingRebuildsLayoutsOnlyWhenNeeded()
  {
    var parts = new Parts();
    parts.Session.ApplySettings();
    parts.Session.ApplySettings();
    Check(parts.Looks == 2 && parts.Layouts == 1, "a color drag applies the look each sample and the layouts once");
    Check(!parts.Overlay.Shown, "outside a play, applying shows nothing");
    parts.Settings.RecordMode = true;
    parts.Session.ApplySettings();
    Check(parts.Layouts == 2 && parts.Recording.IsActive, "switching record mode rebuilds the layouts and applies it");
    parts.Session.LayoutsReplaced();
    parts.Session.ApplySettings();
    Check(parts.Layouts == 3, "a profile's layouts are built on the next apply");
    parts.Settings.RecordMode = false;
    parts.Play.IsInGameWorld = true;
    parts.Session.ApplySettings();
    Check(parts.Overlay.Shown, "turning record mode off during a play shows the overlay again");
    parts.Settings.RecordMode = true;
    parts.Session.ApplySettings();
    Check(!parts.Overlay.Shown, "turning record mode on during a play hides the key viewers");
  }

  private sealed class Parts
  {
    public readonly ElementSettings Settings = new() { RecordMode = false };
    public readonly FakePlay Play = new();
    public readonly FakeOverlay Overlay = new();
    public readonly FakeRecording Recording = new();
    public int Looks;
    public int Layouts;
    public readonly GameplaySession Session;

    public Parts() =>
      Session = new GameplaySession(() => Settings, Play, Overlay, Recording, () => Looks++, () => Layouts++);
  }

  private sealed class FakePlay : IPlayState
  {
    public bool IsCoop { get; set; }
    public bool IsInGameWorld { get; set; }
  }

  private sealed class FakeOverlay : IGameplayOverlay
  {
    public bool Shown;

    public void Show() => Shown = true;

    public void Hide() => Shown = false;
  }

  private sealed class FakeRecording : IRecordMode
  {
    public int Reapplied;
    public bool IsActive { get; set; }

    public void Apply(bool active) => IsActive = active;

    public void ReapplyCurrentScene() => Reapplied++;
  }
}
