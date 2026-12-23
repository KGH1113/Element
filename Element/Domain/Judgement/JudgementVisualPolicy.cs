using Element.Configuration.Gameplay;

namespace Element.Domain.Judgement;

internal static class JudgementVisualPolicy
{
  // Use the game's enum names so XPerfect stays distinct from the two signed
  // Perfect margins; this policy still needs no Unity objects or native calls.
  public static bool ShouldShow(JudgementVisualOptions settings, bool recording, int margin)
  {
    if (recording)
      return false;
    if (settings == null)
      return true;
    return (HitMargin)margin switch
    {
      HitMargin.TooEarly => !settings.HideTooEarly,
      HitMargin.VeryEarly => !settings.HideEarly,
      HitMargin.EarlyPerfect => !settings.HideEarlyPerfect,
      // ADOFAI counts Multipress as a Perfect when it hides judgment text.
      HitMargin.PerfectMinus or HitMargin.PerfectPlus or HitMargin.Multipress => !settings.HidePerfect,
      HitMargin.XPerfect => !settings.HideXPerfect,
      HitMargin.LatePerfect => !settings.HideLatePerfect,
      HitMargin.VeryLate => !settings.HideLate,
      HitMargin.TooLate => !settings.HideTooLate,
      HitMargin.FailMiss or HitMargin.FailedFloor => !settings.HideMiss,
      HitMargin.FailOverload or HitMargin.OverPress => !settings.HideOverload,
      _ => true,
    };
  }

  /// <summary>Whether <paramref name="mark"/> is seen on the track. ADOFAI has no setting of its own for the marks.</summary>
  public static bool ShouldShowMark(JudgementVisualOptions settings, bool recording, JudgementMark mark)
  {
    if (recording)
      return false;
    if (settings == null)
      return true;
    return mark switch
    {
      JudgementMark.TooEarly => !settings.HideTooEarlyMark,
      JudgementMark.Death => !settings.HideDeathMark,
      _ => true,
    };
  }
}
