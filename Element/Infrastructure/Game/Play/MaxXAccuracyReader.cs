using System;
using System.Collections.Generic;
using Element.Application.Judgement;
using Element.Domain.Judgement;

namespace Element.Infrastructure.Game.Play;

/// <summary>
/// The single player's best X-Accuracy still possible. The game keeps one too
/// (scrMarginTracker.maxPossibleXAcc), but it takes the tiles before a checkpoint off twice,
/// takes midspins and autoplay tiles before the start for tiles that were hit, and leaves out
/// what checkpoints cost. This one counts the tiles left and ends as the X-Accuracy shown.
/// </summary>
internal sealed class MaxXAccuracyReader : IMaxXAccuracySource
{
  // scrMarginTracker.CalculatePercentAcc keeps this much for each checkpoint used, outside the level editor.
  private const double KeptPerCheckpoint = 0.9875;

  private static readonly Func<scrFloor, int> Number = floor => floor.seqID;

  // What each judgment is worth by its number, and whether X-Accuracy counts it at all.
  private readonly double[] _worth;
  private readonly bool[] _judged;

  public MaxXAccuracyReader()
  {
    int size = 0;
    foreach (HitMargin margin in HitMarginHelper.PlayerHitMarginWeights.Keys)
      size = Math.Max(size, (int)margin + 1);
    _worth = new double[size];
    _judged = new bool[size];
    foreach (KeyValuePair<HitMargin, double> margin in HitMarginHelper.PlayerHitMarginWeights)
    {
      _worth[(int)margin.Key] = margin.Value;
      _judged[(int)margin.Key] = true;
    }
  }

  public float? Read(int? tile)
  {
    scrController controller = scrController.instance;
    scrLevelMaker level = scrLevelMaker.instance;
    scrMarginTracker[] trackers = scrMistakesManager.marginTrackers;
    if (controller == null || level == null || level.PlayerHitFloors == null)
      return null;
    if (trackers == null || trackers.Length != 1 || trackers[0]?.hitMarginsCount == null)
      return null;

    int[] hits = trackers[0].hitMarginsCount;
    double worth = 0;
    int judged = 0;
    for (int i = 0; i < hits.Length && i < _worth.Length; i++)
      if (_judged[i])
      {
        worth += hits[i] * _worth[i];
        judged += hits[i];
      }

    // Practice ends before the level does.
    int last = GCS.practiceMode ? GCS.checkpointNum + GCS.practiceLength : int.MaxValue;
    int remaining = MaxXAccuracy.CountAfter(level.PlayerHitFloors, Number, tile ?? controller.currentSeqID, last);
    double kept = scnEditor.instance != null ? 1 : Math.Pow(KeptPerCheckpoint, scrController.checkpointsUsed);
    return MaxXAccuracy.Of(worth, judged, remaining, kept);
  }

  // A miss counts as one that moves on: only no-fail and safe tiles let a play go on after it, on the next tile.
  public bool StaysOnTile(HitMargin hit) => hit != HitMargin.FailMiss && !hit.IsCounted();
}
