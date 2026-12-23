using Element.Configuration.Gameplay;

namespace Element.Domain.Judgement;

/// <summary>
/// The judgment limit one play is held to: which judgments it limits, and what one of them
/// does. It stays as it was made, whatever happens to the settings. The default limits none.
/// </summary>
internal readonly struct JudgementLimitRule
{
  // A bit for each HitMargin.
  private readonly int _limited;

  private JudgementLimitRule(int limited, JudgementLimitAction action)
  {
    _limited = limited;
    Action = action;
  }

  public JudgementLimitAction Action { get; }

  public bool LimitsAny => _limited != 0;

  public bool Limits(HitMargin hit) => (_limited & Bit(hit)) != 0;

  /// <summary>This rule with <paramref name="hit"/> limited too.</summary>
  public JudgementLimitRule And(HitMargin hit) => new(_limited | Bit(hit), Action);

  public static JudgementLimitRule None(JudgementLimitAction action) => new(0, action);

  private static int Bit(HitMargin hit) => 1 << (int)hit;
}
