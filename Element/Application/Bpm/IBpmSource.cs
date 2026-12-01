using Element.Domain.Bpm;

namespace Element.Application.Bpm;

/// <summary>Reads the current tile's BPM inputs from the game; Infrastructure implements it.</summary>
internal interface IBpmSource
{
  BpmReading Read();
}
