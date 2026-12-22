namespace Element.Updates;

/// <summary>
/// The mod this launcher and updater serve. Nothing else in their sources is
/// Element's own: a mod built with ElementKit that updates itself compiles
/// them with a ModIdentity of its own (Launcher.projitems, Updater.projitems).
/// </summary>
internal static class ModIdentity
{
  /// <summary>Its UMM id, which also names its folder, its assemblies and its release packages.</summary>
  public const string Id = "Element";

  /// <summary>What starts a version once the launcher has picked it.</summary>
  public const string EntryMethod = "Element.Main.Load";

  /// <summary>Its GitHub releases.</summary>
  public const string Releases = "https://github.com/KGH1113/Element/releases/";

  /// <summary>
  /// The manifest its latest release carries. Element.update.json is left to
  /// 1.x updaters, which need the AdofaiIpc bundle in every version folder; it
  /// always names the 2.0.1 bridge that still carries it (scripts/lib/update-bridge.sh).
  /// </summary>
  public const string Manifest = "Element.latest.json";

  /// <summary>Files it kept at its root before versioned runtimes, besides its assembly.</summary>
  public static readonly string[] OldFiles = { "Element.pdb", "libElementTrackpad.dylib" };

  /// <summary>Folders it kept there.</summary>
  public static readonly string[] OldFolders = { "native", "Assets" };
}
