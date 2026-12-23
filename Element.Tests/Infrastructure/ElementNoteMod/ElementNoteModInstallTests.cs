using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using Element.Application.ElementNoteMod;
using Element.Infrastructure.ElementNoteMod;
using Element.Tests.Support;
using Element.Updates;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.ElementNoteMod;

/// <summary>
/// Installing ElementNoteMod into a Mods folder (a temporary one, never the
/// game's): a local package copied with its bytes counted and going on from
/// what arrived, checked, unpacked whole, and refused with the reason the
/// window shows; the GitHub release's manifest and GitHub's answers read the
/// way the window tells them apart. And a version without an updater gives way
/// to one that has it, beside its own files and the player's.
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

  [Suite("ElementNoteMod install: a checked package goes on from what arrived, unpacks whole, and every refusal names its reason")]
  public static void Run()
  {
    CopiesALocalPackageCountingBytes();
    GoesOnFromWhatArrived();
    RefusesAPackageWithAnotherChecksum();
    ReadsTheReleaseManifest();
    ReadsGitHubsAnswers();
    InstallsIntoTheModsFolder();
    CountsAnInstallAlreadyThere();
    SetsABrokenFolderAside();
    SweepsWhatAClosedGameLeft();
    RefusesWhatIsNotElementNoteMod();
    SaysHowMuchRoomIsMissing();
    UpgradesAVersionThatCannotUpdateItself();
    GoesOnFromAnUpgradeCutOff();
    LeavesEveryOtherInstallAlone();
    InstallsTheBuiltPackage();
  }

  private static void CopiesALocalPackageCountingBytes()
  {
    using TempFolder folder = new("element-enm-copy-");
    string package = WritePackage(Path.Combine(folder.Path, "ElementNoteMod-macos.zip"));
    string copy = Path.Combine(folder.Path, "copy.zip");
    LocalElementNoteModSource source = new(package, PackageChecksum.Of(package));
    ElementNoteModPackage found = source.FindAsync(CancellationToken.None).GetAwaiter().GetResult();
    long lastReceived = -1,
      lastTotal = -1;
    source
      .DownloadAsync(
        found,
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
    source.Verify(found, copy);
    long size = new FileInfo(package).Length;
    Check(lastReceived == size && lastTotal == size, "Every byte is counted against the package's size.");
    Check(PackageChecksum.Of(copy) == PackageChecksum.Of(package), "The copy is the package.");
    Equal(1, found.ElementKit ?? 0);
  }

  private static void GoesOnFromWhatArrived()
  {
    using TempFolder folder = new("element-enm-resume-");
    string package = WritePackage(Path.Combine(folder.Path, "p.zip"));
    string copy = Path.Combine(folder.Path, "copy.zip");
    byte[] bytes = File.ReadAllBytes(package);
    File.WriteAllBytes(copy, bytes[..1000]);
    LocalElementNoteModSource source = new(package, PackageChecksum.Of(package));
    ElementNoteModPackage found = source.FindAsync(CancellationToken.None).GetAwaiter().GetResult();
    long first = -1;
    source
      .DownloadAsync(found, copy, (received, _) => first = first < 0 ? received : first, CancellationToken.None)
      .GetAwaiter()
      .GetResult();
    Equal(1000L, first);
    source.Verify(found, copy);
    Check(PackageChecksum.Of(copy) == PackageChecksum.Of(package), "The bytes that arrived before are kept and the rest added.");
  }

  private static void RefusesAPackageWithAnotherChecksum()
  {
    using TempFolder folder = new("element-enm-sum-");
    string package = WritePackage(Path.Combine(folder.Path, "p.zip"));
    string copy = Path.Combine(folder.Path, "c.zip");
    LocalElementNoteModSource source = new(package, new string('0', 64));
    ElementNoteModPackage found = source.FindAsync(CancellationToken.None).GetAwaiter().GetResult();
    source.DownloadAsync(found, copy, null, CancellationToken.None).GetAwaiter().GetResult();
    Same(ElementNoteModProblem.Damaged, Problem(() => source.Verify(found, copy)));
  }

  private static void ReadsTheReleaseManifest()
  {
    string sha = new('a', 64);
    string manifest =
      "{\"schemaVersion\":1,\"version\":\"1.7.0\",\"elementKit\":1,\"packages\":{"
      + "\"macos\":{\"asset\":\"ElementNoteMod-macos.zip\",\"bytes\":1234,\"sha256\":\"" + sha + "\"},"
      + "\"windows\":{\"asset\":\"ElementNoteMod-windows.zip\",\"bytes\":5678,\"sha256\":\"" + sha + "\",\"unpackedBytes\":9000}}}";
    ElementNoteModPackage windows = GitHubElementNoteModSource.Package(manifest, "windows");
    Check(
      windows.Version == "1.7.0"
        && windows.Location == "ElementNoteMod-windows.zip"
        && windows.Bytes == 5678
        && windows.Sha256 == sha
        && windows.UnpackedBytes == 9000
        && windows.ElementKit == 1,
      "The release names this OS's package, its size, checksum, unpacked size and ElementKit."
    );
    Equal(0L, GitHubElementNoteModSource.Package(manifest, "macos").UnpackedBytes);
    Check(
      !windows.UpdatesItself
        && GitHubElementNoteModSource
          .Package(
            manifest.Replace("\"bytes\":5678", "\"runtimePath\":\"ElementNoteMod/Runtime/versions/1.7.0\",\"bytes\":5678"),
            "windows"
          )
          .UpdatesItself,
      "A release with a version folder brings its own updater; 1.0.0 had none."
    );
    Check(
      GitHubElementNoteModSource.Package(manifest.Replace("\"elementKit\":1,", ""), "macos").ElementKit == null,
      "A release from before ElementKit 1 says nothing of it."
    );
    Same(
      ElementNoteModProblem.NotPublished,
      Problem(() => GitHubElementNoteModSource.Package(manifest.Replace("\"windows\"", "\"linux\""), "windows")),
      "A release without this OS's package"
    );
    Same(
      ElementNoteModProblem.NotPublished,
      Problem(() => GitHubElementNoteModSource.Package(manifest.Replace("ElementNoteMod-macos.zip", "Other.zip"), "macos")),
      "A package under another name"
    );
    Same(
      ElementNoteModProblem.ElementTooOld,
      Problem(() => GitHubElementNoteModSource.Package(manifest.Replace("\"schemaVersion\":1", "\"schemaVersion\":2"), "macos")),
      "A manifest of a newer kind"
    );
    Same(
      ElementNoteModProblem.NotPublished,
      Problem(() => GitHubElementNoteModSource.Package("<html>", "macos")),
      "A manifest that isn't JSON"
    );
  }

  private static void ReadsGitHubsAnswers()
  {
    Same(ElementNoteModProblem.NotPublished, Answer(HttpStatusCode.NotFound).Problem, "404");
    ElementNoteModFailure waited = Answer(
      (HttpStatusCode)429,
      response => response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(160))
    );
    Same(ElementNoteModProblem.SiteTrouble, waited.Problem, "429");
    Check(
      waited.RetryAt.HasValue && Math.Abs((waited.RetryAt.Value - DateTime.UtcNow).TotalSeconds - 160) < 5,
      "GitHub's wait is kept to count down."
    );
    ElementNoteModFailure down = Answer(HttpStatusCode.ServiceUnavailable);
    Check(down.Problem == ElementNoteModProblem.SiteTrouble && down.RetryAt == null, "A 503 with no wait is trouble to try again.");
    ElementNoteModFailure limited = Answer(
      HttpStatusCode.Forbidden,
      response =>
      {
        response.Headers.Add("X-RateLimit-Remaining", "0");
        response.Headers.Add("X-RateLimit-Reset", DateTimeOffset.UtcNow.AddMinutes(3).ToUnixTimeSeconds().ToString());
      }
    );
    Check(limited.Problem == ElementNoteModProblem.SiteTrouble && limited.RetryAt.HasValue, "A used-up rate limit waits for its reset.");
    Same(ElementNoteModProblem.SiteBlocked, Answer(HttpStatusCode.Forbidden).Problem, "A plain 403");
    ElementNoteModFailure odd = Answer((HttpStatusCode)418);
    Check(odd.Problem == ElementNoteModProblem.Unknown && odd.Details.Contains("418"), "Anything else is unknown, with the answer to copy.");
  }

  private static void InstallsIntoTheModsFolder()
  {
    using TempFolder mods = new("element-enm-mods-", "Mods");
    Directory.CreateDirectory(Path.Combine(mods.Path, "Element"));
    ModsFolderElementNoteMod folder = ModsFolderElementNoteMod.Beside(Path.Combine(mods.Path, "Element"));
    Check(!folder.IsInstalled, "Nothing is installed at first.");
    folder.Prepare(1_000_000, 0);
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

  private static void CountsAnInstallAlreadyThere()
  {
    using TempFolder mods = new("element-enm-twice-", "Mods");
    ModsFolderElementNoteMod folder = new(mods.Path);
    string first = WritePackage(folder.NewDownload());
    folder.Install(first);
    folder.Discard(first);
    string marker = Path.Combine(mods.Path, "ElementNoteMod", "kept.txt");
    File.WriteAllText(marker, "the player's");
    string second = WritePackage(folder.NewDownload());
    folder.Install(second);
    folder.Discard(second);
    Check(folder.IsInstalled && File.Exists(marker), "An ElementNoteMod put there meanwhile counts as done and stays as it is.");
    Equal(1, Directory.GetFileSystemEntries(mods.Path).Length);
  }

  private static void SetsABrokenFolderAside()
  {
    using TempFolder mods = new("element-enm-broken-", "Mods");
    string broken = Path.Combine(mods.Path, "ElementNoteMod");
    Directory.CreateDirectory(broken);
    File.WriteAllText(Path.Combine(broken, "half.dll"), "left by an earlier install");
    ModsFolderElementNoteMod folder = new(mods.Path);
    Check(!folder.IsInstalled, "A folder without its Info.json isn't an install.");
    string download = WritePackage(folder.NewDownload());
    folder.Install(download);
    folder.Discard(download);
    Check(folder.IsInstalled && !File.Exists(Path.Combine(broken, "half.dll")), "The broken folder gives way to the package.");
    Equal(1, Directory.GetFileSystemEntries(mods.Path).Length);
  }

  private static void SweepsWhatAClosedGameLeft()
  {
    using TempFolder mods = new("element-enm-sweep-", "Mods");
    File.WriteAllText(Path.Combine(mods.Path, ".ElementNoteMod-0123.zip"), "half a download");
    Directory.CreateDirectory(Path.Combine(mods.Path, ".ElementNoteMod-4567"));
    Directory.CreateDirectory(Path.Combine(mods.Path, "Element"));
    new ModsFolderElementNoteMod(mods.Path).NewDownload();
    Equal(1, Directory.GetFileSystemEntries(mods.Path).Length);
  }

  private static void RefusesWhatIsNotElementNoteMod()
  {
    using TempFolder mods = new("element-enm-bad-", "Mods");
    ModsFolderElementNoteMod folder = new(mods.Path);
    string other = WritePackage(folder.NewDownload(), id: "SomethingElse");
    Same(ElementNoteModProblem.Damaged, Problem(() => folder.Install(other)), "Another mod's package");
    folder.Discard(other);
    string bare = WritePackage(folder.NewDownload(), withIpc: false);
    Same(ElementNoteModProblem.Damaged, Problem(() => folder.Install(bare)), "A package without its IPC runtime");
    folder.Discard(bare);
    string junk = folder.NewDownload();
    File.WriteAllText(junk, "not a zip");
    Same(ElementNoteModProblem.Damaged, Problem(() => folder.Install(junk)), "A file that isn't a zip");
    folder.Discard(junk);
    Check(!folder.IsInstalled && Directory.GetFileSystemEntries(mods.Path).Length == 0, "Nothing is left behind.");
  }

  private static void SaysHowMuchRoomIsMissing()
  {
    using TempFolder mods = new("element-enm-room-", "Mods");
    long free = DiskSpace.Free(mods.Path);
    if (free < 0)
    {
      Console.WriteLine("  (this system doesn't tell its free space; the check before a download is not tried)");
      return;
    }
    ModsFolderElementNoteMod folder = new(mods.Path);
    ElementNoteModException full = Catch(() => folder.Prepare(free, free));
    Check(full.Failure.Problem == ElementNoteModProblem.DiskFull, "A download bigger than the room left is stopped before it starts.");
    Check(full.Failure.NeededBytes >= free, "It says how much more room is needed.");
    Equal(0, Directory.GetFileSystemEntries(mods.Path).Length);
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
    LocalElementNoteModSource source = new(BuiltPackage);
    ElementNoteModPackage found = source.FindAsync(CancellationToken.None).GetAwaiter().GetResult();
    source.DownloadAsync(found, download, null, CancellationToken.None).GetAwaiter().GetResult();
    folder.Install(download);
    folder.Discard(download);
    Check(folder.IsInstalled, "ElementNote's own package installs.");
    Check(
      Directory.GetFiles(ModIn(mods.Path), "ElementNote.app.zip", SearchOption.AllDirectories).Length == 1,
      "It brings ElementNote with it."
    );
  }

  private static void UpgradesAVersionThatCannotUpdateItself()
  {
    using TempFolder mods = new("element-enm-upgrade-", "Mods");
    string mod = InstallOld(mods.Path);
    ModsFolderElementNoteMod folder = new(mods.Path);
    Check(folder.IsInstalled && folder.NeedsUpgrade, "1.0.0 is installed and can't update itself.");
    string download = WriteUpdatingPackage(folder.NewDownload(), "1.1.0");
    folder.Upgrade(download);
    folder.Discard(download);
    Check(folder.IsInstalled && !folder.NeedsUpgrade, "UMM starts the launcher of the new version next.");
    Check(
      File.ReadAllText(Path.Combine(mod, "Info.json")).Contains("Runtime/launchers/1.1.0/")
        && File.Exists(Path.Combine(mod, "Runtime", "state.json"))
        && File.Exists(Path.Combine(mod, "Runtime", "versions", "1.1.0", "ElementNoteMod.dll")),
      "Its version and launcher are in place."
    );
    Check(
      File.ReadAllText(Path.Combine(mod, "ElementNoteMod.dll")) == "mod"
        && File.ReadAllText(Path.Combine(mod, "ipc", "manifest.json")) == "{}",
      "The files of the version that runs now are untouched."
    );
    Check(
      File.ReadAllText(Path.Combine(mod, "Settings.xml")) == "the player's"
        && File.ReadAllText(Path.Combine(mod, "Profiles", "a.json")) == "key viewers"
        && File.ReadAllText(Path.Combine(mod, "Profiles", "Backups", "b.json")) == "older ones",
      "The player's settings and key viewers stay."
    );
    Equal(1, Directory.GetFileSystemEntries(mods.Path).Length);
  }

  private static void GoesOnFromAnUpgradeCutOff()
  {
    using TempFolder mods = new("element-enm-cutoff-", "Mods");
    string mod = InstallOld(mods.Path);
    // The game closed after the version went in and before Info.json did.
    Directory.CreateDirectory(Path.Combine(mod, "Runtime", "versions", "1.1.0"));
    File.WriteAllText(Path.Combine(mod, "Runtime", "versions", "1.1.0", "half.dll"), "half");
    ModsFolderElementNoteMod folder = new(mods.Path);
    Check(folder.NeedsUpgrade, "1.0.0 still runs, so it still needs the upgrade.");
    string broken = WritePackage(folder.NewDownload());
    Same(ElementNoteModProblem.Damaged, Problem(() => folder.Upgrade(broken)), "A package without an updater");
    folder.Discard(broken);
    Check(folder.NeedsUpgrade && File.Exists(Path.Combine(mod, "ElementNoteMod.dll")), "1.0.0 keeps running.");
    string download = WriteUpdatingPackage(folder.NewDownload(), "1.2.0");
    folder.Upgrade(download);
    folder.Discard(download);
    Check(
      !folder.NeedsUpgrade
        && Directory.GetDirectories(Path.Combine(mod, "Runtime", "versions")).Length == 1
        && Directory.Exists(Path.Combine(mod, "Runtime", "versions", "1.2.0")),
      "The next start puts the latest version in, and nothing of the half one stays."
    );
  }

  private static void LeavesEveryOtherInstallAlone()
  {
    using TempFolder mods = new("element-enm-leave-", "Mods");
    ModsFolderElementNoteMod folder = new(mods.Path);
    Check(!folder.NeedsUpgrade, "Without ElementNoteMod there is nothing to upgrade.");
    string first = WriteUpdatingPackage(folder.NewDownload(), "1.1.0");
    folder.Upgrade(first);
    Check(!folder.IsInstalled, "and an upgrade never installs it.");
    folder.Install(first);
    folder.Discard(first);
    Check(folder.IsInstalled && !folder.NeedsUpgrade, "A version with its own updater is left to it.");
    string second = WriteUpdatingPackage(folder.NewDownload(), "1.2.0");
    folder.Upgrade(second);
    folder.Discard(second);
    Check(
      File.ReadAllText(Path.Combine(ModIn(mods.Path), "Info.json")).Contains("/1.1.0/"),
      "Element doesn't touch it any more."
    );
  }

  private static string ModIn(string mods) => Path.Combine(mods, ModsFolderElementNoteMod.ModId);

  // ElementNoteMod 1.0.0 as players have it: its files at the root, theirs beside them.
  private static string InstallOld(string mods)
  {
    ModsFolderElementNoteMod folder = new(mods);
    string download = WritePackage(folder.NewDownload());
    folder.Install(download);
    folder.Discard(download);
    string mod = ModIn(mods);
    Directory.CreateDirectory(Path.Combine(mod, "Profiles", "Backups"));
    File.WriteAllText(Path.Combine(mod, "Settings.xml"), "the player's");
    File.WriteAllText(Path.Combine(mod, "Profiles", "a.json"), "key viewers");
    File.WriteAllText(Path.Combine(mod, "Profiles", "Backups", "b.json"), "older ones");
    return mod;
  }

  /// <summary>A package with its own updater, laid out as ElementNote's scripts/package.sh stages it since 1.1.0.</summary>
  internal static string WriteUpdatingPackage(string path, string version)
  {
    using FileStream file = new(path, FileMode.CreateNew);
    using ZipArchive zip = new(file, ZipArchiveMode.Create);
    string launcher = "Runtime/launchers/" + version + "/ElementNoteMod.Launcher.dll";
    string runtime = "ElementNoteMod/Runtime/versions/" + version + "/";
    Add(
      zip,
      "ElementNoteMod/Info.json",
      "{\"Id\":\"ElementNoteMod\",\"Version\":\"" + version + "\",\"AssemblyName\":\"" + launcher + "\"}"
    );
    Add(zip, "ElementNoteMod/" + launcher, "launcher");
    Add(zip, "ElementNoteMod/Runtime/state.json", "{\"Current\":\"" + version + "\"}");
    Add(zip, runtime + "Info.json", "{\"Id\":\"ElementNoteMod\",\"AssemblyName\":\"ElementNoteMod.dll\"}");
    Add(zip, runtime + "ElementNoteMod.dll", "new mod");
    Add(zip, runtime + "ElementNote/macos/ElementNote.app.zip", new string('b', 300_000));
    foreach (string name in new[] { "AdofaiIpc.Contracts.dll", "AdofaiIpc.Loader.dll", "ipc/AdofaiIpc.Runtime.dll", "ipc/manifest.json" })
      Add(zip, "ElementNoteMod/" + name, "newer " + name);
    return path;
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

  /// <summary>An ElementNoteMod UMM would load, put straight into <paramref name="mods"/>.</summary>
  internal static void WriteInstalled(string mods)
  {
    string mod = Path.Combine(mods, "ElementNoteMod");
    Directory.CreateDirectory(mod);
    File.WriteAllText(Path.Combine(mod, "Info.json"), "{\"Id\":\"ElementNoteMod\",\"AssemblyName\":\"ElementNoteMod.dll\"}");
    File.WriteAllText(Path.Combine(mod, "ElementNoteMod.dll"), "mod");
  }

  /// <summary>What went wrong, as the window would tell it.</summary>
  internal static ElementNoteModProblem Problem(Action action) => Catch(action).Failure.Problem;

  internal static void Same(ElementNoteModProblem expected, ElementNoteModProblem actual, string what = "The reason") =>
    Check(expected == actual, what + ": " + expected + " expected, " + actual + " found.");

  private static ElementNoteModException Catch(Action action)
  {
    try
    {
      action();
    }
    catch (ElementNoteModException failure)
    {
      return failure;
    }
    throw new InvalidOperationException("Expected the install to stop with a reason, but it went on.");
  }

  private static ElementNoteModFailure Answer(HttpStatusCode status, Action<HttpResponseMessage> headers = null)
  {
    using HttpResponseMessage response = new(status)
    {
      RequestMessage = new HttpRequestMessage(HttpMethod.Get, "https://github.com/KGH1113/ElementNote/releases/latest/download/x"),
    };
    headers?.Invoke(response);
    return ElementNoteModHttp.Refused(response).Failure;
  }

  private static void Add(ZipArchive zip, string name, string text)
  {
    using Stream entry = zip.CreateEntry(name).Open();
    byte[] bytes = Encoding.UTF8.GetBytes(text);
    entry.Write(bytes, 0, bytes.Length);
  }
}
