using Element.Configuration.Gameplay;

namespace Element.Domain.Judgement;

/// <summary>Reads and changes the player's judgment limit by judgment, and makes the rule a play is held to.</summary>
internal static class JudgementLimitPolicy
{
  /// <summary>The judgments a key press can get, from the earliest to the latest, as on the game's hit error meter.</summary>
  public static readonly HitMargin[] Judgements =
  {
    HitMargin.TooEarly,
    HitMargin.VeryEarly,
    HitMargin.EarlyPerfect,
    HitMargin.PerfectMinus,
    HitMargin.XPerfect,
    HitMargin.PerfectPlus,
    HitMargin.LatePerfect,
    HitMargin.VeryLate,
    HitMargin.TooLate,
  };

  public static JudgementLimitRule RuleOf(JudgementLimitOptions options)
  {
    if (options == null || !options.Enabled)
      return default;
    JudgementLimitRule rule = JudgementLimitRule.None(options.Action);
    foreach (HitMargin hit in Judgements)
      if (IsLimited(options, hit))
        rule = rule.And(hit);
    return rule;
  }

  /// <summary>Whether the player limits <paramref name="hit"/>, or the game does it for them.</summary>
  public static bool IsLimited(JudgementLimitOptions options, HitMargin hit) =>
    IsFixed(options, hit) || Chosen(options, hit);

  /// <summary>
  /// The game never passes a tile on Too Early or Too Late, so ignoring those presses is what
  /// it does anyway: they are limited whatever the player chose.
  /// </summary>
  public static bool IsFixed(JudgementLimitOptions options, HitMargin hit) =>
    options.Action == JudgementLimitAction.Ignore && !PassesTiles(hit);

  /// <summary>
  /// Limits <paramref name="hit"/> or allows it again. False when it can't: it is fixed, or it
  /// is the last judgment left that passes a tile, without which no level could be played.
  /// </summary>
  public static bool TryLimit(JudgementLimitOptions options, HitMargin hit, bool limit)
  {
    if (IsFixed(options, hit))
      return false;
    if (Chosen(options, hit) == limit)
      return true;
    if (limit && PassesTiles(hit) && !AnotherPasses(options, hit))
      return false;
    Choose(options, hit, limit);
    return true;
  }

  private static bool PassesTiles(HitMargin hit) => hit is not (HitMargin.TooEarly or HitMargin.TooLate);

  private static bool AnotherPasses(JudgementLimitOptions options, HitMargin hit)
  {
    foreach (HitMargin other in Judgements)
      if (other != hit && PassesTiles(other) && !Chosen(options, other))
        return true;
    return false;
  }

  private static bool Chosen(JudgementLimitOptions options, HitMargin hit) =>
    hit switch
    {
      HitMargin.TooEarly => options.LimitTooEarly,
      HitMargin.VeryEarly => options.LimitVeryEarly,
      HitMargin.EarlyPerfect => options.LimitEarlyPerfect,
      HitMargin.PerfectMinus => options.LimitPerfectMinus,
      HitMargin.XPerfect => options.LimitXPerfect,
      HitMargin.PerfectPlus => options.LimitPerfectPlus,
      HitMargin.LatePerfect => options.LimitLatePerfect,
      HitMargin.VeryLate => options.LimitVeryLate,
      HitMargin.TooLate => options.LimitTooLate,
      _ => false,
    };

  private static void Choose(JudgementLimitOptions options, HitMargin hit, bool limit)
  {
    switch (hit)
    {
      case HitMargin.TooEarly:
        options.LimitTooEarly = limit;
        break;
      case HitMargin.VeryEarly:
        options.LimitVeryEarly = limit;
        break;
      case HitMargin.EarlyPerfect:
        options.LimitEarlyPerfect = limit;
        break;
      case HitMargin.PerfectMinus:
        options.LimitPerfectMinus = limit;
        break;
      case HitMargin.XPerfect:
        options.LimitXPerfect = limit;
        break;
      case HitMargin.PerfectPlus:
        options.LimitPerfectPlus = limit;
        break;
      case HitMargin.LatePerfect:
        options.LimitLatePerfect = limit;
        break;
      case HitMargin.VeryLate:
        options.LimitVeryLate = limit;
        break;
      case HitMargin.TooLate:
        options.LimitTooLate = limit;
        break;
    }
  }
}
