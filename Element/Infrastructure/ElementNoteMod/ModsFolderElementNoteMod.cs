using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading;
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
/// <remarks>
/// Everything it leaves beside the mods while it works (downloads, unpacked
/// packages, a set-aside broken folder) starts with <c>.ElementNoteMod-</c>;
/// the next download sweeps what a closed game left behind.
/// </remarks>
internal sealed class ModsFolderElementNoteMod : IElementNoteModFolder
{
  public const string ModId = "ElementNoteMod";
  private const string Prefix = "." + ModId + "-";
  private const long MaximumUnpackedBytes = 512L * 1024 * 1024;

  // A file another program holds for a moment (an antivirus scanning it) is tried again for this long.
  private const int BusyTries = 20;
  private static readonly TimeSpan BusyWait = TimeSpan.FromMilliseconds(250);

  // An antivirus takes a new file away a moment after it is written.
  private static readonly TimeSpan SettleWait = TimeSpan.FromMilliseconds(500);

  private readonly string _mods;

  /// <param name="mods">The game's Mods folder.</param>
  public ModsFolderElementNoteMod(string mods) =>
    _mods = Path.GetFullPath(mods ?? throw new ArgumentNullException(nameof(mods)));

  /// <summary>The Mods folder that holds <paramref name="modPath"/>, a mod's own folder.</summary>
  public static ModsFolderElementNoteMod Beside(string modPath) =>
    new(Directory.GetParent(Path.GetFullPath(modPath.TrimEnd('/', '\\'))).FullName);

  private string Target => Path.Combine(_mods, ModId);

  public bool IsInstalled => Loads(Target);

  public string NewDownload()
  {
    SweepLeftovers();
    return Path.Combine(_mods, Prefix + Guid.NewGuid().ToString("N") + ".zip");
  }

  public void Prepare(long downloadBytes, long unpackedBytes)
  {
    // Can anything be written here at all?
    string probe = Path.Combine(_mods, Prefix + Guid.NewGuid().ToString("N") + ".probe");
    try
    {
      File.WriteAllBytes(probe, new byte[1]);
    }
    catch (Exception error) when (ElementNoteModErrors.Writing(error, _mods, downloadBytes) is { } known)
    {
      throw known;
    }
    finally
    {
      Discard(probe);
    }
    // Room for the download and what it unpacks to, which is about three times as much when the release doesn't say.
    long needed = downloadBytes + (unpackedBytes > 0 ? unpackedBytes : downloadBytes * 3);
    long free = DiskSpace.Free(_mods);
    if (free >= 0 && free < needed + ElementNoteModErrors.Margin)
      throw ElementNoteModErrors.Full(_mods, needed);
  }

