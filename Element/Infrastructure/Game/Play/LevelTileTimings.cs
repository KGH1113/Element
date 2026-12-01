using System.Collections.Generic;
using Element.Domain.Bpm;

namespace Element.Infrastructure.Game.Play;

/// <summary>The level maker's floors as tiles, read from the floor each time one is asked for.</summary>
internal sealed class LevelTileTimings : ITileTimings
{
  private List<scrFloor> _floors;

  /// <summary>Reads <paramref name="levelMaker"/>'s floors from now on; false when it has none.</summary>
  public bool Use(scrLevelMaker levelMaker)
  {
    _floors = levelMaker == null ? null : levelMaker.listFloors;
    return _floors != null;
  }

  public int Count => _floors?.Count ?? 0;

  public TileTiming this[int index]
  {
    get
    {
      scrFloor floor = _floors[index];
      return new TileTiming(floor.angleLength, floor.midSpin, floor.speed, floor.entryTime);
    }
  }
}
