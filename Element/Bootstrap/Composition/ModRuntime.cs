using System;
using System.Collections.Generic;
using System.Linq;
using Element.Application.Attempts;
using Element.Application.Gameplay;
using Element.Application.Input;
using Element.Application.Judgement;
using Element.Application.KeyLimiter;
using Element.Application.KeyViewer;
using Element.Application.Rendering;
using Element.Bootstrap.Hosting;
using Element.Configuration.Gameplay;
using Element.Domain.Judgement;
using Element.Infrastructure.Game.Editor;
using Element.Infrastructure.Game.Effects;
using Element.Infrastructure.Game.Input;
using Element.Infrastructure.Game.Patches;
using Element.Infrastructure.Game.Planets;
using Element.Infrastructure.Game.Play;
using Element.Infrastructure.Game.Recording;
using Element.Infrastructure.Game.Settings;
using Element.Infrastructure.Mods;
using Element.Infrastructure.Storage;
using Element.Infrastructure.TufReplay;
using Element.Presentation.Localization;
using Element.Presentation.Notices;
using Element.Presentation.Overlay.Covers;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Theme;
using ElementKit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Element.Bootstrap.Composition;

/// <summary>
/// Composes the mod: makes its parts, connects them to each other and to the game,
/// and takes them apart again. The overlay and the settings UI are composed in their
/// own runtimes; what the game tells the mod goes through <see cref="GameEvents"/>.
/// </summary>
internal sealed class ModRuntime : IDisposable
{
  private const string HarmonyId = "Element";

  private readonly Main _main;
  private readonly FailureGuard _guard;
  private readonly GameplayState _playState = new();
  private Harmony _harmony;
  private KeyLimiterService _keyLimiter;
  private GameKeyLimiter _gameKeyLimiter;
  private RenderSession _render;
  private ReplayRuntime _replays;
  private ReplayedAttempts _replayedAttempts;
  private ReplayedBest _replayedBest;
  private TufReplayApi _tufReplay;
  private readonly OfflineRender _offlineRender = new();
  private RecordingModeController _recordingMode;
  private JudgementMarks _marks;
  private EditorTrackpadController _trackpad;
  private GuardedEditorTweaks _editorTweaks;
  private GuardedPlanetAppearance _planetAppearance;
  private EffectsController _effects;
  private AttemptRunReader _attemptRuns;
  private AttemptTracker _attempts;
  private HitTextHideSync _hitTextSync;
  private JudgementLimitRun _judgementLimit;
  private OverlayRuntime _overlay;
  private OverlayKeyFeed _overlayKeys;
  private KeyViewerCountFile _viewerCounts;
  private KeyViewerCovers _covers;
  private Canvas.WillRenderCanvases _coverCanvases;
  private SettingsUiRuntime _settingsUi;
  private ElementNoteModMoveRuntime _elementNoteModMove;
  private ElementNoteModUpgradeRuntime _elementNoteModUpgrade;
  private GameplaySession _session;
  private GameEvents _events;
  private FrameLoop _frameLoop;
  private UiErrorLog _uiErrors;
  private Action _applySettings;
  private bool _settingsChanged;
  private bool _sceneHooked;
  private bool _initialized;
  private bool _disposed;

  internal KeyLimiterService KeyLimiter => _keyLimiter;
  internal IReadOnlyList<string> FailedPatchGroups { get; private set; } = Array.Empty<string>();
  public bool OverlaysAvailable => _overlay?.Available == true;

  public ModRuntime(Main main)
  {
    _main = main;
    _guard = new FailureGuard(main.LogException, main.LogWarning);
  }

