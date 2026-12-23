using System.IO;

namespace Element.Updates;

/// <summary>
/// Where an installed mod keeps each part. User data (Settings.xml,
/// UpdateSettings.json) stays at the mod root; every version runs from its own
/// folder, so a running version is never overwritten.
/// <code>
/// Mods/&lt;mod&gt;/
///   Info.json                        UMM entry: the launcher of the current version
///   Runtime/state.json               Current / Previous / Trial / Failed
///   Runtime/launchers/&lt;v&gt;/          &lt;mod&gt;.Launcher.dll
///   Runtime/versions/&lt;v&gt;/           the mod, its updater, native libraries and fonts
/// </code>
/// </summary>
internal static class ModLayout
{
  public const string ModId = ModIdentity.Id;
  public const string PayloadName = ModId;
  public const string PayloadAssembly = PayloadName + ".dll";
  public const string PayloadEntry = ModIdentity.EntryMethod;
  public const string LauncherName = ModId + ".Launcher";
  public const string LauncherAssembly = LauncherName + ".dll";

  /// <summary>The same for every mod, whose launchers share these sources.</summary>
  public const string LauncherEntry = "Element.Launcher.Entry.Load";
  public const string UpdaterName = ModId + ".Updater";
  public const string UpdaterAssembly = UpdaterName + ".dll";
  public const string InfoFile = "Info.json";

  /// <summary>Marks a version installed by ./scripts/run.sh install; it never updates itself.</summary>
  public const string DevelopmentMarker = ".development";

  /// <summary>Written next to a downloaded version: the package it came from.</summary>
  public const string InstalledManifest = ".update.json";
  public const string PreferencesFile = "UpdateSettings.json";

  public static string RuntimeRoot(string install) => Path.Combine(install, "Runtime");

  public static string StatePath(string install) => Path.Combine(RuntimeRoot(install), "state.json");

  public static string VersionsRoot(string install) => Path.Combine(RuntimeRoot(install), "versions");

  public static string VersionPath(string install, string version) =>
    Path.Combine(VersionsRoot(install), SemanticVersion.Normalize(version));

  public static string LaunchersRoot(string install) => Path.Combine(RuntimeRoot(install), "launchers");

  /// <summary>The Info.json AssemblyName of a version's launcher; UMM resolves it from the mod root.</summary>
  public static string LauncherAssemblyName(string version) =>
    "Runtime/launchers/" + SemanticVersion.Normalize(version) + "/" + LauncherAssembly;
}
