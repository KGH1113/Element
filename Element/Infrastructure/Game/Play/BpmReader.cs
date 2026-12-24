using Element.Application.Bpm;
using Element.Domain.Bpm;

namespace Element.Infrastructure.Game.Play;

internal sealed class BpmReader : IBpmSource
{
  private readonly LevelTileTimings _tiles = new();

  public BpmReading Read()
  {
    scrController controller = scrController.instance;
    return controller == null ? default : ReadAt(controller, controller.currFloor ?? controller.firstFloor);
  }

  /// <summary>
  /// The tile <paramref name="planet"/> is on, whether or not the game follows it yet; nothing
  /// for another player's planet, as the overlay shows the first player's.
  /// </summary>
  public BpmReading Read(scrPlanet planet)
  {
    scrController controller = scrController.instance;
    if (controller == null || planet == null || planet.planetarySystem != controller.planetarySystem)
      return default;
    return ReadAt(controller, planet.currfloor);
  }

  private BpmReading ReadAt(scrController controller, scrFloor floor)
  {
    scrConductor conductor = scrConductor.instance;
    if (floor == null || conductor == null || conductor.song == null)
      return default;

    double? nextEntryTime = floor.nextfloor == null ? null : floor.nextfloor.entryTime;
    double planetSpeed = controller.planetarySystem.speed;
    // Like JipperResourcePack, pseudo chords are looked for only where scnGame plays: custom levels and the editor.
    ITileTimings tiles = scnGame.instance != null && _tiles.Use(scrLevelMaker.instance) ? _tiles : null;
    return new BpmReading(
      floor.seqID,
      conductor.bpm,
      conductor.song.pitch,
      planetSpeed,
      floor.entryTime,
      nextEntryTime,
      tiles
    );
  }
}
