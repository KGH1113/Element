namespace Element.Application.ElementNoteMod;

/// <summary>Where the move window is: one step at a time, in the same window.</summary>
internal enum ElementNoteModStep
{
  /// <summary>Says the viewer moved and offers the install.</summary>
  Ask,

  /// <summary>The package is on its way, in bytes.</summary>
  Installing,

  /// <summary>Installed: the game needs a restart.</summary>
  Installed,

  /// <summary>The package couldn't be had or unpacked; it can be tried again.</summary>
  Failed,
}
