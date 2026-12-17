namespace Element.Application.ElementNoteMod;

/// <summary>What the install is doing while it runs, in the order it does it.</summary>
internal enum ElementNoteModStage
{
  /// <summary>Asking ElementNote's latest release which package to get.</summary>
  Connecting,

  /// <summary>The package is on its way, in bytes.</summary>
  Downloading,

  /// <summary>
  /// The connection dropped and the install tries again by itself, once after
  /// a second and once after three (<see cref="IElementNoteModInstall.Attempt"/>).
  /// </summary>
  Reconnecting,

  /// <summary>Checking that the package is the one published.</summary>
  Checking,

  /// <summary>Unpacking it and moving it into the Mods folder.</summary>
  Unpacking,
}
