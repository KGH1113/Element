using Element.Domain.Status;

namespace Element.Application.Status;

/// <summary>Reads progress, accuracy, time and frame rate from the game; Infrastructure implements it.</summary>
internal interface IStatusSource
{
  /// <summary>A play starts on this tile: the start progress and the song clock start over from it.</summary>
  void BeginRun(int startFloor);

  StatusSnapshot ReadMetrics(StatusSnapshot current);
  StatusSnapshot ReadTime(StatusSnapshot current, int? framesPerSecond = null);
}
