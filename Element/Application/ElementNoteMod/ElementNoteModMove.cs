using System;
using System.IO;
using System.Text;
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
/// <para>
/// Everything runs on the game thread except finding, downloading, checking and
/// unpacking the package; <see cref="Tick"/> picks up how they went.
/// </para>
/// <para>
/// What fails only for a moment never reaches the player: a dropped connection
/// is tried again twice, going on from the bytes already received, and a
/// package that arrives broken is downloaded once more from scratch.
/// </para>
/// </remarks>
internal sealed class ElementNoteModMove : IElementNoteModInstall, IDisposable
{
  // Before each try again by itself: a second, then three.
  private static readonly TimeSpan[] Waits = { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3) };

  // GitHub asking to wait longer than this is shown to the player rather than waited out.
  private static readonly TimeSpan LongestQuietWait = TimeSpan.FromSeconds(5);

  private readonly Func<ElementSettings> _settings;
  private readonly IElementNoteModSource _source;
  private readonly IElementNoteModFolder _folder;
  private readonly Func<bool> _save;
  private readonly Action _layoutsChanged;
  private readonly Action<string, Exception> _logError;
  private readonly Func<bool> _online;
  private readonly int _kitVersion;
  private readonly Action _quitGame;
  private readonly Func<TimeSpan, CancellationToken, Task> _wait;
  private CancellationTokenSource _cancellation;
  private Task _install;
  private string _archive;
  private bool _cancelled;
  private long _received,
    _total;
  private int _stage,
    _attempt,
    _again;

  /// <param name="save">Writes the settings file; false when it couldn't.</param>
  /// <param name="layoutsChanged">The layouts in use gained ElementNoteMod's viewers: the overlay takes them.</param>
  /// <param name="online">Whether this PC has a network now; read on the game thread only.</param>
  /// <param name="kitVersion">This Element's ElementKit version; a package built for a newer one isn't installed.</param>
  /// <param name="quitGame">Closes the game.</param>
  /// <param name="wait">Waits before a try again; tests leave it out to wait no time.</param>
  public ElementNoteModMove(
    Func<ElementSettings> settings,
    IElementNoteModSource source,
    IElementNoteModFolder folder,
    Func<bool> save,
    Action layoutsChanged,
    Action<string, Exception> logError,
    Func<bool> online = null,
    int kitVersion = int.MaxValue,
    Action quitGame = null,
    Func<TimeSpan, CancellationToken, Task> wait = null
  )
  {
    _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    _source = source ?? throw new ArgumentNullException(nameof(source));
    _folder = folder ?? throw new ArgumentNullException(nameof(folder));
    _save = save ?? (() => true);
    _layoutsChanged = layoutsChanged ?? (() => { });
    _logError = logError ?? ((_, _) => { });
    _online = online ?? (() => true);
    _kitVersion = kitVersion;
    _quitGame = quitGame ?? (() => { });
    _wait = wait ?? ((_, _) => Task.CompletedTask);
  }

  public ElementNoteModStep Step { get; private set; } = ElementNoteModStep.Ask;

  public ElementNoteModStage Stage => (ElementNoteModStage)Volatile.Read(ref _stage);

  public int Attempt => Volatile.Read(ref _attempt);

  public bool Again => Volatile.Read(ref _again) != 0;

  /// <summary>Bytes of the package received so far; read any time.</summary>
  public long Received => Interlocked.Read(ref _received);

  /// <summary>Bytes in the whole package; 0 until the release says.</summary>
  public long Total => Interlocked.Read(ref _total);

  public ElementNoteModFailure Failure { get; private set; }

  public bool CanCancel => Step == ElementNoteModStep.Installing && Stage != ElementNoteModStage.Unpacking;

  public bool HadHand { get; private set; }

  public bool HadFoot { get; private set; }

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
    (HadHand, HadFoot) = ElementNoteViewerMove.Limbs(settings);
    if (!_folder.IsInstalled)
      return true;
    MoveViewers(settings);
    _save();
    return false;
  }

  public void Install() => Start(resume: false);

  public void Resume() => Start(resume: true);

  public void Cancel()
  {
    if (!CanCancel)
      return;
    _cancelled = true;
    _cancellation?.Cancel();
  }

  public void Resave()
  {
    if (Failure?.Problem == ElementNoteModProblem.LayoutNotSaved)
      Finish();
  }

  public void Quit()
  {
    // Only a finished move has viewers a failed save would lose.
    if (_save() || Step != ElementNoteModStep.Installed)
    {
      _quitGame();
      return;
    }
    Fail(new ElementNoteModFailure(ElementNoteModProblem.LayoutNotSaved));
  }

  public void Tick()
  {
    // Back online: the install goes on where it stopped, with no button pressed.
    if (Step == ElementNoteModStep.Failed && Failure?.Problem == ElementNoteModProblem.Offline && _online())
    {
      Start(resume: true);
      return;
    }
    Task install = _install;
    if (Step != ElementNoteModStep.Installing || install == null || !install.IsCompleted)
      return;
    _install = null;
    if (install.Status == TaskStatus.RanToCompletion)
    {
      DiscardArchive();
      Finish();
      return;
    }
    if (install.IsCanceled && _cancelled)
    {
      DiscardArchive();
      Step = ElementNoteModStep.Ask;
      return;
    }
    Exception error = install.Exception?.GetBaseException() ?? new OperationCanceledException("The install stopped.");
    ElementNoteModFailure failure = FailureOf(error);
    if (failure.Problem != ElementNoteModProblem.Offline)
      _logError("Install ElementNoteMod", error);
    // A package that is broken is downloaded from scratch next time.
    if (failure.Problem == ElementNoteModProblem.Damaged)
      DiscardArchive();
    Fail(failure);
  }

  private void Start(bool resume)
  {
    if (Step is ElementNoteModStep.Installing or ElementNoteModStep.Installed)
      return;
    if (Failure?.Problem == ElementNoteModProblem.LayoutNotSaved)
    {
      Finish();
      return;
    }
    if (!resume)
      DiscardArchive();
    Failure = null;
    _cancelled = false;
    Volatile.Write(ref _attempt, 0);
    Volatile.Write(ref _again, 0);
    Volatile.Write(ref _stage, (int)ElementNoteModStage.Connecting);
    if (!resume)
      Interlocked.Exchange(ref _received, 0);
    if (!_online())
    {
      Fail(new ElementNoteModFailure(ElementNoteModProblem.Offline) { Received = Received, Total = Total });
      return;
    }
    Step = ElementNoteModStep.Installing;
    _cancellation?.Dispose();
    _cancellation = new CancellationTokenSource();
    CancellationToken cancellation = _cancellation.Token;
    _archive ??= _folder.NewDownload();
    string archive = _archive;
    _install = Task.Run(() => InstallAsync(archive, cancellation));
  }

  private async Task InstallAsync(string archive, CancellationToken cancellation)
  {
    SetStage(ElementNoteModStage.Connecting);
    ElementNoteModPackage package = await Patiently(
        () => _source.FindAsync(cancellation),
        ElementNoteModStage.Connecting,
        cancellation
      )
      .ConfigureAwait(false);
    if (package.ElementKit == null || package.ElementKit.Value > _kitVersion)
      throw new ElementNoteModException(
        ElementNoteModProblem.NoMatchingVersion,
        "ElementNoteMod "
          + package.Version
          + " is built for ElementKit "
          + (package.ElementKit?.ToString() ?? "before 1")
          + "; this Element has "
          + _kitVersion
          + "."
      );
    Interlocked.Exchange(ref _total, package.Bytes);
    long have = File.Exists(archive) ? new FileInfo(archive).Length : 0;
    Interlocked.Exchange(ref _received, Math.Min(have, package.Bytes));
    _folder.Prepare(Math.Max(0, package.Bytes - have), package.UnpackedBytes);
    for (bool again = false; ; again = true)
    {
      await Patiently(
          async () =>
          {
            await _source
              .DownloadAsync(
                package,
                archive,
                (received, total) =>
                {
                  Interlocked.Exchange(ref _total, total);
                  Interlocked.Exchange(ref _received, received);
                },
                cancellation
              )
              .ConfigureAwait(false);
            return true;
          },
          ElementNoteModStage.Downloading,
          cancellation
        )
        .ConfigureAwait(false);
      SetStage(ElementNoteModStage.Checking);
      try
      {
        _source.Verify(package, archive);
        break;
      }
      catch (ElementNoteModException broken) when (broken.Failure.Problem == ElementNoteModProblem.Damaged && !again)
      {
        // Broken once: the second download starts from nothing.
        _folder.Discard(archive);
        Interlocked.Exchange(ref _received, 0);
        Volatile.Write(ref _again, 1);
      }
    }
    cancellation.ThrowIfCancellationRequested();
    SetStage(ElementNoteModStage.Unpacking);
    _folder.Install(archive);
  }

  // Runs one step of the install, trying it again by itself when it only failed for a moment.
  private async Task<T> Patiently<T>(Func<Task<T>> work, ElementNoteModStage stage, CancellationToken cancellation)
  {
    for (int attempt = 0; ; attempt++)
    {
      SetStage(stage);
      try
      {
        return await work().ConfigureAwait(false);
      }
      catch (ElementNoteModException stopped)
        when (attempt < Waits.Length && Passing(stopped.Failure) && !cancellation.IsCancellationRequested)
      {
        Volatile.Write(ref _attempt, attempt + 1);
        SetStage(ElementNoteModStage.Reconnecting);
        await _wait(Waits[attempt], cancellation).ConfigureAwait(false);
      }
    }
  }

  // What usually passes by itself: a dropped or unanswered connection, GitHub asking for a short wait.
  private static bool Passing(ElementNoteModFailure failure) =>
    failure.Problem is ElementNoteModProblem.Interrupted or ElementNoteModProblem.SiteBlocked
    || (
      failure.Problem == ElementNoteModProblem.SiteTrouble
      && (failure.RetryAt == null || failure.RetryAt.Value - DateTime.UtcNow <= LongestQuietWait)
    );

  private ElementNoteModFailure FailureOf(Exception error)
  {
    ElementNoteModFailure failure = error is ElementNoteModException known
      ? known.Failure
      : new ElementNoteModFailure(ElementNoteModProblem.Unknown) { Details = Describe(error) };
    // A connection that failed while the PC has no network at all is just that.
    if (
      failure.Problem
        is ElementNoteModProblem.SiteBlocked
          or ElementNoteModProblem.Interrupted
          or ElementNoteModProblem.SiteTrouble
      && !_online()
    )
      failure = new ElementNoteModFailure(ElementNoteModProblem.Offline);
    failure.Stage = Stage;
    failure.Received = Received;
    failure.Total = Total;
    return failure;
  }

  // The stage and every exception inside the error, for the player to copy.
  private string Describe(Exception error)
  {
    StringBuilder text = new();
    text.Append("ElementNoteMod install, ").Append(Stage).Append(':');
    for (Exception current = error; current != null; current = current.InnerException)
      text.Append('\n').Append(current.GetType().Name).Append(": ").Append(current.Message);
    return text.ToString();
  }

  // ElementNoteMod is in: the old viewers become its elements, and the move is saved.
  private void Finish()
  {
    try
    {
      MoveViewers(_settings());
      if (_save())
      {
        Failure = null;
        Step = ElementNoteModStep.Installed;
        return;
      }
      _logError("Save the moved ElementNote viewers", new IOException("The settings file wasn't written."));
    }
    catch (Exception exception)
    {
      _logError("Move the ElementNote viewers", exception);
    }
    Fail(new ElementNoteModFailure(ElementNoteModProblem.LayoutNotSaved));
  }

  // The old viewers come back as ElementNoteMod's, and the question never comes again.
  private void MoveViewers(ElementSettings settings)
  {
    ElementNoteViewerMove.Move(settings);
    settings.ElementNoteModNotice = ElementNoteModNotice.Moved;
    _layoutsChanged();
  }

  private void Fail(ElementNoteModFailure failure)
  {
    Failure = failure;
    Step = ElementNoteModStep.Failed;
  }

  private void SetStage(ElementNoteModStage stage) => Volatile.Write(ref _stage, (int)stage);

  private void DiscardArchive()
  {
    if (_archive == null)
      return;
    _folder.Discard(_archive);
    _archive = null;
  }

  public void Dispose()
  {
    _cancellation?.Cancel();
    _cancellation?.Dispose();
    _cancellation = null;
    // A download still writing keeps its file; it is left for the next start's sweep.
    if (_install == null || _install.IsCompleted)
      DiscardArchive();
  }
}
