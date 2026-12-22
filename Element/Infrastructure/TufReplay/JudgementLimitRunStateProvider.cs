using System;
using Element.Application.Judgement;
using Element.Domain.Judgement;

namespace Element.Infrastructure.TufReplay;

/// <summary>
/// The judgment limit a run was played under, saved with the run by TUFReplay and in force
/// again while TUFReplay replays or renders it, instead of the player's. TUFReplay gives each
/// press its recorded judgment, but the game still asks whether that judgment passes the tile.
/// TUFReplay calls these public methods by name on the Unity main thread.
/// </summary>
internal sealed class JudgementLimitRunStateProvider
{
  public const string Id = "Element.JudgmentLimit";

  private readonly JudgementLimitRun _limit;

  public JudgementLimitRunStateProvider(JudgementLimitRun limit) =>
    _limit = limit ?? throw new ArgumentNullException(nameof(limit));

  /// <summary>Called as a run starts recording. The level has started, so its limit is settled. Null saves none.</summary>
  public JudgementLimitRunState CaptureRunState()
  {
    JudgementLimitRule rule = _limit.Played;
    if (!rule.LimitsAny)
      return null;
    return new JudgementLimitRunState
    {
      Action = rule.Action,
      TooEarly = rule.Limits(HitMargin.TooEarly),
      VeryEarly = rule.Limits(HitMargin.VeryEarly),
      EarlyPerfect = rule.Limits(HitMargin.EarlyPerfect),
      PerfectMinus = rule.Limits(HitMargin.PerfectMinus),
      XPerfect = rule.Limits(HitMargin.XPerfect),
      PerfectPlus = rule.Limits(HitMargin.PerfectPlus),
      LatePerfect = rule.Limits(HitMargin.LatePerfect),
      VeryLate = rule.Limits(HitMargin.VeryLate),
      TooLate = rule.Limits(HitMargin.TooLate),
    };
  }

  public void OnReplayBegin(bool render) => _limit.BeginReplay();

  /// <summary>
  /// The replayed run's limit, or null for a run played without one or recorded before Element
  /// saved it. TUFReplay hands it over before the level starts, and again after a timeline seek.
  /// </summary>
  public void OnReplayState(JudgementLimitRunState state, long ticks) => _limit.ShowRecorded(RuleOf(state));

  public void OnReplayEnd() => _limit.EndReplay();

  private static JudgementLimitRule RuleOf(JudgementLimitRunState state)
  {
    if (state == null)
      return default;
    JudgementLimitRule rule = JudgementLimitRule.None(state.Action);
    Add(HitMargin.TooEarly, state.TooEarly);
    Add(HitMargin.VeryEarly, state.VeryEarly);
    Add(HitMargin.EarlyPerfect, state.EarlyPerfect);
    Add(HitMargin.PerfectMinus, state.PerfectMinus);
    Add(HitMargin.XPerfect, state.XPerfect);
    Add(HitMargin.PerfectPlus, state.PerfectPlus);
    Add(HitMargin.LatePerfect, state.LatePerfect);
    Add(HitMargin.VeryLate, state.VeryLate);
    Add(HitMargin.TooLate, state.TooLate);
    return rule;

    void Add(HitMargin hit, bool limited)
    {
      if (limited)
        rule = rule.And(hit);
    }
  }
}
