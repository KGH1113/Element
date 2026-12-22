using System;
using System.Collections.Generic;
using System.Linq;
using Element.Application.Input;
using Element.Application.KeyViewer;
using Element.Application.Layout;
using Element.Application.Mods;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Domain.Overlay.Defaults;
using Element.Domain.Overlay.Values;
using Element.Presentation.Overlay.Covers;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Hud;
using Element.Presentation.Overlay.Images;
using Element.Presentation.Overlay.Migration;
using Element.Presentation.Overlay.Values;
using Element.Presentation.Ui.Widgets;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Element.Presentation.Overlay.Canvas;

/// <summary>
/// The overlay canvas and its elements, kept in step with the saved layout
/// list. Every kind makes its elements on one layer, stacked in the list's
/// order: the last one draws in front.
/// </summary>
internal sealed class OverlayCanvasHost : IDisposable
{
  public GameObject Root { get; private set; }
  public OverlayValues Values { get; } = new();

  /// <summary>The clock and the frame time, put into <see cref="Values"/> once a frame.</summary>
  public ClockValues Clock { get; }

  /// <summary>The keys held down, put into <see cref="Values"/> key event by key event.</summary>
  public OverlayKeyPump Keys { get; } = new();
  public Func<KeyViewerSettings> ViewerSettings { get; set; }
  public Func<Vector2> WindowPoints { get; set; }

  public float ViewerReferenceScale() =>
    KeyViewerScale.Reference(
      new Vector2(Screen.width, Screen.height),
      WindowPoints?.Invoke() ?? default,
      LayoutSettings
    );

  public IKeyViewerAxes ViewerAxes { get; set; }
  public Shader ViewerRainShader { get; set; }
  public KeyViewerImport ViewerImport { get; set; }
  public KeyViewerCounts ViewerCounts { get; set; } = new();

  /// <summary>The name a key viewer's key is bound by for a key or mouse button pressed (such as "LEFT CTRL").</summary>
  public Func<KeyCode, string> KeyBinding { get; set; }
  public Action<KeyViewerSettings, List<OverlayLayoutSettings>> ViewersChanged { get; set; }
  public KeyViewerInput ViewerInput { get; }

  /// <summary>The judgment just made.</summary>
  public HitValues Hits { get; }

  /// <summary>Every element's storages, run after each game event and once a frame.</summary>
  public OverlayStorages Storages { get; }
  private readonly List<OverlayElementTarget> _elements = new();
  private readonly HashSet<string> _defaultIds = new();
  private readonly OverlayElementKind[] _kinds;
  private readonly ModElementKind _mods;
  private readonly ComboGroupFit _comboFit;
  private readonly Action<OverlayElementTarget> _contentChanged;

  private List<OverlayLayoutSettings> _layoutSettings = new();
  private OverlayFonts _fonts;
  private bool _visible;
  private bool _layoutPreview;
  private int _settles;

  /// <summary>Values from outside the game's events, written into <see cref="Values"/> each frame.</summary>
  public IOverlayValueFeed Feed { get; set; }

  /// <summary>The element types other mods add; without it their elements wait as if the mod were missing.</summary>
  public ModElements ModElements { get; set; }

  public ScreenSurfaces Surfaces { get; } = new();

  public IReadOnlyList<IOverlayLayoutTarget> LayoutTargets => _elements;

  /// <summary>The game's own HUD pieces the layout moves and hides.</summary>
  public GamePartLayer GamePartLayer { get; }

  /// <summary>The game's HUD as Element reaches it; set before the layouts are first configured.</summary>
  public IGameHud GameHud
  {
    set => GamePartLayer.Use(value);
  }
  internal List<OverlayLayoutSettings> LayoutSettings => _layoutSettings;
  public bool CanShowText => _fonts != null;

  /// <summary>The fonts texts draw with; null when the bundled font could not load.</summary>
  public OverlayFonts Fonts => _fonts;

  /// <summary>The images shapes are filled with; they draw nothing until it has the Images folder.</summary>
  public OverlayImages Images { get; } = new();

  /// <summary>The converted built-ins: kept hidden when deleted, so Reset all can bring them back.</summary>
  public IReadOnlyCollection<string> DefaultIds => _defaultIds;

