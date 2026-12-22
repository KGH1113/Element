using System;

namespace Element.Configuration.Profiles;

/// <summary>A named set of settings the player switches between and shares as a file.</summary>
[CopiedInPlace]
public sealed class ElementProfile
{
  public const int MaximumNameLength = 40;

  public string Id = Guid.NewGuid().ToString("N");

  /// <summary>The name the player typed; empty for the profile Element made, which is called in the language shown.</summary>
  public string Name = "";

  /// <summary>
  /// The saved values of a profile that is not in use. Null for the profile in
  /// use, whose values are the live settings.
  /// </summary>
  public ProfileContent Content;

  /// <summary>The typed name, or <paramref name="defaultName"/> for the unnamed profile.</summary>
  internal string ShownName(string defaultName) => string.IsNullOrEmpty(Name) ? defaultName : Name;
}