  public bool Initialize()
  {
    if (_initialized)
      return true;
    if (_disposed)
      throw new ObjectDisposedException(nameof(ModRuntime));

    try
    {
      // Before any screen is made: what ElementUI catches reaches the log.
      _uiErrors ??= new UiErrorLog(_main.LogException);
      Locale.Use(_main.LanguageSource.Current);
      InputGate.Connect(GameAsyncInput.Clear);
      _keyLimiter = new KeyLimiterService(new KeyLimiterKeyResolver(), () => _main.Settings.KeyViewerOnlyInput);
      _gameKeyLimiter = CreateGameKeyLimiter(_keyLimiter);

      _harmony = new Harmony(HarmonyId);
      FailedPatchGroups = PatchGroups.Apply(_harmony, typeof(Main).Assembly, _main.LogException);
      if (!FailedPatchGroups.Contains(PatchGroupNames.Trackpad))
        _trackpad = EditorTrackpadController.TryCreate(
          _main.RuntimePath,
          () => _main.Settings.NativeEditorTrackpad,
          _main.Log,
          _main.LogException
        );
      GameHooks.Trackpad = _trackpad;
      GameHooks.Chatter = _main.Chatter;
      _overlayKeys = new OverlayKeyFeed(() => _offlineRender.IsRendering);
      _overlayKeys.SetFocus(UnityEngine.Application.isFocused);
      UnityEngine.Application.focusChanged += _overlayKeys.SetFocus;
      GameHooks.OverlayKeys = _overlayKeys;
      _editorTweaks = new GuardedEditorTweaks(
        _main.Settings.Gameplay.Editor,
        new EditorSelectionWords(),
        _main.LanguageSource,
        _main.LogException
      );
      GameHooks.EditorTweaks = _editorTweaks;
      _planetAppearance = new GuardedPlanetAppearance(_main.Settings.Gameplay.Planets, _main.LogException);
      GameHooks.PlanetAppearance = _planetAppearance;
      _effects = new EffectsController(() => _main.Settings.Effects);
      GameHooks.Effects = _effects;
      _recordingMode = new RecordingModeController();
      _marks = new JudgementMarks(mark =>
        JudgementVisualPolicy.ShouldShowMark(_main.Settings.Gameplay.Judgement, _recordingMode.IsActive, mark)
      );
      var gameHitText = new GameHitTextHide(
        () => _events?.OnGameHitTextHideChanged(),
        () => _events?.OnCompetitiveModeChanged()
      );
      GameHooks.HitTextHide = gameHitText;
      _hitTextSync = new HitTextHideSync(
        () => _main.Settings.Gameplay.Judgement,
        gameHitText,
        () => _settingsUi?.Save()
      );
      // Without its hooks the game isn't held to a limit, and no run may be saved as limited.
      bool limits = !FailedPatchGroups.Contains(PatchGroupNames.JudgementLimit);
      _judgementLimit = new JudgementLimitRun(() => limits ? _main.Settings.Gameplay.JudgementLimit : null);
      GameHooks.JudgementLimit = new JudgementLimiter(_judgementLimit, _main.LogException);
      SceneManager.sceneUnloaded += OnSceneUnloaded;
      _sceneHooked = true;
      KeyboardChatterBlockerCheck.WarnIfLoaded(_main.LogWarning);

      PlayProgressReader progress = new();
      _attempts = CreateAttemptTracker(progress, out BestTracker best);
      // During TUFReplay's replays and renders the overlay shows the run's recorded attempts and best.
      _replayedAttempts = new ReplayedAttempts(_attempts);
      _replayedBest = new ReplayedBest(best, progress);
      _tufReplay = new TufReplayApi();
      _viewerCounts = new KeyViewerCountFile(_main.Path, _main.LogException);
      _overlay = new OverlayRuntime(
        _main,
        framesPerSecond => _events?.OnTimeTick(framesPerSecond),
        _replayedAttempts,
        _replayedBest,
        _offlineRender,
        _viewerCounts.Counts
      );
      GameHooks.Hud = _overlay.GameHud;
      _overlay.Canvas.Keys.Source = _overlayKeys;
      if (_trackpad != null)
        _overlay.Canvas.WindowPoints = _trackpad.WindowPoints;
      _overlay.Canvas.ViewersChanged = (viewers, layouts) =>
      {
        _keyLimiter.SetViewers(viewers, layouts);
        SettingsChanged();
      };
      HookCovers();
      _elementNoteModMove = new ElementNoteModMoveRuntime(
        _main,
        _overlay.Font,
        () => _playState.IsPlaying || _offlineRender.IsRendering || _settingsUi?.IsOpen == true,
        () => _settingsUi?.Save() == true,
        ReloadSettings
      );
      // Its own guard: Element starts whatever becomes of another mod's upgrade.
      _guard.Run(
        "Upgrade ElementNoteMod",
        () => _elementNoteModUpgrade = new ElementNoteModUpgradeRuntime(_main)
      );
      _settingsUi = new SettingsUiRuntime(
        _main,
        _overlay.Canvas,
        _overlay.Font,
        _planetAppearance.Planets,
        ApplySettings,
        ReloadSettings,
        () => gameHitText.Applies,
        () => _playState.IsPlaying,
        _offlineRender
      );
      _settingsUi.SettingsChanged += SettingsChanged;
      Locale.Changed += LanguageChanged;
      _session = new GameplaySession(
        () => _main.Settings,
        _playState,
        _overlay,
        _recordingMode,
        ApplyLook,
        ApplyLayouts
      );
      _render = CreateRenderSession();
      _replays = new ReplayRuntime(_tufReplay, CreateReplayProviders(), _main.Log);
      _events = new GameEvents(
        _guard,
        () => _main.Settings,
        _session,
        _overlay,
        _attempts,
        _replayedBest,
        _recordingMode,
        _marks,
        _hitTextSync,
        () => _settingsUi?.Save() == true,
        () => _settingsUi?.IsOpen == true
      );
      GameHooks.Gameplay = _events;
      GameHooks.Recording = _events;
      _applySettings = () =>
      {
        _session.ApplySettings();
        // Last: record mode, which was just switched, hides the marks too.
        _marks.Refresh();
      };
      _frameLoop = new FrameLoop(
        _guard,
        // Before every task that draws: each screen compares what it was drawn in.
        new FrameTask("Follow ADOFAI's language", FollowLanguage),
        // Route precise scroll before the viewport considers Unity's legacy wheel.
        new FrameTask("Move the editor with the trackpad", () => _trackpad?.Tick()),
        // The ElementNoteMod window stands over everything; settings wait while it is open.
        new FrameTask("Ask about ElementNoteMod", _elementNoteModMove.Tick),
        new FrameTask(
          "Update the settings window",
          () =>
          {
            if (!_elementNoteModMove.IsOpen)
              _settingsUi.Tick();
          }
        ),
        // The first frame comes after the game loaded its own settings.
        new FrameTask(
          "Sync judgment text with ADOFAI",
          () =>
          {
            if (!_hitTextSync.Started)
              _hitTextSync.Start();
          }
        ),
        // Mods load after Element: their elements are made now, not when the first play shows the overlay.
        new FrameTask("Make the elements of other mods", () => _overlay.Canvas?.TickHidden()),
        new FrameTask("Apply the key limiter", () => _gameKeyLimiter?.Tick()),
        new FrameTask("Publish Element settings", PublishSettings),
        new FrameTask("Join TUFReplay runs", _replays.Tick)
      );
      _initialized = true;
      ApplySettings();
      PublishSettings();
      return true;
    }
    catch
    {
      Dispose();
      throw;
    }
  }

