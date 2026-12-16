using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using Element.Infrastructure.ElementNoteMod;
using Element.Tests.Support;
using Element.Updates;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.ElementNoteMod;

/// <summary>
/// Installing ElementNoteMod into a Mods folder (a temporary one, never the
/// game's): a local package copied with its bytes counted, checked, unpacked
/// whole, and refused when it isn't ElementNoteMod; the GitHub release's
/// manifest read the way ElementNote publishes it.
/// </summary>
internal static class ElementNoteModInstallTests
{
  /// <summary>ElementNote's own build of the package, when this PC has made one.</summary>
  private static readonly string BuiltPackage = Path.Combine(
    Environment.GetEnvironmentVariable("HOME") ?? "",
    "dev",
    "src",
    "ElementNote",
    "build",
    "ElementNoteMod-macos.zip"
  );

  [Suite("ElementNoteMod install: a checked package unpacks whole into the Mods folder, anything else is refused")]
  public static void Run()
  {
    CopiesALocalPackageCountingBytes();
    RefusesAPackageWithAnotherChecksum();
    ReadsTheReleaseManifest();
    InstallsIntoTheModsFolder();
    RefusesWhatIsNotElementNoteMod();
    InstallsTheBuiltPackage();
  }

  private static void CopiesALocalPackageCountingBytes()
  {
    using TempFolder folder = new("element-enm-copy-");
    string package = WritePackage(Path.Combine(folder.Path, "ElementNoteMod-macos.zip"));
    string copy = Path.Combine(folder.Path, "copy.zip");
    long lastReceived = -1,
      lastTotal = -1;
    new LocalElementNoteModSource(package, PackageChecksum.Of(package))
      .FetchAsync(
        copy,
        (received, total) =>
        {
          lastReceived = received;
          lastTotal = total;
        },
        CancellationToken.None
      )
      .GetAwaiter()
      .GetResult();
    long size = new FileInfo(package).Length;
    Check(lastReceived == size && lastTotal == size, "Every byte is counted against the package's size.");
    Check(PackageChecksum.Of(copy) == PackageChecksum.Of(package), "The copy is the package.");
  }

  private static void RefusesAPackageWithAnotherChecksum()
  {
    using TempFolder folder = new("element-enm-sum-");
    string package = WritePackage(Path.Combine(folder.Path, "p.zip"));
    Throws<InvalidDataException>(
      () =>
        new LocalElementNoteModSource(package, new string('0', 64))
          .FetchAsync(Path.Combine(folder.Path, "c.zip"), null, CancellationToken.None)
          .GetAwaiter()
          .GetResult(),
      "A package that isn't the one published is refused."
    );
  }

  private static void ReadsTheReleaseManifest()
  {
    string sha = new('a', 64);
    string manifest =
      "{\"schemaVersion\":1,\"version\":\"1.6.0\",\"packages\":{"
      + "\"macos\":{\"asset\":\"ElementNoteMod-macos.zip\",\"bytes\":1234,\"sha256\":\"" + sha + "\"},"
      + "\"windows\":{\"asset\":\"ElementNoteMod-windows.zip\",\"bytes\":5678,\"sha256\":\"" + sha + "\"}}}";
    (string version, string asset, long bytes, string sum) = GitHubElementNoteModSource.Package(manifest, "windows");
    Check(
      version == "1.6.0" && asset == "ElementNoteMod-windows.zip" && bytes == 5678 && sum == sha,
      "The release names this OS's package, its size and checksum."
    );
    Throws<InvalidDataException>(
      () => GitHubElementNoteModSource.Package(manifest.Replace("\"windows\"", "\"linux\""), "windows"),
      "A release without this OS's package says so."
    );
    Throws<InvalidDataException>(
      () => GitHubElementNoteModSource.Package(manifest.Replace("ElementNoteMod-macos.zip", "Other.zip"), "macos"),
      "A package under another name is refused."
    );
    Throws<InvalidDataException>(
      () => GitHubElementNoteModSource.Package(manifest.Replace("\"schemaVersion\":1", "\"schemaVersion\":2"), "macos"),
      "A manifest of a newer kind is refused."
    );
  }

