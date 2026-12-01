using Element.Application.Bpm;
using Element.Domain.Bpm;

namespace Element.Infrastructure.Game.Play;

internal sealed class BpmReader : IBpmSource
{
  private readonly LevelTileTimings _tiles = new();

  public BpmReading Read()
  {
    scrController controller = scrController.instance;
    scrConductor conductor = scrConductor.instance;
    if (controller == null || conductor == null || conductor.song == null)
      return default;

    scrFloor floor = controller.currFloor ?? controller.firstFloor;
    if (floor == null)
      return default;

    double? nextEntryTime = floor.nextfloor == null ? null : floor.nextfloor.entryTime;
    double planetSpeed = controller.playerOne.planetarySystem.speed;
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
