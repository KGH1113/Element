using Element.Configuration.Gameplay;

namespace Element.Infrastructure.TufReplay;

/// <summary>
/// The judgments a run was limited in, true for each, and what one of them did. Saved by
/// TUFReplay with each run. Older runs are read back by member name and type, so renaming a
/// member, changing its type or dropping an action needs an <c>UpgradeRunState</c> method on
/// the provider.
/// </summary>
internal sealed class JudgementLimitRunState
{
  public JudgementLimitAction Action;
  public bool TooEarly;
  public bool VeryEarly;
  public bool EarlyPerfect;
  public bool PerfectMinus;
  public bool XPerfect;
  public bool PerfectPlus;
  public bool LatePerfect;
  public bool VeryLate;
  public bool TooLate;
}