  private void FollowLanguage() => Locale.Use(_main.LanguageSource.Current);

  // Screens draw themselves again. This is what keeps words outside them: the
  // names in the published settings and the level editor's selection label.
  private void LanguageChanged()
  {
    SettingsChanged();
    _editorTweaks?.InvalidateEditor();
  }

  /// <summary>UnityModManager's per-frame update, in every scene.</summary>
  public void Tick() => _frameLoop?.Tick();

  public void OpenSettings()
  {
    if (_initialized)
      _settingsUi?.Open();
  }

  public void ApplySettings()
  {
    if (!_initialized)
      return;
    // Its own guard: a failure here must not stop the rest of the settings applying.
    _guard.Run("Sync judgment text with ADOFAI", _events.PushHitTextHide);
    _guard.Run("Apply visual settings", _applySettings);
    SettingsChanged();
  }

  private void SettingsChanged() => _settingsChanged = true;

  // At most one snapshot for a frame's changes, after the game's keys were
  // updated. Layout editors mutate live lists in place until Save or Cancel.
  private void PublishSettings()
  {
    bool active = _gameKeyLimiter?.Active == true;
    CurrentElement current = Kit.Current;
    if (!_settingsChanged && current != null && current.KeyLimiter.Active == active)
      return;
    if (_settingsUi.IsEditingLayout)
      return;
    _settingsChanged = false;
    Kit.Publish(
      SettingsSnapshot.Capture(_main.Settings, _main.Updates?.AutomaticUpdates == true, active, current),
      _main.LogException
    );
  }

