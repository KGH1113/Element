using Element.Application.Judgement;
using Element.Configuration.Gameplay;
using Element.Domain.Judgement;
using Element.Infrastructure.TufReplay;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Application.Judgement;

/// <summary>Which limit holds: the one the play started with, or the one the replayed run was played under.</summary>
internal static class JudgementLimitRunTests
{
  [Suite("judgment limit: a play keeps the limit it started with, a replay the one its run had")]
  public static void Run()
  {
    APlayKeepsItsLimit();
    WithoutHooksNothingIsLimited();
    AReplayUsesItsRunsLimit();
    ARunCarriesItsLimitWhole();
  }

  private static void APlayKeepsItsLimit()
  {
    JudgementLimitOptions options = new();
    JudgementLimitRun run = new(() => options);
    Check(!run.Rule.LimitsAny, "nothing is limited before a level starts");
    options.Enabled = true;
    Check(!run.Rule.LimitsAny, "turning the limit on waits for the next start");
    run.Begin();
    Check(run.Rule.Limits(HitMargin.VeryEarly), "the next start holds the play to it");
    options.LimitVeryEarly = false;
    options.Action = JudgementLimitAction.Ignore;
    Check(
      run.Rule.Limits(HitMargin.VeryEarly) && run.Rule.Action == JudgementLimitAction.Fail,
      "a change during the play waits too"
    );
    run.Begin();
    Check(
      !run.Rule.Limits(HitMargin.VeryEarly) && run.Rule.Action == JudgementLimitAction.Ignore,
      "and holds from the next start"
    );
  }

  private static void WithoutHooksNothingIsLimited()
  {
    JudgementLimitRun run = new(() => null);
    run.Begin();
    Check(!run.Rule.LimitsAny, "a game the mod can't hold to a limit has none");
    Check(new JudgementLimitRunStateProvider(run).CaptureRunState() == null, "and saves none with its runs");
  }

  private static void AReplayUsesItsRunsLimit()
  {
    JudgementLimitOptions options = new() { Enabled = true };
    JudgementLimitRun run = new(() => options);
    JudgementLimitRunStateProvider provider = new(run);
    foreach (bool render in new[] { false, true })
    {
      // Played without a limit, replayed with one on: the replay must not fail where the run didn't.
      provider.OnReplayBegin(render);
      Check(run.Replaying && !run.Rule.LimitsAny, "until its limit arrives a replay has none");
      provider.OnReplayState(null, 0);
      run.Begin();
      Check(!run.Rule.LimitsAny, "a run played without a limit, or recorded before it was saved, has none");
      // A timeline seek hands the value over again.
      provider.OnReplayState(null, 20_000_000);
      Check(!run.Rule.LimitsAny, "a seek changes nothing");
      provider.OnReplayEnd();
      Check(!run.Replaying && run.Rule.Limits(HitMargin.VeryEarly), "the player's own limit comes back");
    }

    // Played with a limit, replayed with it off: the run must fail or ignore as it did.
    options.Action = JudgementLimitAction.Ignore;
    run.Begin();
    JudgementLimitRunState saved = provider.CaptureRunState();
    options.Enabled = false;
    provider.OnReplayBegin(render: false);
    provider.OnReplayState(saved, 0);
    run.Begin();
    Check(
      run.Rule.Limits(HitMargin.VeryEarly) && run.Rule.Action == JudgementLimitAction.Ignore,
      "the replay holds to the limit the run was played under"
    );
    provider.OnReplayEnd();
    Check(!run.Rule.LimitsAny, "after it the player's own setting holds again");
    provider.OnReplayState(saved, 0);
    Check(!run.Rule.LimitsAny, "a value outside a replay changes nothing");
  }

  private static void ARunCarriesItsLimitWhole()
  {
    foreach (HitMargin only in JudgementLimitPolicy.Judgements)
    foreach (JudgementLimitAction action in System.Enum.GetValues(typeof(JudgementLimitAction)))
    {
      JudgementLimitOptions options = new() { Enabled = true, Action = action };
      foreach (HitMargin hit in JudgementLimitPolicy.Judgements)
        JudgementLimitPolicy.TryLimit(options, hit, hit == only);
      JudgementLimitRun run = new(() => options);
      run.Begin();
      JudgementLimitRule played = run.Rule;
      JudgementLimitRunStateProvider provider = new(run);
      JudgementLimitRunState saved = provider.CaptureRunState();
      provider.OnReplayBegin(render: true);
      provider.OnReplayState(saved, 0);
      foreach (HitMargin hit in JudgementLimitPolicy.Judgements)
        Check(run.Rule.Limits(hit) == played.Limits(hit), "saved and read back: " + only + ", " + action + ", " + hit);
      Check(run.Rule.Action == action, "with what a limited judgment does: " + action);
    }
  }
}
