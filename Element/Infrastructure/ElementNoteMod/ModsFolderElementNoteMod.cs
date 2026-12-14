using System;
using System.IO;
using Element.Application.ElementNoteMod;
using Element.Updates;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Element.Infrastructure.ElementNoteMod;

/// <summary>
/// ElementNoteMod in the game's Mods folder, as its package stages it:
/// <c>ElementNoteMod/</c> with ElementNoteMod.dll, Info.json, the ADOFAI-IPC
/// runtime and ElementNote. A package is unpacked beside the Mods folder's
/// mods and moved in whole, so UMM never finds half a mod.
/// </summary>
internal sealed class ModsFolderElementNoteMod : IElementNoteModFolder
{
  public const string ModId = "ElementNoteMod";
  private const string Prefix = "." + ModId + "-";
  private const long MaximumUnpackedBytes = 512L * 1024 * 1024;

  private readonly string _mods;

  /// <param name="mods">The game's Mods folder.</param>
  public ModsFolderElementNoteMod(string mods) =>
    _mods = Path.GetFullPath(mods ?? throw new ArgumentNullException(nameof(mods)));

  /// <summary>The Mods folder that holds <paramref name="modPath"/>, a mod's own folder.</summary>
  public static ModsFolderElementNoteMod Beside(string modPath) =>
    new(Directory.GetParent(Path.GetFullPath(modPath.TrimEnd('/', '\\'))).FullName);

  private string Target => Path.Combine(_mods, ModId);

  public bool IsInstalled => File.Exists(Path.Combine(Target, "Info.json"));

  public string NewDownload() => Path.Combine(_mods, Prefix + Guid.NewGuid().ToString("N") + ".zip");

  public void Install(string archive)
  {
    string unpacked = Path.Combine(_mods, Prefix + Guid.NewGuid().ToString("N"));
    try
    {
      PackageArchive.Extract(archive, unpacked, MaximumUnpackedBytes);
      string mod = Path.Combine(unpacked, ModId);
      Validate(mod);
      // A folder left without its Info.json is a broken earlier install.
      if (Directory.Exists(Target))
      {
        if (IsInstalled)
          throw new IOException("ElementNoteMod is already installed.");
        Directory.Delete(Target, true);
      }
      Directory.Move(mod, Target);
    }
    finally
    {
      Discard(unpacked);
    }
  }

  public void Discard(string download)
  {
    try
    {
      if (File.Exists(download))
        File.Delete(download);
      else if (Directory.Exists(download))
        Directory.Delete(download, true);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
  }

  // The package must be ElementNoteMod as UMM loads it, or nothing is moved in.
  private static void Validate(string mod)
  {
    string info = Path.Combine(mod, "Info.json");
    if (!File.Exists(info))
      throw new InvalidDataException("The ElementNoteMod package has no ElementNoteMod/Info.json.");
    JObject entry;
    try
    {
      entry = JObject.Parse(File.ReadAllText(info));
    }
    catch (JsonException exception)
    {
      throw new InvalidDataException("The ElementNoteMod package's Info.json is not valid JSON.", exception);
    }
    if (entry.Value<string>("Id") != ModId)
      throw new InvalidDataException("The package is not ElementNoteMod: " + entry.Value<string>("Id"));
    string assembly = entry.Value<string>("AssemblyName");
    if (string.IsNullOrEmpty(assembly) || !File.Exists(PackageArchive.Contained(mod, assembly)))
      throw new InvalidDataException("The ElementNoteMod package lacks its assembly: " + assembly);
    foreach (string file in new[] { "AdofaiIpc.Contracts.dll", "AdofaiIpc.Loader.dll", "ipc/manifest.json" })
      if (!File.Exists(PackageArchive.Contained(mod, file)))
        throw new InvalidDataException("The ElementNoteMod package lacks " + file + ".");
  }
}
