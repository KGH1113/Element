using System;

namespace Element.Configuration.Gameplay;

/// <summary>
/// The judgments the player allows in a play, one switch each, and what one of the others does.
/// Off until the player turns it on; then it starts as strict as ADOFAI's Pure Perfect Only.
/// </summary>
[CopiedInPlace]
public sealed class JudgementLimitOptions
{
  public bool Enabled;
  public JudgementLimitAction Action = JudgementLimitAction.Fail;
  public bool LimitTooEarly = true;
  public bool LimitVeryEarly = true;
  public bool LimitEarlyPerfect = true;
  public bool LimitPerfectMinus;
  public bool LimitXPerfect;
  public bool LimitPerfectPlus;
  public bool LimitLatePerfect = true;
  public bool LimitVeryLate = true;
  public bool LimitTooLate = true;

  public void Normalize()
  {
    if (!Enum.IsDefined(typeof(JudgementLimitAction), Action))
      Action = JudgementLimitAction.Fail;
    // ADOFAI passes a tile on these seven only: with all of them limited no level could be played.
    if (
      LimitVeryEarly
      && LimitEarlyPerfect
      && LimitPerfectMinus
      && LimitXPerfect
      && LimitPerfectPlus
      && LimitLatePerfect
      && LimitVeryLate
    )
      LimitXPerfect = false;
  }
}
