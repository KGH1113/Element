using System;

namespace Element.Application.Attempts;

/// <summary>The best shown during one play: the record it started with, raised as the play passes it.</summary>
internal sealed class RisingBest
{
  private readonly IPlayProgressSource _progress;
  private bool _rises;

  public RisingBest(IPlayProgressSource progress)
  {
    _progress = progress ?? throw new ArgumentNullException(nameof(progress));
  }

  /// <summary>0 to 1; null when the record is not known.</summary>
  public float? Value { get; private set; }

  /// <summary>Whether this play passed the record.</summary>
  public bool Raised { get; private set; }

  /// <param name="best">The record the play starts with; one that is not known stays so.</param>
  /// <param name="rises">False for a play that can't set a record.</param>
  public void Begin(float? best, bool rises)
  {
    Value = best;
    Raised = false;
    _rises = rises && best.HasValue;
  }

  /// <summary>
  /// The play reached the next tile. Once autoplay or no-fail carried it, the rest of the
  /// play sets no record, even after they are turned off again.
  /// </summary>
  public void Reach()
  {
    if (!_rises)
      return;
    if (!_progress.TryRead(out float progress))
    {
      _rises = false;
      return;
    }
    if (progress > Value)
    {
      Value = progress;
      Raised = true;
    }
  }
}