  private static void InstallsIntoTheModsFolder()
  {
    using TempFolder mods = new("element-enm-mods-", "Mods");
    Directory.CreateDirectory(Path.Combine(mods.Path, "Element"));
    ModsFolderElementNoteMod folder = ModsFolderElementNoteMod.Beside(Path.Combine(mods.Path, "Element"));
    Check(!folder.IsInstalled, "Nothing is installed at first.");
    string download = folder.NewDownload();
    Check(Path.GetDirectoryName(download) == mods.Path && !File.Exists(download), "A download waits beside the mods.");
    WritePackage(download);
    folder.Install(download);
    folder.Discard(download);
    Check(folder.IsInstalled, "ElementNoteMod is installed.");
    string mod = Path.Combine(mods.Path, "ElementNoteMod");
    foreach (
      string file in new[]
      {
        "Info.json",
        "ElementNoteMod.dll",
        "AdofaiIpc.Loader.dll",
        "ipc/manifest.json",
        "ElementNote/macos/ElementNote.app.zip",
      }
    )
      Check(File.Exists(Path.Combine(mod, file)), "The package's " + file + " is in Mods/ElementNoteMod.");
    Equal(2, Directory.GetDirectories(mods.Path).Length);
    Equal(0, Directory.GetFiles(mods.Path).Length);
  }

  private static void RefusesWhatIsNotElementNoteMod()
  {
    using TempFolder mods = new("element-enm-bad-", "Mods");
    ModsFolderElementNoteMod folder = new(mods.Path);
    string other = WritePackage(folder.NewDownload(), id: "SomethingElse");
    Throws<InvalidDataException>(() => folder.Install(other), "Another mod's package is refused.");
    folder.Discard(other);
    string bare = WritePackage(folder.NewDownload(), withIpc: false);
    Throws<InvalidDataException>(() => folder.Install(bare), "A package without its IPC runtime is refused.");
    folder.Discard(bare);
    Check(!folder.IsInstalled && Directory.GetFileSystemEntries(mods.Path).Length == 0, "Nothing is left behind.");
  }

  private static void InstallsTheBuiltPackage()
  {
    if (!File.Exists(BuiltPackage))
    {
      Console.WriteLine("  (no ElementNote build at " + BuiltPackage + "; its package is not tried)");
      return;
    }
    using TempFolder mods = new("element-enm-built-", "Mods");
    ModsFolderElementNoteMod folder = new(mods.Path);
    string download = folder.NewDownload();
    new LocalElementNoteModSource(BuiltPackage)
      .FetchAsync(download, null, CancellationToken.None)
      .GetAwaiter()
      .GetResult();
    folder.Install(download);
    folder.Discard(download);
    Check(folder.IsInstalled, "ElementNote's own package installs.");
    Check(
      File.Exists(Path.Combine(mods.Path, "ElementNoteMod", "ElementNote", "macos", "ElementNote.app.zip")),
      "It brings ElementNote with it."
    );
  }

  /// <summary>A package laid out as ElementNote's scripts/package.sh stages it.</summary>
  internal static string WritePackage(string path, string id = "ElementNoteMod", bool withIpc = true)
  {
    using FileStream file = new(path, FileMode.CreateNew);
    using ZipArchive zip = new(file, ZipArchiveMode.Create);
    Add(
      zip,
      "ElementNoteMod/Info.json",
      "{\"Id\":\"" + id + "\",\"AssemblyName\":\"ElementNoteMod.dll\",\"EntryMethod\":\"ElementNoteMod.Main.Load\"}"
    );
    Add(zip, "ElementNoteMod/ElementNoteMod.dll", "mod");
    if (withIpc)
    {
      Add(zip, "ElementNoteMod/AdofaiIpc.Contracts.dll", "contracts");
      Add(zip, "ElementNoteMod/AdofaiIpc.Loader.dll", "loader");
      Add(zip, "ElementNoteMod/ipc/AdofaiIpc.Runtime.dll", "runtime");
      Add(zip, "ElementNoteMod/ipc/manifest.json", "{}");
    }
    Add(zip, "ElementNoteMod/ElementNote/macos/ElementNote.app.zip", new string('a', 300_000));
    return path;
  }

  private static void Add(ZipArchive zip, string name, string text)
  {
    using Stream entry = zip.CreateEntry(name).Open();
    byte[] bytes = Encoding.UTF8.GetBytes(text);
    entry.Write(bytes, 0, bytes.Length);
  }
}
