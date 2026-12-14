using System;
using System.IO;
using Element.Application.ElementNoteMod;
using Element.Infrastructure.ElementNoteMod;
using Element.Presentation.ElementNoteMod;
using TMPro;
using UnityEngine;

namespace Element.Bootstrap.Composition;

/// <summary>
/// The move of ElementNote's in-game viewer to ElementNoteMod: decides at start
/// whether to ask, then shows the window once the game is idle (not playing, no
/// settings window, no render) and runs it while it is open.
/// </summary>
internal sealed class ElementNoteModMoveRuntime : IDisposable
{
  // Lets the game's first screen settle before the window covers it.
  private const float ShowAfterSeconds = 1.5f;

  /// <summary>
  /// A package to install instead of the real source: a path to an
  /// ElementNoteMod-&lt;os&gt;.zip, for trying the window on a development PC.
  /// </summary>
  private const string PackageOverride = "ELEMENT_ELEMENTNOTEMOD_PACKAGE";

  private readonly ElementNoteModMove _move;
  private readonly MoveScreen _screen;
  private readonly Func<bool> _busy;
  private readonly float _startedAt;
  private bool _ask;

  /// <param name="busy">The game is in play, a render runs or settings are open: the window waits.</param>
  /// <param name="save">Writes the settings file.</param>
  /// <param name="layoutsChanged">The layouts in use gained ElementNoteMod's viewers.</param>
  /// <param name="oldViewerScale">What one unit of an old ElementNote viewer's Scale is in layout units on this screen.</param>
  public ElementNoteModMoveRuntime(
    Main main,
    TMP_FontAsset font,
    Func<bool> busy,
    Func<bool> save,
    Action layoutsChanged,
    Func<float> oldViewerScale
  )
  {
    _busy = busy ?? (() => false);
    _move = new ElementNoteModMove(
      () => main.Settings,
      Source(main.RuntimePath),
      ModsFolderElementNoteMod.Beside(main.Path),
      save,
      layoutsChanged,
      main.LogException,
      oldViewerScale
    );
    _screen = new MoveScreen(_move, font, () => main.Settings.ReduceUiMotion, () => Quit(save));
    _startedAt = Time.realtimeSinceStartup;
    // Before ElementNote's old viewers write their entries: they must still read as the player left them.
    _ask = _move.ShouldAsk();
  }

  public bool IsOpen => _screen.IsOpen;

  /// <summary>Each frame: opens the window when it is due and runs it while open.</summary>
  public void Tick()
  {
    if (_screen.IsOpen)
    {
      _screen.Tick();
      return;
    }
    if (!_ask || _busy() || Time.realtimeSinceStartup - _startedAt < ShowAfterSeconds)
      return;
    // Once a start: Later closes it until the next one.
    _ask = false;
    _screen.Open();
  }

  /// <summary>
  /// Where the package comes from. Not decided yet (a GitHub release of
  /// ElementNote, or a copy shipped once in Element's own update); this is the
  /// one place to choose. Until then the copy Element's version folder would carry.
  /// </summary>
  private static IElementNoteModSource Source(string runtimePath)
  {
    string package = Environment.GetEnvironmentVariable(PackageOverride);
    if (!string.IsNullOrEmpty(package) && File.Exists(package))
      return new LocalElementNoteModSource(package);
    string platform = UnityEngine.Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsEditor
      ? "windows"
      : "macos";
    return LocalElementNoteModSource.Bundled(runtimePath, platform);
    // The other choice:
    // return new GitHubElementNoteModSource(new Uri("https://github.com/KGH1113/ElementNote/releases/"), platform);
  }

  // Settings are kept before the game closes, so the restart finds them as they are.
  private static void Quit(Func<bool> save)
  {
    save?.Invoke();
    UnityEngine.Application.Quit();
  }

  public void Dispose()
  {
    _screen.Dispose();
    _move.Dispose();
  }
}
