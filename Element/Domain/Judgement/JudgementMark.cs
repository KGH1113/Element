namespace Element.Domain.Judgement;

/// <summary>What ADOFAI leaves on the track beside its judgment text.</summary>
internal enum JudgementMark
{
  /// <summary>
  /// The X where a key was pressed outside the tile's timing. Pressing too early
  /// leaves it most; pressing too late, or one key too many, leaves the same one.
  /// </summary>
  TooEarly,

  /// <summary>The skull where a miss or an overload would have ended the play without No Fail.</summary>
  Death,
}