  public OverlayCanvasHost()
  {
    ViewerInput = new KeyViewerInput(Keys);
    Clock = new ClockValues(Values);
    Hits = new HitValues(Values);
    Storages = new OverlayStorages(Values);
    Keys.Subscribe(new KeyValues(Values, Storages.Step));
    Root = new GameObject("Element Overlay");
    if (UnityEngine.Application.isPlaying)
      Object.DontDestroyOnLoad(Root);

    UnityEngine.Canvas canvas = Root.AddComponent<UnityEngine.Canvas>();
    canvas.renderMode = RenderMode.ScreenSpaceOverlay;

    CanvasScaler scaler = Root.AddComponent<CanvasScaler>();
    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
    scaler.referenceResolution = new Vector2(
      OverlayLayoutPosition.ReferenceWidth,
      OverlayLayoutPosition.ReferenceHeight
    );
    scaler.matchWidthOrHeight = 0.5f;

    // Frame order: texts, shapes, then other mods' elements.
    TextElementKind texts = new(this);
    _mods = new ModElementKind(this);
    _kinds = new OverlayElementKind[] { texts, new ShapeElementKind(this), new ViewerElementKind(this), _mods };
    // The game's own pieces stand behind every element: their copies too, in the editor.
    GamePartLayer = new GamePartLayer((RectTransform)CreateLayer("Game parts"));
    Transform layer = CreateLayer("Elements");
    foreach (OverlayElementKind kind in _kinds)
      kind.Layer = layer;
    _comboFit = new ComboGroupFit(texts.Elements);
    _contentChanged = OnContentChanged;
    foreach (OverlayDefaultElement element in OverlayElementDefaults.All)
      _defaultIds.Add(element.Id);

    Root.AddComponent<OverlayViewportWatcher>().Initialize(this);

    Root.SetActive(false);
  }

  /// <summary>Text elements need the overlay fonts; without them only shapes are shown.</summary>
  public void SetFonts(OverlayFonts fonts)
  {
    _fonts = fonts;
    foreach (OverlayElementKind kind in _kinds)
      kind.SetFonts(fonts);
  }

  public void SetVisible(bool visible)
  {
    _visible = visible;
    if (Root != null)
      Root.SetActive(_visible || _layoutPreview);
    if (!_visible && !_layoutPreview)
      Surfaces.Hide();
  }

  public void ConfigureLayouts(List<OverlayLayoutSettings> layouts, List<OverlayStorageSettings> storages = null)
  {
    _layoutSettings = layouts ?? new List<OverlayLayoutSettings>();
    // Storages are values elements read: they are there before the elements read their formulas.
    storages ??= Storages.Settings;
    OverlayElementMigration.CollectStorages(_layoutSettings, storages);
    Storages.Configure(storages);
    for (int i = _elements.Count - 1; i >= 0; i--)
    {
      OverlayElementTarget element = _elements[i];
      OverlayLayoutSettings settings = FindSettings(element.Id);
      if (settings != null && settings.TemplateId == element.TemplateId)
        element.Configure(settings);
      else
        Remove(element);
    }
    foreach (OverlayLayoutSettings settings in _layoutSettings)
    {
      if (settings == null || string.IsNullOrEmpty(settings.Id) || Find(settings.Id) != null)
        continue;
      Create(settings);
    }
    ApplyOrder();
    GamePartLayer.Configure(_layoutSettings);
    _comboFit.Pending = true;
    // Every image the layouts can show is read now, not when a condition first gives it during play.
    Images.Retain(_layoutSettings, ViewerElementKind.Assets(ViewerSettings?.Invoke(), _layoutSettings, fonts: false));
    NotifyViewers();
  }

  /// <summary>
  /// Stacks the elements in the saved list's order, the last in front. Call
  /// after the order changes; elements already in place aren't touched.
  /// </summary>
  public void ApplyOrder()
  {
    int index = 0;
    foreach (OverlayLayoutSettings settings in _layoutSettings)
    {
      OverlayElementTarget element = settings == null ? null : Find(settings.Id);
      if (element != null && element.DrawAt(index))
        index++;
    }
  }

  /// <summary>
  /// Adds <paramref name="settings"/>, made by its kind (see
  /// <see cref="TextElementKind.NewSettings"/> and the others), and its
  /// element; null when no kind can draw it now.
  /// </summary>
  public OverlayElementTarget Add(OverlayLayoutSettings settings)
  {
    OverlayElementKind kind = settings == null ? null : KindOf(settings.TemplateId);
    if (kind == null || !kind.CanCreate)
      return null;
    _layoutSettings.Add(settings);
    OverlayElementTarget element = Create(settings);
    ApplyOrder();
    return element;
  }

  private OverlayElementTarget Create(OverlayLayoutSettings settings)
  {
    OverlayElementKind kind = KindOf(settings.TemplateId);
    if (kind == null || !kind.CanCreate)
      return null;
    OverlayElementTarget element = kind.Create();
    element.ContentChanged += _contentChanged;
    _elements.Add(element);
    element.SetPreview(_layoutPreview);
    element.Configure(settings);
    return element;
  }

  private OverlayElementKind KindOf(string templateId)
  {
    foreach (OverlayElementKind kind in _kinds)
      if (kind.Owns(templateId))
        return kind;
    return null;
  }

