using System;
using System.IO;
using Element.Application.Attempts;
using Element.Application.Bpm;
using Element.Application.Gameplay;
using Element.Application.Judgement;
using Element.Application.KeyViewer;
using Element.Application.Mods;
using Element.Application.Overlay;
using Element.Application.Rendering;
using Element.Application.Status;
using Element.Domain.Judgement;
using Element.Domain.Overlay.Images;
using Element.Infrastructure.Game.Hud;
using Element.Infrastructure.Game.Input;
using Element.Infrastructure.Game.Play;
using Element.Infrastructure.Platform;
using Element.Infrastructure.Storage;
using Element.Infrastructure.Storage.KeyViewer;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Mods;
using Element.Presentation.Overlay.Values;
using TMPro;

namespace Element.Bootstrap.Composition;

/// <summary>
/// Owns the in-game overlay: its canvas, font, the features that publish values
/// and the status clock. The canvas exists even without the font so the layout
/// editor still works.
/// </summary>
internal sealed class OverlayRuntime : IGameplayOverlay, IDisposable
{
  private FontBundleLoader _fontLoader;
  private readonly KeyViewerRainBundle _rain = new();
  private OverlayMaterialFactory _materials;
  private OverlayFonts _fonts;
  private OverlayCoordinator _coordinator;
  private StatusTimeTicker _timeTicker;
  private readonly JudgementReader _judgements = new();
  private readonly BpmReader _bpm = new();
  private GameHud _gameHud;

  /// <param name="attempts">Null when attempt counting could not start.</param>
  /// <param name="best">The best progress to show, live or a replayed run's.</param>
  /// <param name="video">A video rendered offline, which values follow while it renders.</param>
  public OverlayRuntime(
    Main main,
    Action<int> onTimeTick,
    IAttemptSource attempts,
    IBestSource best,
    IRenderVideo video,
    KeyViewerCounts viewerCounts
  )
  {
    try
    {
      Canvas = new OverlayCanvasHost
      {
        ViewerSettings = () => main.Settings.KeyViewers,
        ViewerCounts = viewerCounts,
        ViewerAxes = new KeyViewerAxes(),
        ViewerRainShader = _rain.Load(main.RuntimePath, main.LogWarning),
        KeyBinding = KeyNames.Binding,
      };
      // While a video renders, the clock moves a game frame of it at a time.
      Canvas.Clock.Video = video;
      // The game's own HUD pieces the layout moves and hides; given back when the overlay goes.
      _gameHud = new GameHud((what, exception) => main.LogException("Game HUD: " + what, exception));
      Canvas.GameHud = _gameHud;
      // The mods built with ElementKit: their values and element types, found by Element.
      Infrastructure.Mods.UmmModAssemblies mods = new();
      // Values other mods add through ElementKit; shapes use them even without the font.
      Canvas.Feed = new ModValues(mods, main.LogWarning);
      // Element types other mods add; their elements draw without the font too, minus words.
      Canvas.ModElements = new ModElements(mods, main.LogWarning);
      // Images live in the mod root like fonts, so updates keep them; shapes draw them without the font too.
      Canvas.Images.Use(
        new OverlayImageFolder(
          Path.Combine(main.Path, ImagesFolder),
          FilePickers.ForPlatform("Images", OverlayImageFiles.Extensions),
          main.LogException
        )
      );
      Canvas.ViewerImport = new KeyViewerImport(
        SystemFileDialogs.Create(main.RuntimePath),
        NotePresetReader.Read,
        Canvas.Images.Library,
        main.LogException
      );
      _fontLoader = new FontBundleLoader(main.RuntimePath, main.Log, main.LogWarning, main.LogException);
      if (!_fontLoader.Load())
      {
        _fontLoader.Dispose();
        _fontLoader = null;
        Canvas.ConfigureLayouts(main.Settings.OverlayLayouts, main.Settings.OverlayStorages);
        return;
      }

      TMP_FontAsset font = _fontLoader.FontAsset;
      _materials = new OverlayMaterialFactory(font);
      // Chosen fonts live in the mod root, so updates keep them.
      OverlayFontCatalog catalog = new(
        Path.Combine(main.Path, FontsFolder),
        FilePickers.ForPlatform("Fonts", OverlayFontFiles.Extensions),
        main.LogWarning,
        main.LogException
      );
      _fonts = new OverlayFonts(font, _materials.Material, catalog, catalog);
      _fonts.SetDefault(main.Settings.OverlayFont);
      Canvas.SetFonts(_fonts);
      Canvas.ConfigureLayouts(main.Settings.OverlayLayouts, main.Settings.OverlayStorages);
      OverlayValues values = Canvas.Values;
      _coordinator = new OverlayCoordinator(
        new JudgementFeature(_judgements, new JudgementValues(values)),
        new StatusFeature(new StatusReader(video), new StatusValues(values)),
        new BpmFeature(_bpm, new BpmValues(values)),
        new ComboFeature(new ComboValues(values, SongTitleMirror.Create(Canvas.Root.transform, video))),
        new TimingScaleFeature(new TimingScaleReader(), new TimingScaleValues(values)),
        new AttemptFeature(attempts, new AttemptValues(values)),
        new MaxXAccuracyFeature(new MaxXAccuracyReader(), new MaxXAccuracyValues(values)),
        new BestFeature(best, new BestValues(values))
      );
      _timeTicker = Canvas.Root.AddComponent<StatusTimeTicker>();
      _timeTicker.Initialize(onTimeTick, video);
    }
    catch
    {
      Dispose();
      throw;
    }
  }

