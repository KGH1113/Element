using Element.Application.Attempts;

namespace Element.Infrastructure.Game.Play;

internal sealed class PlayProgressReader : IPlayProgressSource
{
  public bool TryRead(out float progress)
  {
    progress = 0f;
    scrController controller = scrController.instance;
    if (controller == null || RDC.auto || controller.noFail || TileCount() == 0)
      return false;
    progress = controller.percentComplete;
    return true;
  }

  /// <summary>The progress the game shows while the player stands on <paramref name="tile"/>, 0 to 1.</summary>
  public static float On(int tile)
  {
    int count = TileCount();
    return count == 0 ? 0f : UnityEngine.Mathf.Clamp01((float)(tile + 1) / count);
  }

  private static int TileCount()
  {
    scrLevelMaker level = scrLevelMaker.instance;
    return level == null || level.listFloors == null ? 0 : level.listFloors.Count;
  }
}
