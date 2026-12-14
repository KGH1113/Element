namespace Element.Configuration;

/// <summary>
/// Where a player is with the notice that ElementNote's in-game key viewer
/// moved to ElementNoteMod. While <see cref="Pending"/> it shows at every start
/// to a player who had that viewer on; anything else means it never shows again.
/// </summary>
public enum ElementNoteModNotice
{
  /// <summary>Not settled: each start looks again, and Later leaves it so.</summary>
  Pending,

  /// <summary>The player had no ElementNote viewer in the game, or already had ElementNoteMod.</summary>
  NotNeeded,

  /// <summary>ElementNoteMod is installed and the old viewers became its elements.</summary>
  Moved,
}
