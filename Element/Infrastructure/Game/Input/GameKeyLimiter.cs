using System;
using Element.Domain.KeyLimiter;
using Element.Infrastructure.Game.Patches;
using Element.Infrastructure.Game.Settings;

namespace Element.Infrastructure.Game.Input;

/// <summary>
/// Applies the Element key profile through ADOFAI's own key limiter
/// (<c>Persistence.keyLimiterKeys</c>). The game filters both Unity and async
/// keyboard input with it on the main thread, so no input hook is needed.
/// Only the in-memory caches change: the player's saved keys stay on disk and
/// return as soon as Element lets go, even after a crash.
/// </summary>
internal sealed class GameKeyLimiter : IDisposable
{
  private readonly Func<KeyLimiterSnapshot> _current;
  private readonly Func<string> _menuLabel;
  private readonly Func<string> _menuDescription;
  private KeyLimiterSnapshot _applied;
  private GameLimiterKeys _keys;

  /// <param name="menuLabel">What the pause menu's Key Limiter row reads while Element's keys apply.</param>
  /// <param name="menuDescription">The row's description then: where to change the keys.</param>
  public GameKeyLimiter(Func<KeyLimiterSnapshot> current, Func<string> menuLabel, Func<string> menuDescription)
  {
    _current = current;
    _menuLabel = menuLabel;
    _menuDescription = menuDescription;
  }

  /// <summary>True while the game's limiter uses Element's keys. Main thread only.</summary>
  public bool Active { get; private set; }

  public string MenuLabel => _menuLabel();

  public string MenuDescription => _menuDescription();

  /// <summary>Whether <paramref name="setting"/> is the pause menu's Key Limiter row and shows Element's keys.</summary>
  public bool OwnsMenuRow(PauseSettingButton setting) => Active && KeyLimiterMenuRow.IsRow(setting);

  /// <summary>Main thread, once per frame: two reference checks unless the profile changed.</summary>
  public void Tick()
  {
    KeyLimiterSnapshot next = _current();
    if (!ReferenceEquals(next, _applied))
    {
      Apply(next);
      return;
    }
    _keys?.EnsureApplied();
  }

  public void Dispose()
  {
    Release();
    _applied = null;
  }

  private void Apply(KeyLimiterSnapshot snapshot)
  {
    _applied = snapshot;
    if (snapshot == null || !snapshot.Enabled)
    {
      Release();
      return;
    }
    try
    {
      var next = new GameLimiterKeys(Persistence.keyLimiterKeys, snapshot);
      if (!Active)
        KeyLimiterPatches.Enable(this);
      _keys = next;
      _keys.EnsureApplied();
      SetActive(true);
    }
    catch
    {
      Release();
      throw;
    }
  }

  private void Release()
  {
    if (_keys == null && !Active)
      return;
    try
    {
      _keys?.Release();
      _keys = null;
      SetActive(false);
    }
    finally
    {
      KeyLimiterPatches.Disable(this);
    }
  }

  private void SetActive(bool active)
  {
    if (Active == active)
      return;
    Active = active;
    KeyLimiterMenuRow.Refresh(active);
  }
}
