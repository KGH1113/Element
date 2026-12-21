using System;
using System.Collections.Generic;
using Element.Application.Layout;
using Element.Configuration.Overlay;
using Element.Domain.Layout;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Ui.Widgets;
using UnityEngine;

namespace Element.Presentation.Overlay.Hud;

/// <summary>
/// The game's HUD pieces in the layout: one target for each, set from its
/// entry in the layout list. In the overlay editor a piece the game isn't
/// drawing at the moment (the hit error meter outside a level, "Autoplay"
/// while the player plays) shows as a faint copy where it would be, on this
/// layer behind the elements, so it can be found and placed.
/// </summary>
internal sealed class GamePartLayer : IDisposable
{
  // As faint as a copy reads as "it goes here", not as the piece.
  private const float StandInOpacity = .55f;

  private readonly RectTransform _layer;
  private readonly List<GamePartTarget> _targets = new();
  private readonly Dictionary<string, StandIn> _standIns = new();
  private IGameHud _hud;
  private bool _preview;
  private int _hudVersion = -1;

  public GamePartLayer(RectTransform layer) => _layer = layer;

  public IReadOnlyList<GamePartTarget> Targets => _targets;

  /// <summary>Counts up when the pieces were found again on a new screen.</summary>
  public int Version => _hud?.Version ?? 0;

  /// <summary>The game's HUD as Element reaches it; until it is given, there are no pieces.</summary>
  public void Use(IGameHud hud)
  {
    _hud = hud;
    _targets.Clear();
    if (hud == null)
      return;
    foreach (string id in GameParts.All)
      _targets.Add(new GamePartTarget(id, hud));
  }

  /// <summary>Each piece takes its entry in <paramref name="layouts"/> and is set as it says.</summary>
  public void Configure(List<OverlayLayoutSettings> layouts)
  {
    foreach (GamePartTarget target in _targets)
    {
      OverlayLayoutSettings settings = layouts?.Find(layout => GameParts.Is(layout) && layout.Id == target.Id);
      target.Configure(settings);
      target.SetPreview(_preview);
    }
  }

  /// <summary>The entries changed in place (an undo, a reset): each piece is set again.</summary>
  public void Apply()
  {
    foreach (GamePartTarget target in _targets)
      target.RefreshLayout();
  }

  public void SetPreview(bool preview)
  {
    _preview = preview;
    foreach (GamePartTarget target in _targets)
      target.SetPreview(preview);
    if (!preview)
      ClearStandIns();
  }

  /// <summary>Once a frame in the overlay editor: copies stand where pieces not drawn now would be.</summary>
  public void Tick()
  {
    if (!_preview || _hud == null)
      return;
    if (_hudVersion != _hud.Version)
    {
      // A new screen: its pieces look and stand elsewhere.
      _hudVersion = _hud.Version;
      ClearStandIns();
    }
    foreach (GamePartTarget target in _targets)
      Follow(target);
  }

  private void Follow(GamePartTarget target)
  {
    bool wanted = target.Available && !target.Drawn;
    _standIns.TryGetValue(target.Id, out StandIn standIn);
    if (!wanted)
    {
      standIn?.Hide();
      return;
    }
    if (standIn == null)
    {
      RectTransform copy = _hud.Copy(target.Id, _layer, out Rect screen);
      if (copy == null)
        return;
      standIn = new StandIn(copy, screen);
      _standIns[target.Id] = standIn;
    }
    standIn.Show(target.Bounds, target.Hidden ? StandInOpacity * OverlayElementTarget.HiddenFaint : StandInOpacity);
  }

  private void ClearStandIns()
  {
    foreach (StandIn standIn in _standIns.Values)
      standIn.Dispose();
    _standIns.Clear();
  }

  public void Dispose()
  {
    ClearStandIns();
    _targets.Clear();
  }

  // A still copy of a piece, kept at the piece's place and size on screen.
  private sealed class StandIn : IDisposable
  {
    private readonly RectTransform _copy;
    private readonly CanvasGroup _fade;
    private readonly Vector2 _size;
    private Rect _shown;

    public StandIn(RectTransform copy, Rect screen)
    {
      _copy = copy;
      _size = copy.rect.size;
      // A copy may carry its source's fade already; a second can't be added.
      _fade = copy.GetComponent<CanvasGroup>();
      if (_fade == null)
        _fade = copy.gameObject.AddComponent<CanvasGroup>();
      _fade.blocksRaycasts = false;
      _fade.interactable = false;
      // Sized once for the screen it was copied on; only its place follows.
      float pixels = _size.x > 0 ? screen.width / _size.x : 1;
      float canvas = _copy.parent != null ? Mathf.Max(.0001f, _copy.parent.lossyScale.x) : 1;
      _copy.localScale = Vector3.one * (pixels / canvas);
    }

    /// <summary>At <paramref name="bounds"/> (screen pixels from the top left), drawn at <paramref name="opacity"/>.</summary>
    public void Show(Rect bounds, float opacity)
    {
      if (_copy == null)
        return;
      if (!_copy.gameObject.activeSelf)
        _copy.gameObject.SetActive(true);
      if (!Mathf.Approximately(_fade.alpha, opacity))
        _fade.alpha = opacity;
      if (bounds == _shown)
        return;
      _shown = bounds;
      // The overlay canvas is drawn over the screen: its world space is the screen's pixels.
      _copy.position = new Vector3(bounds.center.x, Screen.height - bounds.center.y, _copy.position.z);
    }

    public void Hide()
    {
      if (_copy != null && _copy.gameObject.activeSelf)
        _copy.gameObject.SetActive(false);
    }

    public void Dispose()
    {
      if (_copy != null)
        UiFactory.Destroy(_copy.gameObject);
    }
  }
}
