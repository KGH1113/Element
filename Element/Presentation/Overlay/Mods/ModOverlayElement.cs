using System;
using System.Collections.Generic;
using Element.Application.Mods;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Domain.Overlay.Values;
using Element.Presentation.Localization;
using Element.Presentation.Overlay.Covers;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Fonts;
using ElementKit;
using ElementUI;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.Overlay.Mods;

/// <summary>
/// An element another mod draws. Element places it like a text or a shape;
/// the mod's <see cref="OverlayElement{TSettings}"/> shows its ElementUI body
/// inside it, from the settings Element keeps for it, and the element takes
/// the body's size. Without its mod it keeps its place, size and settings:
/// hidden in the game, a labeled box in the editor that can still be moved or
/// deleted. A mod's failure pauses only its element.
/// </summary>
internal sealed class ModOverlayElement : OverlayElementTarget
{
  private const float MaximumSize = 4000;
  private static readonly Vector2 PlaceholderMinimum = new(240, 56);
  private static readonly Vector2 StartSize = new(100, 100);

  private readonly ModElements _types;
  private readonly ScreenSurfaces _surfaces;
  private int _surfaceFrame = -1;
  private readonly ModBodyPanel _body;
  private readonly ModBodyPanel _placeholder;
  private string _placeholderLine;
  private Vector2 _placeholderSize;
  private int _language;
  private ElementClass _class;
  private OverlayElement _instance;
  private string _loaded;

  // What the instance saved right after it loaded: a toolbar press that changed nothing saves the same.
  private string _saved;
  private int _typesVersion = -1;
  private bool _preview;
  private bool _faulted;
  private Vector2 _size = PlaceholderMinimum;

  // What the mod asked to keep (e.Keep) and the scale with it, taken after its polls.
  private bool _keep;
  private float? _keptScale;

  public ModOverlayElement(Transform parent, ModElements types, OverlayFonts fonts, ScreenSurfaces surfaces)
    : base(parent, "Mod element")
  {
    _types = types;
    _surfaces = surfaces;
    _body = new ModBodyPanel(Rect, "Mod body", fonts);
    _placeholder = new ModBodyPanel(Rect, "Placeholder", fonts);
    _body.Resized += BodyResized;
  }

  /// <summary>The kind that draws this element; null while its mod is missing or off.</summary>
  public ElementClass Class => _class;

  public OverlayElement ToolbarOwner => Drawn ? _instance : null;

  public View Toolbar(out ViewModel model)
  {
    model = null;
    if (ToolbarOwner == null)
      return null;
    try
    {
      return _instance.RunToolbar(Korean, out model);
    }
    catch (Exception exception)
    {
      Fault("opening its toolbar", exception);
      return null;
    }
  }

  /// <summary>Once a frame while its toolbar shows: the polls its toolbar made (vm.Poll). One that fails pauses the element.</summary>
  public void RunToolbarPolls(ViewModel controls)
  {
    if (controls is not IEditorPolls polls || _faulted)
      return;
    try
    {
      polls.RunPolls();
    }
    catch (Exception exception)
    {
      Fault("reading its mod for its toolbar", exception);
    }
  }

  // The controls already changed the placed instance. Keep its body and the saved layout together.
  // A press that changed nothing (Element's own Edit or Grow from, a choice picked again) is no step,
  // even for an element whose settings were never written: they still save as they loaded.
  public bool SaveToolbar()
  {
    try
    {
      string data = _instance.RunSave();
      if (data == _loaded || data == _saved)
        return false;
      _instance.RunSettingsChanged();
      Settings.Mod.Data = _loaded = _saved = data;
      return true;
    }
    catch (Exception exception)
    {
      Fault("saving its toolbar changes", exception);
      return false;
    }
  }

  /// <summary>The fonts its mod draws with, so Element keeps them loaded.</summary>
  public IEnumerable<string> UsedFonts => _body.UsedFonts;