  public const string FontsFolder = "Fonts";
  public const string ImagesFolder = "Images";

  public OverlayCanvasHost Canvas { get; private set; }

  /// <summary>The game's own HUD pieces the layout moves and hides.</summary>
  public GameHud GameHud => _gameHud;

  public bool Available => _coordinator != null;

  /// <summary>The bundled font, which the settings UI also uses.</summary>
  public TMP_FontAsset Font => _fontLoader?.FontAsset;

  /// <summary>The fonts overlay texts draw with; null without the bundled font.</summary>
  public OverlayFonts Fonts => _fonts;

  /// <summary>A play starts on this tile, shown or not; the next Show draws it.</summary>
  public void BeginRun(int startFloor) => _coordinator?.BeginRun(startFloor);

  public void Show()
  {
    Canvas?.SetVisible(true);
    _coordinator?.Show();
    Canvas?.Values.Settle();
    _timeTicker?.StartTicking();
  }

  public void Hide()
  {
    _timeTicker?.StopTicking();
    _coordinator?.Hide();
    Canvas?.SetVisible(false);
  }

  public void RegisterHit(scrMarginTracker tracker, HitMargin hit)
  {
    if (_coordinator is not { IsVisible: true })
      return;
    // The judgment first, then its counts; then the storages see the hit as a moment of its own.
    Canvas.Hits.Register(hit);
    _coordinator.RegisterHit(CountsOf(tracker), hit);
    Canvas.Storages.Step();
  }

  public void RefreshAfterReset(scrMarginTracker tracker)
  {
    Canvas?.Hits.Clear();
    if (_coordinator is { IsVisible: true })
      _coordinator.RefreshAfterReset(CountsOf(tracker));
    Canvas?.Values.Settle();
    if (_coordinator is { IsVisible: true })
      _timeTicker?.StartTicking();
  }

  public void RefreshAfterDeath(scrMarginTracker tracker)
  {
    _timeTicker?.StopTicking();
    Canvas?.Hits.Clear();
    if (_coordinator is { IsVisible: true })
      _coordinator.RefreshAfterReset(CountsOf(tracker));
    Canvas?.Values.Settle();
  }

  public void RefreshAccuracy() => _coordinator?.RefreshAccuracy();

  /// <summary>Redraws every value while the overlay is shown; nothing while it is hidden.</summary>
  public void RefreshAll() => _coordinator?.RefreshAll();

  public void RefreshFloor() => _coordinator?.RefreshFloor();

  /// <summary>A hit finished with <paramref name="planet"/> as the one to follow.</summary>
  public void RefreshBpm(scrPlanet planet)
  {
    if (_coordinator is { IsVisible: true })
      _coordinator.RefreshBpm(_bpm.Read(planet));
  }

  public void RefreshTime(int framesPerSecond) => _coordinator?.RefreshTime(framesPerSecond);

  /// <summary>Frees glyphs pulled in for song titles. Only while the overlay is hidden.</summary>
  public void ReleaseFallbackGlyphs()
  {
    _fontLoader?.ReleaseFallbackGlyphs();
    _fonts?.ReleaseGlyphs();
  }

  // The game reports the tracker that changed; the overlay shows only the single player's.
  private JudgementSnapshot? CountsOf(scrMarginTracker tracker) =>
    _judgements.TryRead(tracker, out JudgementSnapshot counts) ? counts : null;

  public void Dispose()
  {
    Hide();
    _coordinator?.Dispose();
    _coordinator = null;
    _timeTicker = null;
    Canvas?.Dispose();
    Canvas = null;
    _gameHud?.Dispose();
    _gameHud = null;
    _rain.Dispose();
    _fonts?.Dispose();
    _fonts = null;
    _materials?.Dispose();
    _materials = null;
    _fontLoader?.Dispose();
    _fontLoader = null;
  }
}
