namespace Element.Application.ElementNoteMod;

/// <summary>Why the install stopped, told apart by what the player can do about it.</summary>
internal enum ElementNoteModProblem
{
  /// <summary>This PC has no network. The install goes on by itself once it has.</summary>
  Offline,

  /// <summary>The internet works but GitHub can't be reached, such as on a school or work network.</summary>
  SiteBlocked,

  /// <summary>The PC's clock is off, so GitHub's certificate reads as expired.</summary>
  ClockWrong,

  /// <summary>The download stopped partway even after trying again; it can go on from where it stopped.</summary>
  Interrupted,

  /// <summary>GitHub is down or asked to wait (<see cref="ElementNoteModFailure.RetryAt"/>).</summary>
  SiteTrouble,

  /// <summary>ElementNote's latest release has no ElementNoteMod for this PC.</summary>
  NotPublished,

  /// <summary>The released ElementNoteMod needs a newer ElementKit than this Element has.</summary>
  NoMatchingVersion,

  /// <summary>The release is published in a way only a newer Element reads; updating Element fixes it.</summary>
  ElementTooOld,

  /// <summary>The package arrived broken, a second download too.</summary>
  Damaged,

  /// <summary>Not enough room where the game is (<see cref="ElementNoteModFailure.NeededBytes"/>).</summary>
  DiskFull,

  /// <summary>Files can't be written into the Mods folder.</summary>
  FolderLocked,

  /// <summary>Files vanished right after they were unpacked: an antivirus took them.</summary>
  AntivirusRemoved,

  /// <summary>ElementNoteMod is in, but the moved viewers weren't saved.</summary>
  LayoutNotSaved,

  /// <summary>Anything else. <see cref="ElementNoteModFailure.Details"/> says what happened, to copy and ask about.</summary>
  Unknown,
}