  /// <summary>Whether its mod draws it right now.</summary>
  public bool Drawn => _instance != null && !_faulted && _body.Shown;

  public override string Label =>
    _class != null ? L(_class.Info.KoreanName, _class.Info.EnglishName)
    : !string.IsNullOrEmpty(Settings?.Mod?.KoreanName) ? L(Settings.Mod.KoreanName, Settings.Mod.EnglishName)
    : TemplateId.Length > 0 ? "[" + TemplateId + "]"
    : L("모드 요소", "Mod element");

  /// <summary>What players read when they try to edit an element its mod can't draw now.</summary>
  public string Unavailable
  {
    get
    {
      string mod = OverlayElementKinds.ModOf(TemplateId);
      if (_faulted)
        return L(
          mod + " 모드에서 오류가 나서 이 요소를 멈췄어요. 모드를 업데이트하거나 만든 분께 알려 주세요.",
          mod + " stopped with an error, so this element is paused. Update the mod or tell its author."
        );
      if (_types != null && _types.NeedsNewerElement(TemplateId))
        return L(
          mod + " 모드가 더 새 Element에 맞춰져 있어요. Element를 업데이트하면 보여요.",
          mod + " is made for a newer Element. Update Element to see this element."
        );
      return _types != null && _types.IsTurnedOff(TemplateId)
        ? L(
          mod + " 모드가 꺼져 있어요. UMM에서 켜면 다시 보여요.",
          mod + " is turned off. Turn it on in UMM to see this element."
        )
        : L(
          mod + " 모드가 있어야 보여요. 설치하면 그대로 돌아와요.",
          "This needs " + mod + ". Install it and the element comes back as it was."
        );
    }
  }

  protected override bool TryGetLocalContent(out Rect local)
  {
    local = Rect.rect;
    return true;
  }

  protected override void ApplyContent()
  {
    Settings.Mod ??= new OverlayModSettings();
    _typesVersion = _types?.Version ?? -1;
    ElementClass type = _types?.Find(TemplateId);
    if (!ReferenceEquals(type, _class))
    {
      DestroyInstance();
      _class = type;
      _faulted = false;
      if (_class != null)
        CreateInstance();
    }
    else if (_instance != null && !_faulted && _loaded != (Settings.Mod.Data ?? string.Empty))
      Reload();
    if (_class != null)
    {
      Settings.Mod.KoreanName = _class.Info.KoreanName ?? string.Empty;
      Settings.Mod.EnglishName = _class.Info.EnglishName ?? string.Empty;
    }
    FollowSize();
    ShowPlaceholder();
    // Its mod may have come or gone, which decides whether it draws at all.
    CoverChanged();
  }

  // Added in the middle; the editor places it from there.
  protected override void ResetPose()
  {
    Vector2 center = new(.5f, .5f);
    SetPose(Rect, center, center, Vector2.zero, _size);
    if (Rect.localScale != Vector3.one)
      Rect.localScale = Vector3.one;
  }

  public override void SetPreview(bool preview)
  {
    if (_preview == preview)
      return;
    _preview = preview;
    base.SetPreview(preview);
    Show();
    if (Settings == null)
      return;
    FollowSize();
    ShowPlaceholder();
  }

  public void SetFonts(OverlayFonts fonts)
  {
    _body.SetFonts(fonts);
    _placeholder.SetFonts(fonts);
  }

  /// <summary>Once a frame while the overlay is shown: the body follows what it reads, Element follows its size.</summary>
  public override void Refresh(OverlayValueMask changes, bool settle)
  {
    if (Settings == null)
      return;
    FollowFields(changes);
    if (_types != null && _types.Version != _typesVersion)
    {
      ApplyContent();
      return;
    }
    // Before the returns below: without its mod the box still says why.
    if (_preview && _language != Locale.Version)
      ShowPlaceholder();
    if (_instance == null || _faulted || !Enabled)
      return;
    Show();
    try
    {
      // A screen layer polls after layout, when this frame's covers are known.
      if (_instance.Surface == null)
        _instance.RunPolls();
      TakeKept();
    }
    catch (Exception exception)
    {
      Fault("reading its mod", exception);
      return;
    }
    Exception error = _body.Tick(PixelsPerUnit);
    if (error != null)
    {
      Fault("drawing", error);
      return;
    }
    FollowSize();
  }