  public void Install(string archive)
  {
    // Put there some other way while this one downloaded: done.
    if (IsInstalled)
      return;
    List<string> files = FilesIn(archive, out long size);
    string unpacked = Path.Combine(_mods, Prefix + Guid.NewGuid().ToString("N"));
    try
    {
      Unpack(archive, unpacked, size);
      string mod = Path.Combine(unpacked, ModId);
      Thread.Sleep(SettleWait);
      foreach (string file in files)
        if (!File.Exists(PackageArchive.Contained(unpacked, file)))
          throw new ElementNoteModException(
            ElementNoteModProblem.AntivirusRemoved,
            file + " disappeared right after it was unpacked; an antivirus may have taken it."
          );
      Validate(mod);
      MoveIn(mod);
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

  // The package's files, from its table of contents, before anything is unpacked.
  private List<string> FilesIn(string archive, out long size)
  {
    List<string> files = new();
    size = 0;
    try
    {
      using ZipArchive zip = ZipFile.OpenRead(archive);
      foreach (ZipArchiveEntry entry in zip.Entries)
      {
        string name = entry.FullName.Replace('\\', '/');
        if (name.EndsWith("/", StringComparison.Ordinal))
          continue;
        files.Add(name);
        size += entry.Length;
      }
    }
    catch (Exception error) when (error is InvalidDataException or IOException)
    {
      throw new ElementNoteModException(ElementNoteModProblem.Damaged, "The package isn't a zip that can be read.", error);
    }
    long free = DiskSpace.Free(_mods);
    if (free >= 0 && free < size + ElementNoteModErrors.Margin)
      throw ElementNoteModErrors.Full(_mods, size);
    return files;
  }

  private void Unpack(string archive, string unpacked, long size)
  {
    try
    {
      PackageArchive.Extract(archive, unpacked, MaximumUnpackedBytes);
    }
    catch (InvalidDataException error)
    {
      throw new ElementNoteModException(ElementNoteModProblem.Damaged, "The package couldn't be unpacked.", error);
    }
    catch (Exception error) when (ElementNoteModErrors.Writing(error, _mods, size) is { } known)
    {
      throw known;
    }
    catch (IOException error) when (!ElementNoteModErrors.IsInUse(error))
    {
      throw new ElementNoteModException(ElementNoteModProblem.Damaged, "The package couldn't be unpacked.", error);
    }
  }

  // The unpacked mod takes ElementNoteMod's place, a broken earlier folder set aside rather than deleted.
  private void MoveIn(string mod)
  {
    for (int attempt = 1; ; attempt++)
    {
      try
      {
        if (IsInstalled)
          return;
        string aside = null;
        if (Directory.Exists(Target))
        {
          aside = Path.Combine(_mods, Prefix + "old-" + Guid.NewGuid().ToString("N"));
          Directory.Move(Target, aside);
        }
        try
        {
          Directory.Move(mod, Target);
        }
        catch
        {
          if (aside != null && !Directory.Exists(Target))
            Directory.Move(aside, Target);
          throw;
        }
        if (aside != null)
          Discard(aside);
        return;
      }
      catch (Exception error) when (attempt < BusyTries && (error is UnauthorizedAccessException || (error is IOException busy && (ElementNoteModErrors.IsInUse(busy) || ElementNoteModErrors.IsAccessDenied(busy)))))
      {
        Thread.Sleep(BusyWait);
      }
      catch (Exception error) when (ElementNoteModErrors.Writing(error, _mods, 0) is { } known)
      {
        throw known;
      }
    }
  }

  // Leftovers of a download a closed game never finished.
  private void SweepLeftovers()
  {
    try
    {
      foreach (string entry in Directory.EnumerateFileSystemEntries(_mods, Prefix + "*"))
        Discard(entry);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
  }

  // ElementNoteMod as UMM loads it: its Info.json names it and its assembly is there.
  private static bool Loads(string mod)
  {
    try
    {
      string info = Path.Combine(mod, "Info.json");
      if (!File.Exists(info))
        return false;
      JObject entry = JObject.Parse(File.ReadAllText(info));
      string assembly = entry.Value<string>("AssemblyName");
      return entry.Value<string>("Id") == ModId
        && !string.IsNullOrEmpty(assembly)
        && File.Exists(PackageArchive.Contained(mod, assembly));
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or InvalidCastException or FormatException)
    {
      return false;
    }
  }

  // The package must be ElementNoteMod as UMM loads it, or nothing is moved in.
  private static void Validate(string mod)
  {
    string info = Path.Combine(mod, "Info.json");
    if (!File.Exists(info))
      throw Broken("The ElementNoteMod package has no ElementNoteMod/Info.json.");
    JObject entry;
    try
    {
      entry = JObject.Parse(File.ReadAllText(info));
    }
    catch (JsonException exception)
    {
      throw Broken("The ElementNoteMod package's Info.json is not valid JSON.", exception);
    }
    if (entry.Value<string>("Id") != ModId)
      throw Broken("The package is not ElementNoteMod: " + entry.Value<string>("Id"));
    string assembly = entry.Value<string>("AssemblyName");
    try
    {
      if (string.IsNullOrEmpty(assembly) || !File.Exists(PackageArchive.Contained(mod, assembly)))
        throw Broken("The ElementNoteMod package lacks its assembly: " + assembly);
      foreach (string file in new[] { "AdofaiIpc.Contracts.dll", "AdofaiIpc.Loader.dll", "ipc/manifest.json" })
        if (!File.Exists(PackageArchive.Contained(mod, file)))
          throw Broken("The ElementNoteMod package lacks " + file + ".");
    }
    catch (InvalidDataException exception)
    {
      throw Broken("The ElementNoteMod package names a file outside itself.", exception);
    }
  }

  private static ElementNoteModException Broken(string message, Exception inner = null) =>
    new(ElementNoteModProblem.Damaged, message, inner);
}
