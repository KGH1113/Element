using System;
using System.Collections.Generic;
using Element.Application.Layout;
using Element.Domain.Layout;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Element.Infrastructure.Game.Hud;

/// <summary>
/// The game's HUD pieces Element moves and hides. Each is found on the screen
/// when first asked for; when a scene loads, the old objects are gone with it,
/// so each is found again and given what was set on it. Nothing runs between.
/// </summary>
internal sealed class GameHud : IGameHud, IDisposable
{
  private readonly Dictionary<string, HudPiece> _pieces = new();
  private readonly Action<string, Exception> _failed;
  private bool _disposed;

  /// <param name="failed">Told when finding or placing a piece failed; the piece is left as the game has it.</param>
  public GameHud(Action<string, Exception> failed)
  {
    _failed = failed;
    foreach (
      HudPiece piece in new HudPiece[]
      {
        new BuildLabelPiece(),
        new ErrorMeterPiece(),
        new EditorButtonPiece(GameParts.Otto, editor => editor.autoImage),
        new EditorButtonPiece(
          GameParts.NoFailButton,
          editor => editor.buttonNoFail != null ? editor.buttonNoFail.GetComponent<Image>() : null
        ),
        new DifficultyButtonPiece(),
      }
    )
      _pieces.Add(piece.Id, piece);
    SceneManager.sceneLoaded += OnSceneLoaded;
  }

  public int Version { get; private set; }

  public bool Has(string piece) => Ask(piece, nameof(Has), found => found.Has);

  public bool Drawn(string piece) => Ask(piece, nameof(Drawn), found => found.Drawn);

  public float PixelsPerUnit(string piece) => Ask(piece, nameof(PixelsPerUnit), found => found.PixelsPerUnit, 1f);

  public bool TryGetBounds(string piece, out Rect bounds)
  {
    Rect found = default;
    bool has = Ask(piece, nameof(TryGetBounds), item => item.TryGetBounds(out found));
    bounds = found;
    return has;
  }

  public void Place(string piece, Vector2 offset, float opacity) =>
    Ask(
      piece,
      nameof(Place),
      found =>
      {
        found.Place(offset, opacity);
        return true;
      }
    );

  public RectTransform Copy(string piece, Transform parent, out Rect screen)
  {
    Rect where = default;
    RectTransform copy = Ask<RectTransform>(piece, nameof(Copy), found => found.Copy(parent, out where));
    screen = where;
    return copy;
  }

  public void Release()
  {
    foreach (HudPiece piece in _pieces.Values)
      Run(piece.Id, nameof(Release), piece.Release);
  }

  /// <summary>
  /// The game laid a hit error meter out. A render draws its video with a meter
  /// it makes itself, long after the scene loaded: that one is set here.
  /// </summary>
  public void OnMeterLaidOut(scrHitErrorMeter meter)
  {
    // The screen's own meter is laid out while it wakes, when nothing can be put
    // around it yet, and then switched off: it is set once its scene has loaded.
    if (_disposed || meter == null || !meter.isActiveAndEnabled)
      return;
    HudPiece piece = _pieces[GameParts.ErrorMeter];
    Run(piece.Id, nameof(HudPiece.ApplyTo), () => piece.ApplyTo(meter.wrapperRectTransform));
  }

  // A new screen: its pieces are found and set as before.
  private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
  {
    foreach (HudPiece piece in _pieces.Values)
    {
      piece.Forget();
      Run(piece.Id, "Apply", piece.Apply);
    }
    Version++;
  }

  private T Ask<T>(string id, string what, Func<HudPiece, T> ask, T otherwise = default)
  {
    if (_disposed || id == null || !_pieces.TryGetValue(id, out HudPiece piece))
      return otherwise;
    try
    {
      return ask(piece);
    }
    catch (Exception exception)
    {
      _failed?.Invoke(id + " " + what, exception);
      return otherwise;
    }
  }

  private void Run(string id, string what, Action action)
  {
    try
    {
      action();
    }
    catch (Exception exception)
    {
      _failed?.Invoke(id + " " + what, exception);
    }
  }

  public void Dispose()
  {
    if (_disposed)
      return;
    SceneManager.sceneLoaded -= OnSceneLoaded;
    Release();
    _disposed = true;
  }
}
