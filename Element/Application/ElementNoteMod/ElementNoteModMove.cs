using System;
using System.Threading;
using System.Threading.Tasks;
using Element.Configuration;
using Element.Domain.ElementNoteMod;

namespace Element.Application.ElementNoteMod;

/// <summary>
/// ElementNote's in-game viewer moved to ElementNoteMod. At each start this
/// decides whether to ask the player to install it (they had that viewer on and
/// don't have ElementNoteMod yet), installs it when asked, and then turns their
/// old viewers into ElementNoteMod elements in the same place. Later only closes
/// the window: the next start asks again, until ElementNoteMod is there.
/// </summary>
/// <remarks>
/// Everything runs on the game thread except the download and unpacking;
/// <see cref="Tick"/> picks up how they went.
/// </remarks>
internal sealed class ElementNoteModMove : IElementNoteModInstall, IDisposable
{
  private readonly Func<ElementSettings> _settings;
  private readonly IElementNoteModSource _source;
  private readonly IElementNoteModFolder _folder;
  private readonly Func<bool> _save;
  private readonly Action _layoutsChanged;
  private readonly Action<string, Exception> _logError;
  private readonly Func<float> _oldViewerScale;
  private CancellationTokenSource _cancellation;
  private Task _install;
  private long _received,
    _total;

  /// <param name="save">Writes the settings file.</param>
  /// <param name="layoutsChanged">The layouts in use gained ElementNoteMod's viewers: the overlay takes them.</param>
  /// <param name="oldViewerScale">What one unit of an old viewer's Scale is in 1080p layout units on this screen.</param>
  public ElementNoteModMove(
    Func<ElementSettings> settings,
    IElementNoteModSource source,
    IElementNoteModFolder folder,
    Func<bool> save,
    Action layoutsChanged,
    Action<string, Exception> logError,
    Func<float> oldViewerScale = null
  )
  {
    _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    _source = source ?? throw new ArgumentNullException(nameof(source));
    _folder = folder ?? throw new ArgumentNullException(nameof(folder));
    _save = save ?? (() => true);
    _layoutsChanged = layoutsChanged ?? (() => { });
    _logError = logError ?? ((_, _) => { });
    _oldViewerScale = oldViewerScale ?? (() => 1);
  }

  public ElementNoteModStep Step { get; private set; } = ElementNoteModStep.Ask;

  /// <summary>Bytes of the package received so far; read any time.</summary>
  public long Received => Interlocked.Read(ref _received);

  /// <summary>Bytes in the whole package; 0 until the download knows.</summary>
  public long Total => Interlocked.Read(ref _total);

  /// <summary>The install running now, for tests; null otherwise.</summary>
  internal Task Running => _install;

  /// <summary>
  /// Once a start, before ElementNote's old viewers make their layout entries:
  /// whether to ask. A player who never had one on is settled for good; a
  /// player who installed ElementNoteMod some other way gets the move without a question.
  /// </summary>
  public bool ShouldAsk()
  {
    ElementSettings settings = _settings();
    if (settings.ElementNoteModNotice != ElementNoteModNotice.Pending)
      return false;
    if (!ElementNoteViewerMove.HadViewers(settings))
    {
      settings.ElementNoteModNotice = ElementNoteModNotice.NotNeeded;
      return false;
    }
    if (!_folder.IsInstalled)
      return true;
    MoveViewers(settings);
    return false;
  }

  /// <summary>Starts the install, or tries it again after a failure. Returns at once.</summary>
  public void Install()
  {
    if (Step == ElementNoteModStep.Installing || Step == ElementNoteModStep.Installed)
      return;
    Interlocked.Exchange(ref _received, 0);
    Interlocked.Exchange(ref _total, 0);
    Step = ElementNoteModStep.Installing;
    _cancellation?.Dispose();
    _cancellation = new CancellationTokenSource();
    CancellationToken cancellation = _cancellation.Token;
    _install = Task.Run(() => InstallAsync(cancellation));
  }

  /// <summary>Game thread, each frame while the window is open: takes the install's outcome.</summary>
  public void Tick()
  {
    Task install = _install;
    if (Step != ElementNoteModStep.Installing || install == null || !install.IsCompleted)
      return;
    _install = null;
    if (install.Status == TaskStatus.RanToCompletion)
    {
      MoveViewers(_settings());
      Step = ElementNoteModStep.Installed;
      return;
    }
    if (!install.IsCanceled)
      _logError("Install ElementNoteMod", install.Exception?.GetBaseException());
    Step = ElementNoteModStep.Failed;
  }

  private async Task InstallAsync(CancellationToken cancellation)
  {
    string download = _folder.NewDownload();
    try
    {
      await _source
        .FetchAsync(
          download,
          (received, total) =>
          {
            Interlocked.Exchange(ref _total, total);
            Interlocked.Exchange(ref _received, received);
          },
          cancellation
        )
        .ConfigureAwait(false);
      cancellation.ThrowIfCancellationRequested();
      _folder.Install(download);
    }
    finally
    {
      _folder.Discard(download);
    }
  }

  // The old viewers come back as ElementNoteMod's, and the question never comes again.
  private void MoveViewers(ElementSettings settings)
  {
    ElementNoteViewerMove.Move(settings, _oldViewerScale());
    settings.ElementNoteModNotice = ElementNoteModNotice.Moved;
    _layoutsChanged();
    _save();
  }

  public void Dispose()
  {
    _cancellation?.Cancel();
    _cancellation?.Dispose();
    _cancellation = null;
  }
}