  /// <summary>
  /// The live settings were replaced, such as by a profile switch: give the
  /// canvas its new elements and apply everything, layouts included.
  /// </summary>
  public void ReloadSettings()
  {
    _guard.Run(
      "Load profile layouts",
      () =>
      {
        if (!_initialized)
          return;
        _overlay?.Canvas?.ConfigureLayouts(_main.Settings.OverlayLayouts, _main.Settings.OverlayStorages);
        _session.LayoutsReplaced();
      }
    );
    ApplySettings();
  }

  // Cheap enough for every sample of a color drag.
  private void ApplyLook()
  {
    UiTheme.SetHighlight(_main.Settings.HighlightColor);
    _overlay?.Fonts?.SetDefault(_main.Settings.OverlayFont);
    ChatterBlockerOptions chatter = _main.Settings.Gameplay.Chatter;
    _main.Chatter.Configure(chatter.Enabled, chatter.WindowMs, chatter.IgnoredKeys);
    _editorTweaks?.Apply();
    _planetAppearance?.Apply();
    _effects?.ApplySettings();
  }

  private void ApplyLayouts()
  {
    _overlay?.Canvas?.ApplyLayouts();
  }

  public void Dispose()
  {
    if (_disposed)
      return;

    _disposed = true;
    _initialized = false;
    _guard.Stop();
    // The patches stay until the end; from now on they leave the game as it is.
    GameHooks.Clear();
    if (_overlayKeys != null)
      UnityEngine.Application.focusChanged -= _overlayKeys.SetFocus;
    _frameLoop = null;

    // Before the canvas and the viewers it reads go away.
    if (_coverCanvases != null)
      Canvas.willRenderCanvases -= _coverCanvases;
    _coverCanvases = null;
    _covers = null;

    // TUFReplay stops calling Element before anything it uses goes away.
    _replays?.Dispose();
    _replays = null;
    _render?.Dispose();
    _render = null;

    _elementNoteModMove?.Dispose();
    _elementNoteModMove = null;
    _elementNoteModUpgrade?.Dispose();
    _elementNoteModUpgrade = null;
    Locale.Changed -= LanguageChanged;
    if (_settingsUi != null)
      _settingsUi.SettingsChanged -= SettingsChanged;
    _settingsUi?.Dispose();
    _settingsUi = null;

    _trackpad?.Dispose();
    _trackpad = null;
    // The chatter blocker outlives the mod; its Tweaks setting stops with it.
    if (_editorTweaks != null)
      _main.Chatter.Configure(false, 0, null);
    _editorTweaks?.Dispose();
    _editorTweaks = null;
    _planetAppearance?.Dispose();
    _planetAppearance = null;
    _effects?.Dispose();
    _effects = null;

    _session = null;

    _keyLimiter = null;
    // Gives the game the player's own saved keys back. The guard has stopped
    // by now, so this runs on its own.
    try
    {
      _gameKeyLimiter?.Dispose();
    }
    catch (Exception exception)
    {
      _main.LogException("Restore the game key limiter", exception);
    }
    _gameKeyLimiter = null;
    Kit.Publish(null, _main.LogException);

    _recordingMode?.Dispose();
    _recordingMode = null;
    _marks?.Dispose();
    _marks = null;
    _hitTextSync = null;

    if (_sceneHooked)
    {
      SceneManager.sceneUnloaded -= OnSceneUnloaded;
      _sceneHooked = false;
    }

    _overlay?.Dispose();
    _viewerCounts?.Dispose();
    _overlay = null;
    _tufReplay?.Dispose();
    _tufReplay = null;

    // Ends the play in progress and waits briefly for its save.
    try
    {
      _attempts?.Dispose();
    }
    catch (Exception exception)
    {
      _main.LogException("Save attempts", exception);
    }
    _attempts = null;
    _attemptRuns?.Dispose();
    _attemptRuns = null;

    _harmony?.UnpatchAll(HarmonyId);
    _harmony = null;
    // Last: screens that throw while closing are still logged.
    _uiErrors?.Dispose();
    _uiErrors = null;
  }

