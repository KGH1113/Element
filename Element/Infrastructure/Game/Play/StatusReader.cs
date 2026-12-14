using System;
using Element.Application.Rendering;
using Element.Application.Status;
using Element.Domain.Status;
using UnityEngine;

namespace Element.Infrastructure.Game.Play;

internal sealed class StatusReader : IStatusSource
{
  private readonly IRenderVideo _video;
  private bool _songStarted;
  private float _startProgress;

  public StatusReader(IRenderVideo video) => _video = video;

  // The game starts a checkpoint play before its planet reaches the checkpoint (a
  // custom level moves it two frames later, the editor never hides the overlay
  // between plays), so the start tile comes from the play, not from the planet.
  public void BeginRun(int startFloor)
  {
    _songStarted = false;
    _startProgress = ProgressAt(startFloor);
  }

  public StatusSnapshot ReadMetrics(StatusSnapshot current)
  {
    scrController controller = scrController.instance;
    scrPlayerManager playerManager = scrPlayerManager.instance;
    if (controller == null || playerManager == null || playerManager.mistakesManager == null)
      return current;

    float progress = Mathf.Clamp01(controller.percentComplete);
    float xAccuracy = playerManager.mistakesManager.percentXAcc;
    if (float.IsNaN(xAccuracy) || float.IsInfinity(xAccuracy))
      xAccuracy = 1f;

    return current.WithMetrics(_startProgress, progress, Mathf.Clamp01(xAccuracy), RDString.language);
  }

  public StatusSnapshot ReadTime(StatusSnapshot current, int? framesPerSecond = null)
  {
    if (framesPerSecond.HasValue)
      current = current.WithFps(true, framesPerSecond.Value);

    scrController controller = scrController.instance;
    scrConductor conductor = scrConductor.instance;
    if (controller == null || conductor == null)
      return current;

    bool hasMapTime = TryReadMapTime(controller, conductor, out int mapSeconds, out int mapTotalSeconds);
    if (hasMapTime)
      current = current.WithMapTime(mapSeconds, mapTotalSeconds);

    AudioSource song = conductor.song;
    if (song != null && song.clip != null)
    {
      int totalSeconds = Math.Max(0, (int)song.clip.length);
      int currentSeconds;
      if (_video?.IsRendering == true)
      {
        // OrbitRender moves the conductor to every video frame and plays the
        // song only for its audio capture, so the song's position in the clip
        // comes from the conductor.
        currentSeconds = (int)Math.Max(0d, conductor.addoffset + conductor.songposition_minusi);
      }
      else
      {
        currentSeconds = Math.Max(0, (int)song.time);
        if (song.time > 0f)
          _songStarted = true;
        else if (_songStarted)
          currentSeconds = totalSeconds;
      }

      currentSeconds = Math.Min(currentSeconds, totalSeconds);
      return current.WithTime(false, currentSeconds, totalSeconds, RDString.language);
    }

    // A level without a song shows its map time in the time values too.
    return hasMapTime ? current.WithTime(true, mapSeconds, mapTotalSeconds, RDString.language) : current;
  }

  // Read the way JipperResourcePack reads it: the conductor's place in the level, up to the last tile.
  private static bool TryReadMapTime(
    scrController controller,
    scrConductor conductor,
    out int currentSeconds,
    out int totalSeconds
  )
  {
    currentSeconds = totalSeconds = 0;
    scrLevelMaker levelMaker = scrLevelMaker.instance;
    if (levelMaker == null || levelMaker.listFloors == null || levelMaker.listFloors.Count == 0)
      return false;

    double totalTime = Math.Max(0d, levelMaker.listFloors[levelMaker.listFloors.Count - 1].entryTime);
    double mapTime = controller.state == States.Start ? 0d : conductor.addoffset + conductor.songposition_minusi;
    mapTime = Math.Max(0d, Math.Min(mapTime, totalTime));
    currentSeconds = (int)mapTime;
    totalSeconds = (int)totalTime;
    return true;
  }

  private static float ProgressAt(int floor)
  {
    scrLevelMaker levelMaker = scrLevelMaker.instance;
    if (levelMaker == null || levelMaker.listFloors == null || levelMaker.listFloors.Count == 0)
      return 0f;

    return Mathf.Clamp01((float)floor / levelMaker.listFloors.Count);
  }
}
