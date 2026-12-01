using System;

namespace Element.Configuration.Profiles
{

/// <summary>An image a profile's layouts use, carried in its file so they look the same on another PC.</summary>
[Serializable]
[CopiedInPlace]
public sealed class ProfileImage
{
  /// <summary>Its file name in the Images folder, as the layouts name it.</summary>
  public string Name = "";

  /// <summary>The file's bytes, in Base64.</summary>
  public string Data = "";
}

}