  private void CreateInstance()
  {
    OverlayElement instance = _class.Create(out Exception error);
    if (instance == null)
    {
      _faulted = true;
      _types?.Failed(_class, "being made", error);
      return;
    }
    _instance = instance;
    instance.Kept = Keep;
    if (_class.Info.ScreenSurface)
    {
      instance.Surface = new ScreenSurfaceState();
      _surfaces.Elements.Add(this);
    }
    _loaded = Settings.Mod.Data ?? string.Empty;
    try
    {
      instance.RunLoad(_loaded);
      _saved = instance.RunSave();
      Show();
    }
    catch (Exception exception)
    {
      Fault("starting", exception);
      return;
    }
    Exception drawn = _body.Show(instance.RunBody);
    if (drawn != null)
      Fault("drawing", drawn);
  }

  // Whether an editor shows it and in which language: what its body reads.
  private void Show()
  {
    if (_instance == null || _faulted)
      return;
    try
    {
      _instance.RunShow(_preview, Korean);
    }
    catch (Exception exception)
    {
      Fault("showing", exception);
    }
  }

  // The player changed the settings: undo, Cancel or the editing screen's Done.
  private void Reload()
  {
    _loaded = Settings.Mod.Data ?? string.Empty;
    try
    {
      _instance.RunLoad(_loaded);
      _saved = _instance.RunSave();
    }
    catch (Exception exception)
    {
      Fault("loading its settings", exception);
    }
  }

  private void Fault(string doing, Exception exception)
  {
    _faulted = true;
    RemoveSurface();
    _types?.Failed(_class, doing, exception);
    _body.Clear();
    FollowSize();
    ShowPlaceholder();
    CoverChanged();
  }

  // Its mod draws anything inside the box, so the box is what it covers.
  public override bool TryGetCoverBounds(out LayoutBounds screenTopLeft)
  {
    screenTopLeft = default;
    return Drawn && base.TryGetCoverBounds(out screenTopLeft);
  }

  public override void Rasterize(ViewerCoverRuns runs)
  {
    if (!OnScreen || !Drawn)
      return;
    Rect bounds = Bounds;
    runs.FillRect(bounds.x, bounds.y, bounds.width, bounds.height);
  }

  private void Keep(float? scale)
  {
    _keep = true;
    if (scale is float value && value > 0 && !float.IsInfinity(value) && !float.IsNaN(value))
      _keptScale = value;
  }

  // The mod changed its settings or scale in code: they go into the layout as
  // a player's change would, but only on the placed element, never into an
  // editor's copy, which waits until the editor closes.
  private void TakeKept()
  {
    if (!_keep || _preview || _instance == null || Settings == null)
      return;
    _keep = false;
    string data = _instance.RunSave();
    if (data != _loaded)
    {
      Settings.Mod.Data = _loaded = data;
      _instance.RunSettingsChanged();
    }
    if (_keptScale is float scale)
    {
      _keptScale = null;
      Settings.Scale = scale;
      ApplyPosition();
    }
  }

  public bool SurfaceShown => _instance?.Surface?.Shown.Value == true;

  public bool SurfaceVisible => Drawn && OnScreen && !_surfaces.SettingsOpen;

  // A canvas can be rendered more than once in a frame. A move or a final
  // hide still reaches the mod immediately, even when its canvas stops ticking.
  public void UpdateSurface(Rect bounds, bool shown, List<Rect> covers)
  {
    if (_instance?.Surface == null)
      return;
    try
    {
      bool changed = _instance.Surface.Update(bounds, shown, covers);
      if (changed)
        _instance.RunScreenChanged();
      if (changed || (shown && _surfaceFrame != Time.frameCount))
      {
        _surfaceFrame = Time.frameCount;
        _instance.RunPolls();
        TakeKept();
      }
    }
    catch (Exception exception)
    {
      if (!_faulted)
        Fault("updating its screen layer", exception);
    }
  }

