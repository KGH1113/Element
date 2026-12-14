using UnityEngine;

namespace Element.Domain.Status;

internal readonly struct StatusSnapshot
{
  public bool HasMetrics { get; }
  public float StartProgress { get; }
  public float Progress { get; }
  public float XAccuracy { get; }
  public bool HasTime { get; }
  public bool IsMapTime { get; }
  public int CurrentSeconds { get; }
  public int TotalSeconds { get; }

  /// <summary>Time along the level's tiles, whether or not it has a song: from the first tile to the last.</summary>
  public bool HasMapTime { get; }
  public int MapCurrentSeconds { get; }
  public int MapTotalSeconds { get; }

  /// <summary>A frame rate that means nothing for what is shown, such as an OrbitRender video. Shown as "-".</summary>
  public const int UnknownFps = 0;

  public bool HasFps { get; }
  public int Fps { get; }
  public SystemLanguage Language { get; }

  private StatusSnapshot(
    bool hasMetrics,
    float startProgress,
    float progress,
    float xAccuracy,
    bool hasTime,
    bool isMapTime,
    int currentSeconds,
    int totalSeconds,
    bool hasMapTime,
    int mapCurrentSeconds,
    int mapTotalSeconds,
    bool hasFps,
    int fps,
    SystemLanguage language
  )
  {
    HasMetrics = hasMetrics;
    StartProgress = startProgress;
    Progress = progress;
    XAccuracy = xAccuracy;
    HasTime = hasTime;
    IsMapTime = isMapTime;
    CurrentSeconds = currentSeconds;
    TotalSeconds = totalSeconds;
    HasMapTime = hasMapTime;
    MapCurrentSeconds = mapCurrentSeconds;
    MapTotalSeconds = mapTotalSeconds;
    HasFps = hasFps;
    Fps = fps;
    Language = language;
  }

  public StatusSnapshot WithMetrics(float startProgress, float progress, float xAccuracy, SystemLanguage language)
  {
    return new StatusSnapshot(
      true,
      startProgress,
      progress,
      xAccuracy,
      HasTime,
      IsMapTime,
      CurrentSeconds,
      TotalSeconds,
      HasMapTime,
      MapCurrentSeconds,
      MapTotalSeconds,
      HasFps,
      Fps,
      language
    );
  }

  public StatusSnapshot WithTime(bool isMapTime, int currentSeconds, int totalSeconds, SystemLanguage language)
  {
    return new StatusSnapshot(
      HasMetrics,
      StartProgress,
      Progress,
      XAccuracy,
      true,
      isMapTime,
      currentSeconds,
      totalSeconds,
      HasMapTime,
      MapCurrentSeconds,
      MapTotalSeconds,
      HasFps,
      Fps,
      language
    );
  }

  public StatusSnapshot WithFps(bool hasFps, int fps)
  {
    return new StatusSnapshot(
      HasMetrics,
      StartProgress,
      Progress,
      XAccuracy,
      HasTime,
      IsMapTime,
      CurrentSeconds,
      TotalSeconds,
      HasMapTime,
      MapCurrentSeconds,
      MapTotalSeconds,
      hasFps,
      fps,
      Language
    );
  }

  public StatusSnapshot WithMapTime(int currentSeconds, int totalSeconds)
  {
    return new StatusSnapshot(
      HasMetrics,
      StartProgress,
      Progress,
      XAccuracy,
      HasTime,
      IsMapTime,
      CurrentSeconds,
      TotalSeconds,
      true,
      currentSeconds,
      totalSeconds,
      HasFps,
      Fps,
      Language
    );
  }
}
