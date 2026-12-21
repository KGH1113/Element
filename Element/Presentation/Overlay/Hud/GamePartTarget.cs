using Element.Application.Layout;
using Element.Configuration.Overlay;
using Element.Domain.Layout;
using Element.Presentation.Overlay.Elements;
using UnityEngine;

namespace Element.Presentation.Overlay.Hud;

/// <summary>
/// One of the game's HUD pieces as the layout editor arranges it: it moves,
/// keeping the game's size, and hides. Its entry keeps the move in the piece's
/// own canvas units, so it stays where it was put at any screen size.
/// </summary>
internal sealed class GamePartTarget : IHideableLayoutTarget
{
  private readonly IGameHud _hud;
  private OverlayLayoutSettings _settings;
  private Vector2 _staged;
  private bool _isStaged;
  private bool _preview;

  public GamePartTarget(string id, IGameHud hud)
  {
    Id = id;
    _hud = hud;
  }

  public string Id { get; }

  public string TemplateId => OverlayElementKinds.GamePart;

  public string Label => Id;

  public Rect Bounds => _hud != null && _hud.TryGetBounds(Id, out Rect bounds) ? bounds : default;

  public Rect SelectionBounds => Available ? Bounds : default;

  /// <summary>On this screen, with its entry: what isn't here can't be picked.</summary>
  public bool Available => _settings != null && _hud != null && _hud.Has(Id) && Bounds.width > 0;

  /// <summary>Never deleted: hidden instead.</summary>
  public bool Enabled => true;

  public float EffectiveScale => 1;

  public bool Hidden => _settings != null && !_settings.Visible;

  /// <summary>Whether the game draws it at the moment; else the editor shows a copy where it would be.</summary>
  public bool Drawn => _hud != null && _hud.Drawn(Id);

  /// <summary>Its entry; the piece is set as it says.</summary>
  public void Configure(OverlayLayoutSettings settings)
  {
    _settings = settings;
    _isStaged = false;
    Apply();
  }

  public void SetBounds(Rect bounds)
  {
    if (_settings == null || !_hud.TryGetBounds(Id, out Rect current) || current.width <= 0)
      return;
    // Only moved: its size stays the game's, so a scale asked for moves nothing.
    LayoutBounds kept = OverlayLayoutGeometry.KeepVisible(
      new LayoutBounds(
        bounds.center.x - current.width * .5f,
        bounds.center.y - current.height * .5f,
        current.width,
        current.height
      ),
      Screen.width,
      Screen.height
    );
    Vector2 shift = new(kept.X - current.x, kept.Y - current.y);
    if (shift.sqrMagnitude < .0001f)
      return;
    _staged = Offset + shift / _hud.PixelsPerUnit(Id);
    _isStaged = true;
    Apply();
  }

  public void CommitLayout(bool reselectAnchor, bool initialize = false) => Commit();

  public void CommitLayout(Anchor9 anchor) => Commit();

  private void Commit()
  {
    if (!_isStaged || _settings == null)
      return;
    _settings.OffsetX = Round(_staged.x);
    _settings.OffsetY = Round(_staged.y);
    _settings.Customized = _settings.OffsetX != 0 || _settings.OffsetY != 0;
    _isStaged = false;
    Apply();
  }

  // Hundredths of a unit: enough to land on a pixel, short in the saved file.
  private static float Round(float value) => Mathf.Round(value * 100) / 100;

  /// <summary>Deleting leaves it: the game's pieces are hidden instead.</summary>
  public void SetEnabled(bool enabled) { }

  public void SetHidden(bool hidden)
  {
    if (_settings == null)
      return;
    _settings.Visible = !hidden;
    _settings.VisibleFormula = string.Empty;
    Apply();
  }

  /// <summary>In the overlay editor a hidden piece is drawn faint, to be found and picked.</summary>
  public void SetPreview(bool preview)
  {
    _preview = preview;
    Apply();
  }

  public void RefreshLayout()
  {
    _isStaged = false;
    Apply();
  }

  /// <summary>Back where the game puts it; shown or hidden as it was.</summary>
  public void ResetLayout()
  {
    if (_settings == null)
      return;
    _settings.OffsetX = _settings.OffsetY = 0;
    _settings.Customized = false;
    _isStaged = false;
    Apply();
  }

  private Vector2 Offset =>
    _isStaged ? _staged
    : _settings != null ? new Vector2(_settings.OffsetX, _settings.OffsetY)
    : Vector2.zero;

  /// <summary>Sets the piece as its entry says, or as a move being made.</summary>
  public void Apply()
  {
    if (_hud == null)
      return;
    float opacity =
      _settings == null || _settings.Visible ? 1
      : _preview ? OverlayElementTarget.HiddenFaint
      : 0;
    _hud.Place(Id, Offset, opacity);
  }

  /// <summary>
  /// A still copy of what the piece draws, or would, under <paramref name="parent"/>,
  /// and where it is in screen pixels from the bottom left: the order panel's picture.
  /// </summary>
  public RectTransform Snapshot(Transform parent, out Rect screen)
  {
    screen = default;
    return _hud?.Copy(Id, parent, out screen);
  }

  /// <summary>Whether its entry leaves the piece as the game draws it.</summary>
  public bool Untouched => GameParts.Untouched(_settings);
}