  public void HideSurface()
  {
    if (_instance?.Surface != null)
      UpdateSurface(_instance.Surface.Bounds.Value, false, null);
  }

  private void RemoveSurface()
  {
    if (_instance?.Surface == null)
      return;
    _surfaces.Elements.Remove(this);
    HideSurface();
  }

  private void DestroyInstance()
  {
    RemoveSurface();
    _body.Clear();
    _instance = null;
    _loaded = null;
    _keep = false;
    _keptScale = null;
  }

  private void BodyResized()
  {
    if (Settings != null)
      FollowSize();
  }

  // The size its body takes; without its mod, the saved one, or room for the reason.
  private void FollowSize()
  {
    Vector2 size = Drawn ? Valid(_body.Size) : Vector2.Max(Saved, _preview ? PlaceholderMinimum : Vector2.one);
    if (Drawn)
    {
      Settings.Mod.Width = size.x;
      Settings.Mod.Height = size.y;
    }
    if (_size == size)
      return;
    _size = size;
    Rect.sizeDelta = size;
    ContentSizeChanged();
  }

  private Vector2 Saved =>
    Settings?.Mod != null && Settings.Mod.Width >= 1 && Settings.Mod.Height >= 1
      ? Valid(new Vector2(Settings.Mod.Width, Settings.Mod.Height))
      : StartSize;

  // In the editor, a box saying why the element is empty; in the game, nothing.
  private void ShowPlaceholder()
  {
    _language = Locale.Version;
    string line = _preview && !Drawn ? PlaceholderLine : null;
    if (line == null)
    {
      _placeholderLine = null;
      _placeholder.Clear();
      return;
    }
    if (line == _placeholderLine && _placeholderSize == _size && _placeholder.Shown)
      return;
    _placeholderLine = line;
    _placeholderSize = _size;
    Vector2 size = _size;
    _placeholder.Show(() => Placeholder(line, size));
  }

  private static View Placeholder(string line, Vector2 size) =>
    UI.Text(line)
      .Font(ElementUI.Font.Body.Sized(Mathf.Clamp(size.y * .32f, 14, 28)))
      .Foreground(new Color(1, 1, 1, .6f))
      .TextAlignment(TextAlign.Center)
      .LineLimit(1)
      .Frame(maxWidth: Mathf.Max(1, size.x - 24))
      .Frame(width: size.x, height: size.y)
      .Background(new Color(1, 1, 1, .08f), 10);

  private string PlaceholderLine
  {
    get
    {
      string mod = OverlayElementKinds.ModOf(TemplateId);
      return _faulted ? L(mod + " 오류로 멈춤", mod + " stopped")
        : _types != null && _types.IsTurnedOff(TemplateId) ? L(mod + " 모드가 꺼져 있어요", mod + " is off")
        : L(mod + " 모드가 필요해요", "Needs " + mod);
    }
  }

  // Pixels on screen (or in OrbitRender's video) per unit of the element.
  private float PixelsPerUnit
  {
    get
    {
      Rect bounds = CanvasRectBounds;
      return _size.x > 0 && bounds.width > 0 ? bounds.width * CanvasScale / _size.x : CanvasScale;
    }
  }

  private static Vector2 Valid(Vector2 size) =>
    new(
      float.IsNaN(size.x) || float.IsInfinity(size.x) ? 1 : Mathf.Clamp(size.x, 1, MaximumSize),
      float.IsNaN(size.y) || float.IsInfinity(size.y) ? 1 : Mathf.Clamp(size.y, 1, MaximumSize)
    );

  public override void Dispose()
  {
    DestroyInstance();
    _placeholder.Dispose();
    base.Dispose();
  }
}
