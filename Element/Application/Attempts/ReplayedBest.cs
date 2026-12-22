namespace Element.Application.Attempts;

/// <summary>
/// The best progress the overlay shows. While TUFReplay replays or renders a run, it is the
/// record that run started with, raised as the replay passes it just as it was when the run was
/// played, or unknown ("-") for a run recorded without it; otherwise the live record.
/// </summary>
internal sealed class ReplayedBest : IBestSource
{
  private readonly BestTracker _live;
  private readonly RisingBest _recorded;
  private bool _replaying;

  /// <param name="live">Null when attempt counting could not start; the best is then unknown.</param>
  public ReplayedBest(BestTracker live, IPlayProgressSource progress)
  {
    _live = live;
    _recorded = new RisingBest(progress);
  }

  public float? Read() => _replaying ? _recorded.Value : _live?.Read();

  /// <summary>The play, or the replay, reached the next tile. A replay never touches the live record.</summary>
  public void Reach()
  {
    if (_replaying)
      _recorded.Reach();
    else
      _live?.Reach();
  }

  /// <summary>A replay begins; its record is unknown until <see cref="ShowRecorded"/>.</summary>
  public void BeginReplay()
  {
    _replaying = true;
    _recorded.Begin(null, false);
  }

  /// <summary>The record the replayed run started with, in place of what was shown before. Only during a replay.</summary>
  /// <param name="best">Null when the run was recorded without it.</param>
  public void ShowRecorded(float? best) => _recorded.Begin(best, true);

  public void EndReplay()
  {
    _replaying = false;
    _recorded.Begin(null, false);
  }
}
