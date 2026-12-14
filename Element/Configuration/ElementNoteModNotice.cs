namespace Element.Configuration;

/// <summary>
/// Where a player is with the one-time notice that ElementNote's in-game key
/// viewer moved to ElementNoteMod. Anything but <see cref="Pending"/> means it never shows again.
/// </summary>
public enum ElementNoteModNotice
{
  /// <summary>Not looked at yet: the next start decides.</summary>
  Pending,

  /// <summary>The player had no ElementNote viewer in the game, or already had ElementNoteMod.</summary>
  NotNeeded,

  /// <summary>Shown, and the player chose Later; Settings → General still offers the install.</summary>
  Answered,

  /// <summary>ElementNoteMod is installed and the old viewers became its elements.</summary>
  Moved,
}
