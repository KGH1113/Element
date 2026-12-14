using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Element.Application.ElementNoteMod;
using Element.Updates;

namespace Element.Infrastructure.ElementNoteMod;

/// <summary>
/// An ElementNoteMod package already on this PC: a copy Element's own update
/// carried (<see cref="Bundled"/>), or a package built locally for checks.
/// It is copied rather than used in place, so the original stays.
/// </summary>
internal sealed class LocalElementNoteModSource : IElementNoteModSource
{
  private readonly string _package;
  private readonly string _sha256;

  /// <param name="sha256">The checksum it must have; null takes it as it is.</param>
  public LocalElementNoteModSource(string package, string sha256 = null)
  {
    _package = package ?? throw new ArgumentNullException(nameof(package));
    _sha256 = sha256;
  }

  /// <summary>
  /// The package for <paramref name="platform"/> (macos or windows) shipped once
  /// inside Element's own version folder, beside its checksum:
  /// <c>ElementNoteMod/ElementNoteMod-&lt;platform&gt;.zip</c> and <c>….zip.sha256</c>.
  /// </summary>
  /// <remarks>Not shipped yet: where the package comes from is still to be decided.</remarks>
  public static IElementNoteModSource Bundled(string runtimePath, string platform)
  {
    string package = Path.Combine(runtimePath, "ElementNoteMod", "ElementNoteMod-" + platform + ".zip");
    string checksum = package + ".sha256";
    return new LocalElementNoteModSource(
      package,
      File.Exists(checksum) ? File.ReadAllText(checksum).Trim().Split(' ')[0] : ""
    );
  }

  public async Task FetchAsync(string archive, Action<long, long> progress, CancellationToken cancellation)
  {
    if (!File.Exists(_package))
      throw new FileNotFoundException("The ElementNoteMod package is missing.", _package);
    if (_sha256 != null && !PackageChecksum.IsSha256(_sha256))
      throw new InvalidDataException("The ElementNoteMod package has no valid checksum.");
    long total = new FileInfo(_package).Length;
    progress?.Invoke(0, total);
    using (FileStream source = new(_package, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true))
    using (FileStream destination = new(archive, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
      await PackageDownload
        .CopyAsync(source, destination, total, received => progress?.Invoke(received, total), cancellation)
        .ConfigureAwait(false);
    if (_sha256 != null)
      PackageChecksum.Verify(archive, _sha256);
  }
}
