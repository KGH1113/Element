using System.Collections.Generic;
using Element.Application.Attempts;
using Element.Application.Bpm;
using Element.Application.Judgement;
using Element.Application.Overlay;
using Element.Application.Status;
using Element.Domain.Attempts;
using Element.Domain.Bpm;
using Element.Domain.Judgement;
using Element.Domain.Status;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Application.Status;

/// <summary>Start progress is the tile a play starts on, checkpoint restarts included (issue #14).</summary>
internal static class StatusFeatureTests
{
  [Suite("start progress follows each play's start tile, also when a checkpoint restart keeps the overlay up")]
  public static void StartProgressFollowsEachPlay()
  {
    Game game = new();
    View<StatusSnapshot> status = new();
    OverlayCoordinator overlay = Coordinator(game, status);

    overlay.BeginRun(0);
    overlay.Show();
    Equal(0f, status.Last.StartProgress, 0.0001f, "a play from the first tile starts at 0%");

    // The editor restarts from the checkpoint without hiding the overlay, before
    // the planet leaves the tile it died on.
    game.Planet = 55;
    overlay.BeginRun(40);
    overlay.Show();
    Equal(0.4f, status.Last.StartProgress, 0.0001f, "a restart in the editor starts at the checkpoint");

    // A custom level hides the overlay between the two plays, and the planet
    // reaches the checkpoint only after the overlay shows again.
    overlay.Hide();
    game.Planet = 70;
    overlay.BeginRun(40);
    overlay.Show();
    Equal(0.4f, status.Last.StartProgress, 0.0001f, "a restart in a custom level starts at the checkpoint");

    // Turning record mode off mid-play shows the overlay again in the same run.
    overlay.Hide();
    overlay.Show();
    Equal(0.4f, status.Last.StartProgress, 0.0001f, "showing the overlay again keeps the run's start");
    Check(game.Runs == 3, "showing the overlay again starts no run");

    // Record mode hides the overlay for a whole play; the run still begins.
    overlay.Hide();
    overlay.BeginRun(20);
    overlay.Show();
    Equal(0.2f, status.Last.StartProgress, 0.0001f, "a play the overlay sat out still sets the start");
  }

  private static OverlayCoordinator Coordinator(Game game, View<StatusSnapshot> status) =>
    new(
      new JudgementFeature(new NoJudgements(), new View<JudgementSnapshot>()),
      new StatusFeature(game, status),
      new BpmFeature(new NoBpm(), new View<BpmSnapshot>()),
      new ComboFeature(new View<ComboSnapshot>()),
      new TimingScaleFeature(new NoTimingScale(), new View<TimingScaleSnapshot>()),
      new AttemptFeature(new NoAttempts(), new View<AttemptCounts>()),
      new MaxXAccuracyFeature(new NoMaxXAccuracy(), new View<float?>()),
      new BestFeature(new NoBest(), new View<float?>())
    );

  /// <summary>A level of 100 tiles whose planet sits where the test puts it.</summary>
  private sealed class Game : IStatusSource
  {
    private const int Floors = 100;
    private int _startFloor;

    public int Planet { get; set; }
    public int Runs { get; private set; }

    public void BeginRun(int startFloor)
    {
      _startFloor = startFloor;
      Runs++;
    }

    public StatusSnapshot ReadMetrics(StatusSnapshot current) =>
      current.WithMetrics((float)_startFloor / Floors, (float)(Planet + 1) / Floors, 1f);

    public StatusSnapshot ReadTime(StatusSnapshot current, int? framesPerSecond = null) => current;
  }

  private sealed class NoJudgements : IJudgementSource
  {
    public bool TryRead(out JudgementSnapshot snapshot)
    {
      snapshot = default;
      return false;
    }
  }

  private sealed class NoBpm : IBpmSource
  {
    public BpmReading Read() => default;
  }

  private sealed class NoTimingScale : ITimingScaleSource
  {
    public TimingScaleSnapshot Read() => default;
  }

  private sealed class NoAttempts : IAttemptSource
  {
    public AttemptCounts Read() => default;
  }

  private sealed class NoMaxXAccuracy : IMaxXAccuracySource
  {
    public float? Read(int? tile) => null;

    public bool StaysOnTile(HitMargin hit) => false;
  }

  private sealed class NoBest : IBestSource
  {
    public float? Read() => null;
  }

  private sealed class View<T> : IOverlayView<T>
  {
    private readonly List<T> _rendered = new();

    public T Last => _rendered[_rendered.Count - 1];

    public void Show() { }

    public void Hide() { }

    public void Render(T snapshot) => _rendered.Add(snapshot);

    public void Dispose() { }
  }
}
