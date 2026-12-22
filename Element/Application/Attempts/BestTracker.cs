using System;
using Element.Domain.Attempts;

namespace Element.Application.Attempts;

/// <summary>
/// Keeps the farthest progress of each start and speed, as JipperResourcePack's Best does.
/// <see cref="AttemptTracker"/> tells it which play runs, so a play it does not count (autoplay,
/// no-fail, another mod's skip rule) shows the record without setting one.
/// </summary>
internal sealed class BestTracker : IBestSource, IDisposable
{
  private readonly IBestStore _store;
  private readonly BestBook _book;
  private readonly RisingBest _shown;
  private AttemptRun _run;

  public BestTracker(IPlayProgressSource progress, IBestStore store)
  {
    _shown = new RisingBest(progress);
    _store = store ?? throw new ArgumentNullException(nameof(store));
    _book = store.Load() ?? new BestBook();
  }

  public float? Read() => _shown.Value;

  public void Begin(AttemptRun run)
  {
    End();
    _run = run;
    // With no record yet, the start tile is the farthest so far, so the best is never below the progress shown.
    _shown.Begin(Math.Max(run.ProgressAtStart, _book.Read(run.Map, run.Key) ?? 0f), run.IsCounted);
  }

  /// <summary>The play reached the next tile. Runs on every tile.</summary>
  public void Reach() => _shown.Reach();

  /// <summary>The play ended. A new record is saved here so no tile waits for it.</summary>
  public void End()
  {
    bool raised = _shown.Raised;
    // The overlay may still show the ended play, so its best stays readable.
    _shown.Begin(_shown.Value, false);
    if (!raised)
      return;
    _book.Raise(_run.Map, _run.Key, _shown.Value.Value);
    _store.Save(_book);
  }

  /// <summary>A play the game can't describe started: its record is not known.</summary>
  public void Forget()
  {
    End();
    _shown.Begin(null, false);
  }

  public void Dispose()
  {
    End();
    _store.Flush();
  }
}
