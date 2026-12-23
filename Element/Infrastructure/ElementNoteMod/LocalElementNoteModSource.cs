using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Element.Application.ElementNoteMod;
using Element.Updates;

namespace Element.Infrastructure.ElementNoteMod;

/// <summary>
/// An ElementNoteMod package already on this PC, built locally for checks or for
/// trying the move window on a development PC. It is copied rather than used in
/// place, so the original stays.
/// </summary>
internal sealed class LocalElementNoteModSource : IElementNoteModSource
{
  private const int BufferBytes = 81920;
  private readonly string _package;
  private readonly string _sha256;
  private readonly int? _elementKit;
  private readonly bool _updatesItself;

  /// <param name="sha256">The checksum it must have; null takes it as it is.</param>
  /// <param name="elementKit">The ElementKit version it says it was built with; null as a release from before ElementKit 1.</param>
  /// <param name="updatesItself">Whether it says it brings its own updater.</param>
  public LocalElementNoteModSource(
    string package,
    string sha256 = null,
    int? elementKit = 1,
    bool updatesItself = true
  )
  {
    _package = package ?? throw new ArgumentNullException(nameof(package));
    _sha256 = sha256;
    _elementKit = elementKit;
    _updatesItself = updatesItself;
  }

  public Task<ElementNoteModPackage> FindAsync(CancellationToken cancellation)
  {
    if (!File.Exists(_package))
      throw new ElementNoteModException(ElementNoteModProblem.NotPublished, "The ElementNoteMod package is missing: " + _package);
    if (_sha256 != null && !PackageChecksum.IsSha256(_sha256))
      throw new ElementNoteModException(ElementNoteModProblem.NotPublished, "The ElementNoteMod package has no valid checksum.");
    return Task.FromResult(
      new ElementNoteModPackage("local", _package, new FileInfo(_package).Length, _sha256, 0, _elementKit, _updatesItself)
    );
  }

  public async Task DownloadAsync(
    ElementNoteModPackage package,
    string archive,
    Action<long, long> progress,
    CancellationToken cancellation
  )
  {
    if (!File.Exists(package.Location))
      throw new ElementNoteModException(ElementNoteModProblem.NotPublished, "The ElementNoteMod package is missing: " + package.Location);
    string folder = Path.GetDirectoryName(Path.GetFullPath(archive)) ?? ".";
    long total = new FileInfo(package.Location).Length;
    long have = File.Exists(archive) ? new FileInfo(archive).Length : 0;
    if (have > total)
      have = 0;
    progress?.Invoke(have, total);
    using FileStream source = new(package.Location, FileMode.Open, FileAccess.Read, FileShare.Read, BufferBytes, true);
    source.Seek(have, SeekOrigin.Begin);
    FileStream destination;
    try
    {
      destination = new FileStream(archive, have > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, BufferBytes, true);
    }
    catch (Exception error) when (ElementNoteModErrors.Writing(error, folder, total - have) is { } known)
    {
      throw known;
    }
    using (destination)
    {
      byte[] buffer = new byte[BufferBytes];
      int read;
      while ((read = await source.ReadAsync(buffer, 0, buffer.Length, cancellation).ConfigureAwait(false)) > 0)
      {
        try
        {
          await destination.WriteAsync(buffer, 0, read, cancellation).ConfigureAwait(false);
        }
        catch (Exception error) when (ElementNoteModErrors.Writing(error, folder, total - have) is { } known)
        {
          throw known;
        }
        have += read;
        progress?.Invoke(have, total);
      }
    }
  }

  public void Verify(ElementNoteModPackage package, string archive) => PackageCheck.Verify(package, archive);
}
