namespace Element.Domain.Bpm;

/// <summary>The level's tiles in play order, numbered as the game numbers its floors.</summary>
internal interface ITileTimings
{
  int Count { get; }

  TileTiming this[int index] { get; }
}
