using Element.Domain.Judgement;

namespace Element.Infrastructure.Game.Patches;

/// <summary>
/// A play as the game patches see it. Its handler keeps a failure from reaching
/// the game, which would stop the frame or the hit that called it.
/// </summary>
internal interface IGameplayHooks
{
  /// <summary>A play started from <paramref name="startFloor"/>.</summary>
  void BeginGameplay(int startFloor);

  /// <summary>The play ended or its scene is going away.</summary>
  void HideGameplay();

  void OnHit(scrMarginTracker tracker, HitMargin hit);

  /// <summary>The tracker restarted or went back to a checkpoint.</summary>
  void OnTrackerReset(scrMarginTracker tracker);

  void OnPlayerDied(scrMarginTracker tracker);

  void OnAccuracyChanged();

  /// <summary>A planet moved to the next tile. The chosen planet is still the one that left.</summary>
  void OnFloorChanged();

  /// <summary>
  /// A hit finished and <paramref name="planet"/> is the one to follow from now on: the one
  /// that landed, or the same one when the hit passed no tile. The game's chosen planet may
  /// still be the one that left.
  /// </summary>
  void OnPlanetChosen(scrPlanet planet);

  /// <summary>Whether the game may show its judgment text for <paramref name="hitMargin"/>.</summary>
  bool ShouldShowHitText(HitMargin hitMargin);

  /// <summary>The game left a mark on the track, not drawn yet.</summary>
  void OnMarkLeft(scrMissIndicator indicator, JudgementMark mark);
}
