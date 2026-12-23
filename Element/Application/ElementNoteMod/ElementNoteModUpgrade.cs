using System;
using System.Threading;
using System.Threading.Tasks;

namespace Element.Application.ElementNoteMod;

/// <summary>
/// ElementNoteMod 1.0.0 came out without an updater, so it would stay 1.0.0
/// for good. When one like that is installed, this puts the latest release in
/// its place, once, while the player goes on: the game that runs keeps the old
/// one, the next start opens the new one, and that one updates itself.
/// </summary>
/// <remarks>
/// It never shows anything and never holds the game up. Whatever goes wrong is
/// only logged, and the next start tries again.
/// </remarks>
internal sealed class ElementNoteModUpgrade
{
  private readonly IElementNoteModSource _source;
  private readonly IElementNoteModUpgradeFolder _folder;
  private readonly int _kitVersion;
  private readonly Action<string> _log;

  /// <param name="kitVersion">This Element's ElementKit version; a release built for a newer one would stay off.</param>
  public ElementNoteModUpgrade(
    IElementNoteModSource source,
    IElementNoteModUpgradeFolder folder,
    int kitVersion,
    Action<string> log
  )
  {
    _source = source ?? throw new ArgumentNullException(nameof(source));
    _folder = folder ?? throw new ArgumentNullException(nameof(folder));
    _kitVersion = kitVersion;
    _log = log ?? (_ => { });
  }

  /// <summary>Once a start, on a worker thread.</summary>
  public async Task RunAsync(CancellationToken cancellation)
  {
    string archive = null;
    try
    {
      if (!_folder.NeedsUpgrade)
        return;
      ElementNoteModPackage package = await _source.FindAsync(cancellation).ConfigureAwait(false);
      // No better than what is there: it couldn't update itself either, or would stay off beside this Element.
      if (!package.UpdatesItself || package.ElementKit == null || package.ElementKit > _kitVersion)
        return;
      archive = _folder.NewDownload();
      _folder.Prepare(package.Bytes, package.UnpackedBytes);
      await _source.DownloadAsync(package, archive, null, cancellation).ConfigureAwait(false);
      _source.Verify(package, archive);
      cancellation.ThrowIfCancellationRequested();
      _folder.Upgrade(archive);
      _log("ElementNoteMod " + package.Version + " runs from the next start; it updates itself from then on.");
    }
    catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
    catch (Exception exception)
    {
      _log("ElementNoteMod stays as it is for now; the next start tries again. " + exception.Message);
    }
    finally
    {
      if (archive != null)
        _folder.Discard(archive);
    }
  }
}
