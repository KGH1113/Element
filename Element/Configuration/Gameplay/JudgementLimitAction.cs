namespace Element.Configuration.Gameplay;

/// <summary>What a limited judgment does to the play. Saved by name.</summary>
public enum JudgementLimitAction
{
  /// <summary>The level fails and says which judgment it was.</summary>
  Fail,

  /// <summary>The level fails and starts again by itself.</summary>
  Restart,

  /// <summary>The press doesn't count: the planet stays on its tile.</summary>
  Ignore,
}
