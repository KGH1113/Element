using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Element.Application.ElementNoteMod;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Application.ElementNoteMod;

/// <summary>
/// The quiet upgrade of an ElementNoteMod that can't update itself: when it
/// runs, when it leaves everything as it is, and that whatever goes wrong
/// ends in one log line.
/// </summary>
internal static class ElementNoteModUpgradeTests
{
  [Suite("ElementNoteMod upgrade: a version without an updater is replaced once, quietly, and anything else is left alone")]
  public static void Run()
  {
    ReplacesAVersionThatCannotUpdateItself();
    AsksNothingWhenThereIsNothingToDo();
    LeavesAReleaseThatWouldNotHelp();
    TriesAgainNextStartWhateverHappens();
    StopsWithElement();
  }

  private static void ReplacesAVersionThatCannotUpdateItself()
  {
    Parts parts = new();
    parts.Run();
    Equal("find, new, prepare 100/300, download, verify, upgrade, discard", parts.Steps);
    Check(parts.Log.Count == 1 && parts.Log[0].Contains("1.1.0"), "The log says which version runs next.");
  }

  private static void AsksNothingWhenThereIsNothingToDo()
  {
    Parts parts = new() { NeedsUpgrade = false };
    parts.Run();
    Equal("", parts.Steps);
    Equal(0, parts.Log.Count);
  }

  private static void LeavesAReleaseThatWouldNotHelp()
  {
    foreach (
      (string what, ElementNoteModPackage package) in new[]
      {
        ("A release without an updater", Package(updatesItself: false)),
        ("A release for a newer Element", Package(elementKit: 5)),
        ("A release that doesn't say", Package(elementKit: null)),
      }
    )
    {
      Parts parts = new() { Package = package };
      parts.Run();
      Check(parts.Steps == "find" && parts.Log.Count == 0, what + " isn't downloaded: " + parts.Steps);
    }
  }

  private static void TriesAgainNextStartWhateverHappens()
  {
    foreach (string step in new[] { "find", "prepare", "download", "verify", "upgrade" })
    {
      Parts parts = new() { FailsAt = step };
      parts.Run();
      Check(parts.Log.Count == 1 && parts.Log[0].Contains("next start"), "A failed " + step + " is only logged: " + string.Join(" ", parts.Log));
      Check(step == "find" || parts.Steps.EndsWith("discard"), "and its download is thrown away: " + parts.Steps);
    }
  }

  private static void StopsWithElement()
  {
    using CancellationTokenSource stop = new();
    Parts parts = new() { OnDownload = stop.Cancel };
    parts.Run(stop.Token);
    Check(!parts.Steps.Contains("upgrade") && parts.Steps.EndsWith("discard"), "A game that closes changes nothing: " + parts.Steps);
    Equal(0, parts.Log.Count);
  }

  private static ElementNoteModPackage Package(bool updatesItself = true, int? elementKit = 4) =>
    new("1.1.0", "ElementNoteMod-macos.zip", 100, null, 300, elementKit, updatesItself);

  /// <summary>A release and a Mods folder that note each step taken with them.</summary>
  private sealed class Parts : IElementNoteModSource, IElementNoteModUpgradeFolder
  {
    private readonly List<string> _steps = new();

    public ElementNoteModPackage Package { get; set; } = Package();
    public string FailsAt { get; set; }
    public Action OnDownload { get; set; }
    public List<string> Log { get; } = new();
    public string Steps => string.Join(", ", _steps);

    public bool NeedsUpgrade { get; set; } = true;
    public bool IsInstalled => true;

    public void Run(CancellationToken cancellation = default) =>
      new ElementNoteModUpgrade(this, this, 4, Log.Add).RunAsync(cancellation).GetAwaiter().GetResult();

    public Task<ElementNoteModPackage> FindAsync(CancellationToken cancellation)
    {
      Step("find");
      return Task.FromResult(Package);
    }

    public Task DownloadAsync(ElementNoteModPackage package, string archive, Action<long, long> progress, CancellationToken cancellation)
    {
      Step("download");
      OnDownload?.Invoke();
      return Task.CompletedTask;
    }

    public void Verify(ElementNoteModPackage package, string archive) => Step("verify");

    public string NewDownload()
    {
      Step("new");
      return "download.zip";
    }

    public void Prepare(long downloadBytes, long unpackedBytes) => Step("prepare", " " + downloadBytes + "/" + unpackedBytes);

    public void Upgrade(string archive) => Step("upgrade");

    public void Install(string archive) => throw new InvalidOperationException("The upgrade never installs ElementNoteMod anew.");

    public void Discard(string download) => Step("discard");

    private void Step(string name, string detail = "")
    {
      _steps.Add(name + detail);
      if (name == FailsAt)
        throw new IOException("It broke.");
    }
  }
}
