using System;
using System.Collections.Generic;
using Element.Application.Judgement;
using Element.Configuration.Gameplay;
using Element.Domain.Judgement;

namespace Element.Infrastructure.Game.Play;

/// <summary>
/// Holds the game to the judgment limit the way ADOFAI holds it to its own Limit Judgments: a
/// limited judgment doesn't pass its tile, and the player fails on that press with the game's
/// line for it on the fail screen. The overlay, the attempt count and TUFReplay see an ordinary fail.
/// </summary>
internal sealed class JudgementLimiter
{
  private readonly JudgementLimitRun _run;
  private readonly Action<string, Exception> _logException;

  // The level that starts again once its fail screen is up.
  private scrController _restarting;

  public JudgementLimiter(JudgementLimitRun run, Action<string, Exception> logException)
  {
    _run = run;
    _logException = logException;
  }

  /// <summary>A level starts, from its first tile or a checkpoint.</summary>
  public void Begin()
  {
    _restarting = null;
    _run.Begin();
  }

  /// <summary>Whether a press judged <paramref name="hit"/> leaves the planet on its tile.</summary>
  public bool Refuses(HitMargin hit) => _run.Rule.Limits(hit);

  /// <summary>
  /// A press judged <paramref name="hit"/> passed no tile: fails the player if the judgment is
  /// limited and limited presses aren't only ignored. No Fail and free roam keep the player
  /// alive, as they do under ADOFAI's own limit. True when the player failed.
  /// </summary>
  public bool Fail(scrPlayer player, HitMargin hit)
  {
    JudgementLimitRule rule = _run.Rule;
    if (rule.Action == JudgementLimitAction.Ignore || !rule.Limits(hit))
      return false;
    scrController controller = ADOBase.controller;
    if (!player.alive || !controller.gameworld || controller.noFail || player.currFloor.freeroam)
      return false;

    bool restarts = rule.Action == JudgementLimitAction.Restart;
    bool explodes = controller.instantExplode;
    try
    {
      // A level that starts again right away skips the planets crumbling first.
      controller.instantExplode = explodes || restarts;
      // Any other death asks the tile first, and one marked safe would let the player live.
      player.DieByHitbox(Message(hit));
      // A replay stops where the recorded run did; TUFReplay ends it at the recorded retry.
      if (restarts && !_run.Replaying)
        _restarting = controller;
      return true;
    }
    catch (Exception exception)
    {
      _logException("Fail on a limited judgment", exception);
      return false;
    }
    finally
    {
      controller.instantExplode = explodes;
    }
  }

  /// <summary>
  /// The fail screen is up and waits for a key. Starts the level again, as that key would, if a
  /// limited judgment asked for it. True when it did.
  /// </summary>
  public bool StartAgain(scrController controller)
  {
    if (_restarting == null || _restarting != controller)
      return false;
    _restarting = null;
    try
    {
      if (ADOBase.customLevel == null)
        controller.Restart();
      // Esc can have gone back to editing in the meantime.
      else if (!ADOBase.isLevelEditor || !ADOBase.editor.inStrictlyEditingMode)
        controller.StartCoroutine(controller.ResetCustomLevel());
      return true;
    }
    catch (Exception exception)
    {
      _logException("Restart after a limited judgment", exception);
      return false;
    }
  }

  // What ADOFAI's Pure Perfect Only says, in the game's language.
  private static string Message(HitMargin hit) =>
    RDString.Get("status.purePerfectOnlyExplainer", new Dictionary<string, object> { ["judgement"] = Name(hit) });

  // The game's word for the judgment on the track. There some languages call XPerfect plainly
  // Perfect, so it takes its name from the results screen, as in the settings.
  private static string Name(HitMargin hit) =>
    hit == HitMargin.XPerfect ? RDString.Get("HitMargin.DetailedResult.XPerfect") : hit.ToLocalized();
}