  private void Remove(OverlayElementTarget element)
  {
    element.ContentChanged -= _contentChanged;
    element.Dispose();
    _elements.Remove(element);
    foreach (OverlayElementKind kind in _kinds)
      if (kind.Forget(element))
        break;
  }

  /// <summary>
  /// Destroys elements deleted or undone during an editing session. Call only
  /// after the editor's history is discarded; undo needs the hidden elements.
  /// </summary>
  public void PruneDisabledInstances()
  {
    for (int i = _elements.Count - 1; i >= 0; i--)
    {
      OverlayElementTarget element = _elements[i];
      if (element.Enabled || _defaultIds.Contains(element.Id))
        continue;
      string id = element.Id;
      Remove(element);
      _layoutSettings.RemoveAll(settings => settings != null && settings.Id == id);
    }
    // Fonts tried in the editor and no longer used go with them; other mods' elements keep theirs.
    _fonts?.Retain(
      _layoutSettings,
      _mods.UsedFonts().Concat(ViewerElementKind.Assets(ViewerSettings?.Invoke(), _layoutSettings, fonts: true))
    );
    Images.Retain(_layoutSettings, ViewerElementKind.Assets(ViewerSettings?.Invoke(), _layoutSettings, fonts: false));
  }

  public void SetLayoutPreview(bool preview)
  {
    _layoutPreview = preview;
    if (!preview)
      Surfaces.SetPanels(null);
    SetVisible(_visible);
    foreach (OverlayElementTarget element in _elements)
      element.SetPreview(preview);
    GamePartLayer.SetPreview(preview);
    NotifyViewers();
  }

  public void ApplyLayouts()
  {
    Storages.Configure(Storages.Settings);
    ApplyOrder();
    foreach (OverlayElementTarget element in _elements)
      element.Apply();
    foreach (OverlayElementKind kind in _kinds)
      kind.Applied();
    GamePartLayer.Apply();
    NotifyViewers();
  }

  private void NotifyViewers()
  {
    if (!_layoutPreview)
      ViewersChanged?.Invoke(ViewerSettings?.Invoke(), _layoutSettings);
  }

  public void TickLayoutPreview() => Tick();

  /// <summary>Once per frame, shown or not. While nothing shows, only the elements of other mods follow their mods.</summary>
  public void TickHidden()
  {
    if (Root != null && !Root.activeSelf)
      _mods.FollowMods();
  }

  /// <summary>Once per frame while the canvas is shown: redraws what changed.</summary>
  internal void Tick() => Tick(UnityEngine.Time.frameCount);

  internal void Tick(int frame)
  {
    _fonts?.Tick();
    Images.Tick();
    Clock.Tick(frame);
    // Each key event is a moment of its own for the storages, then the frame is one.
    Keys.Tick(frame, Clock.Now);
    Storages.Step();
    Feed?.Pump(Values);
    OverlayValueMask changes = Values.TakeChanges();
    bool settle = _settles != Values.Settles;
    _settles = Values.Settles;
    // Each refresh is a mask test unless its values, the theme or its scale changed.
    for (int i = 0; i < _kinds.Length; i++)
      _kinds[i].Tick(changes, settle);
    if (_comboFit.Pending)
      _comboFit.Fit();
    GamePartLayer.Tick();
  }

  private void OnContentChanged(OverlayElementTarget element)
  {
    if (element.PendingFit)
      _comboFit.Pending = true;
  }

  private Transform CreateLayer(string name)
  {
    GameObject layer = new(name, typeof(RectTransform));
    RectTransform rect = layer.GetComponent<RectTransform>();
    rect.SetParent(Root.transform, false);
    rect.anchorMin = Vector2.zero;
    rect.anchorMax = Vector2.one;
    rect.offsetMin = rect.offsetMax = Vector2.zero;
    return rect;
  }

  private OverlayElementTarget Find(string id)
  {
    foreach (OverlayElementTarget element in _elements)
      if (element.Id == id)
        return element;
    return null;
  }

  private OverlayLayoutSettings FindSettings(string id)
  {
    foreach (OverlayLayoutSettings settings in _layoutSettings)
      if (settings != null && settings.Id == id)
        return settings;
    return null;
  }

  public void Dispose()
  {
    if (Root == null)
      return;

    Root.SetActive(false);
    foreach (OverlayElementTarget element in _elements)
    {
      element.ContentChanged -= _contentChanged;
      element.Dispose();
    }
    _elements.Clear();
    GamePartLayer.Dispose();
    ViewerInput.Dispose();
    Images.Dispose();
    foreach (OverlayElementKind kind in _kinds)
      kind.Clear();
    UiFactory.Destroy(Root);
    Root = null;
  }
}
