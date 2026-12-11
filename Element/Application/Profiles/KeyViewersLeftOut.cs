namespace Element.Application.Profiles;

/// <summary>Why an exported file went out without the profile's key viewers.</summary>
internal enum KeyViewersLeftOut
{
  /// <summary>They are in the file.</summary>
  No,

  /// <summary>No ElementNote is connected to save the ones on screen.</summary>
  NotConnected,

  /// <summary>ElementNote didn't save them, or the file that holds them couldn't be read.</summary>
  Failed,

  /// <summary>The profile has none saved yet: ElementNote never showed it and moved on.</summary>
  NoneYet,
}
