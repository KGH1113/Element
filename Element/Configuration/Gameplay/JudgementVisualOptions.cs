namespace Element.Configuration.Gameplay;

[CopiedInPlace]
public sealed class JudgementVisualOptions
{
  /// <summary>1 once X-Perfect has its own switch; SettingsMigrator splits it from Perfect.</summary>
  public int Version;
  public bool HidePerfect = true;
  public bool HideXPerfect = true;
  public bool HideEarlyPerfect;
  public bool HideLatePerfect;
  public bool HideTooEarly;
  public bool HideEarly;
  public bool HideLate;
  public bool HideTooLate;
  public bool HideMiss;
  public bool HideOverload;

  /// <summary>The X the game leaves on the track where a key was pressed outside the tile's timing.</summary>
  public bool HideTooEarlyMark;

  /// <summary>The skull the game leaves on the track where No Fail kept the player alive.</summary>
  public bool HideDeathMark;
}
