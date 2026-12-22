using System.Linq;
using Element.Configuration.Gameplay;
using Element.Domain.Judgement;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.Judgement;

/// <summary>Which judgments the limit refuses, and what the player may choose.</summary>
internal static class JudgementLimitTests
{
  [Suite("judgment limit: the game's own rules, one judgment at a time, always playable")]
  public static void Run()
  {
    StartsAsPurePerfectOnly();
    LimitsNothingWhileOff();
    EachJudgementTurnsAlone();
    OneThatPassesTilesStaysAllowed();
    IgnoringLeavesTheEndsToTheGame();
    DamagedSettingsStayPlayable();
  }

  // Checked against the game's own rule, so a game update that changes it fails here.
  private static void StartsAsPurePerfectOnly()
  {
    JudgementLimitRule rule = JudgementLimitPolicy.RuleOf(On());
    Check(rule.LimitsAny && rule.Action == JudgementLimitAction.Fail, "turned on, the limit fails the level");
    foreach (HitMargin hit in JudgementLimitPolicy.Judgements)
      Check(
        rule.Limits(hit) == !hit.IsCounted(HitMarginLimit.PurePerfectOnly),
        "the first limit is ADOFAI's Pure Perfect Only: " + hit
      );
    foreach (HitMargin hit in new[] { HitMargin.Multipress, HitMargin.FailMiss, HitMargin.Auto, HitMargin.Midspin })
      Check(!rule.Limits(hit), "a hit the timing doesn't judge is never limited: " + hit);
  }

  private static void LimitsNothingWhileOff()
  {
    Check(!new JudgementLimitOptions().Enabled, "the limit starts off");
    Check(!JudgementLimitPolicy.RuleOf(new JudgementLimitOptions()).LimitsAny, "off, it limits nothing");
    Check(!JudgementLimitPolicy.RuleOf(null).LimitsAny, "without settings it limits nothing");
    Check(!default(JudgementLimitRule).Limits(HitMargin.TooEarly), "no rule limits nothing");
  }

  private static void EachJudgementTurnsAlone()
  {
    foreach (HitMargin turned in JudgementLimitPolicy.Judgements)
    {
      JudgementLimitOptions options = On();
      bool[] before = Limited(options);
      Check(JudgementLimitPolicy.TryLimit(options, turned, !JudgementLimitPolicy.IsLimited(options, turned)), "turns");
      bool[] after = Limited(options);
      for (int i = 0; i < before.Length; i++)
        Check(
          before[i] != after[i] == (JudgementLimitPolicy.Judgements[i] == turned),
          turned + " turns only itself: " + JudgementLimitPolicy.Judgements[i]
        );
      Check(JudgementLimitPolicy.RuleOf(options).Limits(turned) == after[Index(turned)], "the rule follows: " + turned);
      Check(
        JudgementLimitPolicy.TryLimit(options, turned, after[Index(turned)]),
        "asking for what it is changes nothing"
      );
    }
  }

  private static void OneThatPassesTilesStaysAllowed()
  {
    HitMargin[] passing = JudgementLimitPolicy.Judgements.Where(hit => hit.IsCounted(HitMarginLimit.None)).ToArray();
    Equal(7, passing.Length);
    foreach (HitMargin last in passing)
    {
      JudgementLimitOptions options = On();
      Check(JudgementLimitPolicy.TryLimit(options, last, false), "allow the one to be left: " + last);
      foreach (HitMargin other in passing)
        if (other != last)
          Check(
            JudgementLimitPolicy.TryLimit(options, other, true),
            "limit " + other + " while " + last + " is allowed"
          );
      // Too Early and Too Late don't pass a tile, so allowing them doesn't make a level playable.
      JudgementLimitPolicy.TryLimit(options, HitMargin.TooEarly, false);
      Check(!JudgementLimitPolicy.TryLimit(options, last, true), "the last one stays allowed: " + last);
      Check(!JudgementLimitPolicy.IsLimited(options, last), "and is not limited: " + last);
    }
  }

  private static void IgnoringLeavesTheEndsToTheGame()
  {
    JudgementLimitOptions options = On();
    foreach (HitMargin end in new[] { HitMargin.TooEarly, HitMargin.TooLate })
    {
      Check(!end.IsCounted(HitMarginLimit.None), "ADOFAI never passes a tile on " + end);
      options.Action = JudgementLimitAction.Fail;
      Check(JudgementLimitPolicy.TryLimit(options, end, false), "allow " + end);
      options.Action = JudgementLimitAction.Ignore;
      Check(JudgementLimitPolicy.IsFixed(options, end), end + " is fixed while presses are ignored");
      Check(JudgementLimitPolicy.IsLimited(options, end), end + " shows as limited, as the game treats it");
      Check(!JudgementLimitPolicy.TryLimit(options, end, false), end + " can't be allowed then");
      options.Action = JudgementLimitAction.Restart;
      Check(!JudgementLimitPolicy.IsLimited(options, end), "the choice for " + end + " comes back with another action");
    }
    options.Action = JudgementLimitAction.Ignore;
    Check(!JudgementLimitPolicy.IsFixed(options, HitMargin.VeryEarly), "the others can still be chosen");
  }

  private static void DamagedSettingsStayPlayable()
  {
    JudgementLimitOptions options = On();
    options.Action = (JudgementLimitAction)99;
    options.LimitPerfectMinus = options.LimitXPerfect = options.LimitPerfectPlus = true;
    options.Normalize();
    Check(options.Action == JudgementLimitAction.Fail, "an unknown action fails the level");
    Check(!options.LimitXPerfect && options.LimitPerfectMinus, "with every tile refused, XPerfect is allowed again");
    options.LimitVeryLate = false;
    options.LimitXPerfect = true;
    options.Normalize();
    Check(options.LimitXPerfect, "a playable choice stays as it is");
  }

  private static JudgementLimitOptions On() => new() { Enabled = true };

  private static bool[] Limited(JudgementLimitOptions options) =>
    JudgementLimitPolicy.Judgements.Select(hit => JudgementLimitPolicy.IsLimited(options, hit)).ToArray();

  private static int Index(HitMargin hit) => System.Array.IndexOf(JudgementLimitPolicy.Judgements, hit);
}
