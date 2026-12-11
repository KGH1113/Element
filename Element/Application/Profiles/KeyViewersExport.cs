namespace Element.Application.Profiles;

/// <summary>A profile's key viewers for its exported file.</summary>
internal readonly struct KeyViewersExport
{
  private KeyViewersExport(string json, KeyViewersLeftOut leftOut)
  {
    Json = json;
    LeftOut = leftOut;
  }

  /// <summary>ElementNote's "Save all" file, or null when it isn't in the export.</summary>
  public string Json { get; }

  /// <summary>Why there is no <see cref="Json"/>, for the player to be told.</summary>
  public KeyViewersLeftOut LeftOut { get; }

  public static KeyViewersExport Of(string json) => new(json, KeyViewersLeftOut.No);

  public static KeyViewersExport Without(KeyViewersLeftOut why) => new(null, why);
}