  private void OnSceneUnloaded(Scene scene)
  {
    _events?.OnSceneUnloaded();
    // Persist play progress after leaving the scene. Keep unfinished edits out of the saved settings.
    if (
      _overlay?.Canvas?.Storages.HasUnsavedValues == true
      && _settingsUi is { IsOpen: false }
      && !_offlineRender.IsRendering
    )
      _settingsUi.Save();
  }

  // Elements in front of a mod surface are cut out of it, in plays and in the
  // layout editor. Runs as the canvases are about to draw: after UGUI has laid
  // out this frame's texts and shapes, so a combo's new digits are cut the
  // frame they show. Unity runs these handlers in the order they were added,
  // and UGUI's own update was added when the game made its first canvas.
  private void HookCovers()
  {
    _covers = new KeyViewerCovers(_overlay.Canvas);
    Action tick = _covers.Tick;
    _coverCanvases = () => _guard.Run(CoversContext, tick);
    Canvas.willRenderCanvases += _coverCanvases;
  }

  private const string CoversContext = "Cut overlay elements out of mod surfaces";

  // Without a render runtime, Element stays out of rendered replays but keeps its run states.
  private KeyValuePair<string, object>[] CreateReplayProviders()
  {
    var providers = new List<KeyValuePair<string, object>>(4)
    {
      new(
        AttemptRunStateProvider.Id,
        new AttemptRunStateProvider(_attempts, _replayedAttempts, _replayedBest, () => _overlay?.RefreshAll())
      ),
      new(KeyCountRunStateProvider.Id, new KeyCountRunStateProvider(_viewerCounts.Counts, _overlayKeys)),
      new(JudgementLimitRunStateProvider.Id, new JudgementLimitRunStateProvider(_judgementLimit)),
    };
    if (_render != null)
      providers.Add(new(ReplayRenderProvider.Id, new ReplayRenderProvider(_render, _overlayKeys)));
    return providers.ToArray();
  }

  // Render support is optional: a failure here leaves the rest of the mod running.
  private RenderSession CreateRenderSession()
  {
    try
    {
      return new RenderSession(
        _offlineRender,
        () => _overlay?.Canvas?.Root != null ? _overlay.Canvas.Root.GetComponent<Canvas>() : null,
        AttemptCounter.Rules
      );
    }
    catch (Exception exception)
    {
      _main.LogException("Render support is off because it could not start", exception);
      return null;
    }
  }

  // Counting is optional: a failure here leaves the rest of the mod running.
  private AttemptTracker CreateAttemptTracker(IPlayProgressSource progress, out BestTracker best)
  {
    best = null;
    try
    {
      _attemptRuns = new AttemptRunReader();
      BestTracker bests = new(progress, new BestFileStore(_main.Path, _main.LogException, _main.LogWarning));
      AttemptTracker attempts = new(
        _attemptRuns,
        new AttemptFileStore(_main.Path, _main.LogException, _main.LogWarning),
        AttemptCounter.Rules,
        _main.LogException,
        bests
      );
      best = bests;
      return attempts;
    }
    catch (Exception exception)
    {
      _main.LogException("Attempt counting is off because it could not start", exception);
      _attemptRuns?.Dispose();
      _attemptRuns = null;
      return null;
    }
  }

  // Game versions before ADOFAI's built-in key limiter have no KeysSetting;
  // the rest of the mod keeps working without the key limiter.
  private GameKeyLimiter CreateGameKeyLimiter(KeyLimiterService profiles)
  {
    try
    {
      return new GameKeyLimiter(
        () => profiles.ForGame,
        () => KeyLimiterMenuText.Label,
        () => KeyLimiterMenuText.Description
      );
    }
    catch (Exception exception)
    {
      _main.LogException("Key limiter is off because this game version has no built-in key limiter", exception);
      return null;
    }
  }
}
