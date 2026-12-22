using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using ADOFAI;
using Element.Configuration.Effects;
using Element.Infrastructure.Game.Effects;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.Game;

internal static class EffectFilterTests
{
  [Suite(
    "effect filter copies only changed tracks, ignores NONE tags, keeps hitbox decorations and fixes tile animations"
  )]
  public static void Run()
  {
    CopiesOnlyTracksThatChangeOpacity();
    IgnoresTheGamesNoneTag();
    FollowingCameraUsesTheChosenZoom();
    HitboxDecorationsHaveTheirOwnOption();
    FollowChangesAndCycles();
    FollowReverseReferences();
    MixedReferences();
    FilterLargeDecorationSet(false);
    FilterLargeDecorationSet(true);
    TrackAnimationsKeepTheOpeningAppearanceAndHidePassedTiles();
  }

  private static void HitboxDecorationsHaveTheirOwnOption()
  {
    LevelEvent kill = Fixture(LevelEventType.AddDecoration, ("tag", "spike"), ("hitbox", HitboxType.Kill));
    LevelEvent trigger = Fixture(LevelEventType.AddDecoration, ("tag", "NONE"), ("hitbox", HitboxType.Event));
    LevelEvent visual = Fixture(LevelEventType.AddDecoration, ("tag", "star"), ("hitbox", HitboxType.None));
    LevelEvent untagged = Fixture(LevelEventType.AddText);
    LevelEvent moveKill = Fixture(LevelEventType.MoveDecorations, ("tag", "star spike"));
    LevelEvent moveVisual = Fixture(LevelEventType.MoveDecorations, ("tag", "star"));
    LevelEvent moveNone = Fixture(LevelEventType.MoveDecorations, ("tag", "NONE"));
    var source = new LevelData(false)
    {
      levelEvents = new EventsArray<LevelEvent> { moveKill, moveVisual, moveNone },
      decorations = new DecorationsArray<LevelEvent> { kill, trigger, visual, untagged },
    };
    List<LevelEvent> Filtered(RemovedEffects effects)
    {
      var items = new List<LevelEvent> { kill, trigger, visual, untagged, moveKill, moveVisual, moveNone };
      EffectLevelFilter.FilterEditorDecorations(items, source, effects);
      return items;
    }

    List<LevelEvent> decorations = Filtered(RemovedEffects.Decorations);
    Check(
      decorations.Count == 3
        && decorations.Contains(kill)
        && decorations.Contains(trigger)
        && decorations.Contains(moveKill),
      "Removing decorations must keep kill and event hitboxes and the moves that target their tags."
    );
    List<LevelEvent> hitboxes = Filtered(RemovedEffects.HitboxDecorations);
    Check(
      hitboxes.Count == 5 && !hitboxes.Contains(kill) && !hitboxes.Contains(trigger),
      "Removing hitbox decorations must remove only decorations with a kill or event hitbox."
    );
    Check(
      Filtered(RemovedEffects.Decorations | RemovedEffects.HitboxDecorations).Count == 0,
      "Both options together must remove every decoration and decoration move, as Decorations did before."
    );
    Check(
      EffectLevelFilter.IsHitboxDecoration(Fixture(LevelEventType.AddDecoration, ("hitbox", "Kill")))
        && !EffectLevelFilter.IsHitboxDecoration(Fixture(LevelEventType.AddDecoration, ("hitbox", "None")))
        && !EffectLevelFilter.IsHitboxDecoration(Fixture(LevelEventType.AddDecoration)),
      "A hitbox stored by name must be recognized, and a missing or None hitbox is not one."
    );
  }

  private static void TrackAnimationsKeepTheOpeningAppearanceAndHidePassedTiles()
  {
    LevelEvent settings = Fixture(
      LevelEventType.TrackSettings,
      ("trackAnimation", TrackAnimationType.Assemble),
      ("beatsAhead", 3f),
      ("trackDisappearAnimation", TrackAnimationType2.None),
      ("beatsBehind", 4f)
    );
    EffectLevelFilter.FixAnimations(settings);
    Check(
      settings["trackAnimation"] is TrackAnimationType.Assemble,
      "The map's opening tile appearance must stay, as in Enhanced Effect Remover."
    );
    Check(
      settings["trackDisappearAnimation"] is TrackAnimationType2.Fade
        && settings["beatsAhead"] is float ahead
        && ahead == 8f
        && settings["beatsBehind"] is float behind
        && behind == 0f,
      "Tiles must appear 8 beats ahead and fade out as soon as they are passed."
    );
  }

  private static void FollowingCameraUsesTheChosenZoom()
  {
    LevelEvent camera = EffectLevelFilter.FollowingCamera(Fixture(LevelEventType.CameraSettings, ("zoom", 100f)), 300);
    // The game reads it with (float)cameraSettings["zoom"]; any other boxed type throws.
    Check(camera["zoom"] is float zoom && zoom == 300f, "The camera zoom must be stored as a float percent.");
    Check(
      (float)EffectLevelFilter.FollowingCamera(Fixture(LevelEventType.CameraSettings), 4000)["zoom"] == 1000f,
      "A zoom beyond the slider must be clamped before it reaches the camera."
    );
  }

  private static void CopiesOnlyTracksThatChangeOpacity()
  {
    Check(EffectLevelFilter.ChangesOpacity(Track(40f, false)), "An enabled partial opacity must be normalized.");
    Check(
      !EffectLevelFilter.ChangesOpacity(Track(100f, false)),
      "A full opacity already renders opaque and must not be copied."
    );
    Check(
      !EffectLevelFilter.ChangesOpacity(Track(0f, true)),
      "A disabled opacity does not change the track and must not be copied."
    );
    Check(
      !EffectLevelFilter.ChangesOpacity(Fixture(LevelEventType.MoveTrack)),
      "A track without opacity must not be copied."
    );
  }

  private static void IgnoresTheGamesNoneTag()
  {
    LevelEvent tagged = Fixture(LevelEventType.AddDecoration, ("tag", "NONE"));
    LevelEvent linked = Fixture(LevelEventType.AddDecoration, ("tag", "hit"));
    var source = new LevelData(false)
    {
      levelEvents = new EventsArray<LevelEvent>
      {
        Fixture(LevelEventType.SetConditionalEvents, ("perfectTag", "NONE"), ("lossTag", "None hit")),
      },
      decorations = new DecorationsArray<LevelEvent> { tagged, linked },
    };
    var display = new List<LevelEvent>(source.decorations);
    EffectLevelFilter.FilterEditorDecorations(display, source, RemovedEffects.Decorations);
    Check(
      display.Count == 1 && ReferenceEquals(display[0], linked),
      "The default NONE tag must not keep unrelated decorations."
    );
  }

  private static void FollowChangesAndCycles()
  {
    var start = Fixture(LevelEventType.SetInputEvent, ("inputTag", "root"));
    var source = new LevelData(false)
    {
      levelEvents = new EventsArray<LevelEvent>
      {
        start,
        Fixture(LevelEventType.MoveDecorations, ("eventTag", "root"), ("tag", "A")),
        Fixture(LevelEventType.SetText, ("eventTag", "root    spare"), ("tag", "B C")),
        Fixture(LevelEventType.MoveDecorations, ("eventTag", "root"), ("tag", "D")),
        Fixture(LevelEventType.MoveDecorations, ("eventTag", "C"), ("tag", "E")),
        Fixture(LevelEventType.SetObject, ("eventTag", "E"), ("tag", "root")),
      },
      decorations = new DecorationsArray<LevelEvent>(),
    };
    foreach (string tag in new[] { "A", "B", "C", "D", "E", "a", "other" })
      ((List<LevelEvent>)source.decorations).Add(Fixture(LevelEventType.AddDecoration, ("tag", tag)));
    var display = new List<LevelEvent>(source.decorations);
    EffectLevelFilter.FilterEditorDecorations(display, source, RemovedEffects.Decorations);
    Check(display.Count == 5 && display[4].GetString("tag") == "E", "Follow branches and cycles with ordinal tags");
    start.GetData()["inputTag"] = "other";
    display = new List<LevelEvent>(source.decorations);
    EffectLevelFilter.FilterEditorDecorations(display, source, RemovedEffects.Decorations);
    Check(display.Count == 1 && display[0].GetString("tag") == "other", "Re-read edited events on the next pass");
  }

  private static void FollowReverseReferences()
  {
    const int depth = 512;
    var source = new LevelData(false)
    {
      levelEvents = new EventsArray<LevelEvent>
      {
        Fixture(LevelEventType.SetInputEvent, ("inputTag", "t0")),
        Fixture(LevelEventType.SetText, ("eventTag", "t150 spare"), ("tag", "branch tail")),
        Fixture(LevelEventType.AddObject, ("eventTag", "t150"), ("tag", "sibling")),
        Fixture(LevelEventType.MoveDecorations, ("eventTag", "tail"), ("tag", "t0")),
        Fixture(LevelEventType.MoveDecorations, ("eventTag", "unreachable"), ("tag", "unrelated")),
      },
      decorations = new DecorationsArray<LevelEvent>(),
    };
    for (int i = depth; i > 0; i--)
      ((List<LevelEvent>)source.levelEvents).Add(
        Fixture(LevelEventType.MoveDecorations, ("eventTag", "t" + (i - 1)), ("tag", "t" + i))
      );
    var display = new List<LevelEvent>();
    foreach (string tag in new[] { "branch", "tail", "sibling", "t512", "t513", "unrelated", "spare", "T512" })
      display.Add(Fixture(LevelEventType.AddDecoration, ("tag", tag)));
    EffectLevelFilter.FilterEditorDecorations(display, source, RemovedEffects.Decorations);
    Check(
      display.Count == 4 && display[3].GetString("tag") == "t512",
      "Follow out-of-order targets through branches and cycles without adding sibling triggers"
    );
  }

  // A small independent fixed-point calculation covers both the ordered path
  // and the graph fallback, with unrelated moves, cycles and repeated tags.
  private static void MixedReferences()
  {
    var random = new System.Random(9331);
    const int count = 24;
    for (int sample = 0; sample < 128; sample++)
    {
      var events = new EventsArray<LevelEvent> { Fixture(LevelEventType.SetInputEvent, ("inputTag", "t0  t1")) };
      var edges = new List<(int Triggers, int Targets)>();
      var source = new LevelData(false) { levelEvents = events, decorations = new DecorationsArray<LevelEvent>() };
      for (int i = 0; i < sample % 65; i++)
      {
        int a = random.Next(count),
          b = i % 3 == 0 ? random.Next(count) : a;
        int c = random.Next(count),
          d = i % 5 == 0 ? random.Next(count) : c;
        string from = a == b ? $"t{a}" : $" t{a}  t{b} ";
        string to = c == d ? $"t{c}" : $"t{c} t{d} t{c}";
        ((List<LevelEvent>)events).Add(Fixture(LevelEventType.MoveDecorations, ("eventTag", from), ("tag", to)));
        edges.Add(((1 << a) | (1 << b), (1 << c) | (1 << d)));
      }
      int expected = 3,
        previous;
      do
      {
        previous = expected;
        foreach (var edge in edges)
          if ((edge.Triggers & expected) != 0)
            expected |= edge.Targets;
      } while (expected != previous);

      var display = new List<LevelEvent>();
      for (int i = 0; i < count; i++)
        display.Add(Fixture(LevelEventType.AddDecoration, ("tag", "t" + i)));
      EffectLevelFilter.FilterEditorDecorations(display, source, RemovedEffects.Decorations);
      int kept = 0;
      foreach (var item in display)
        kept |= 1 << int.Parse(item.GetString("tag").Substring(1));
      Check(kept == expected, $"preserve exactly the reachable decorations for mixed graph {sample}");
    }
  }

  private static void FilterLargeDecorationSet(bool unique)
  {
    const int count = 8192;
    var source = new LevelData(false)
    {
      levelEvents = new EventsArray<LevelEvent>
      {
        Fixture(LevelEventType.SetConditionalEvents, ("perfectTag", "hit")),
        Fixture(LevelEventType.MoveDecorations, ("eventTag", "hit"), ("tag", "reaction")),
        Fixture(LevelEventType.MoveDecorations, ("eventTag", "reaction"), ("tag", "feedback")),
      },
      decorations = new DecorationsArray<LevelEvent>
      {
        Fixture(LevelEventType.AddDecoration, ("tag", "spike"), ("hitbox", HitboxType.Kill)),
      },
    };
    var moves = new List<LevelEvent>(count);
    var display = new List<LevelEvent>(count);
    for (int i = 0; i < count; i++)
    {
      string tags = (i % 4) switch
      {
        0 => "glow hit",
        1 => "glow hitbox spike",
        2 => "  feedback  fx  ",
        _ => "hitbox spiked",
      };
      string eventTag = unique ? "pulse" + i : "pulse cycle";
      var move = Fixture(LevelEventType.MoveDecorations, ("eventTag", eventTag), ("tag", tags));
      moves.Add(move);
      source.levelEvents.Add(move);
    }
    void Filter()
    {
      display.Clear();
      display.AddRange(moves);
      EffectLevelFilter.FilterEditorDecorations(display, source, RemovedEffects.Decorations);
    }
    Filter();
    long before = System.GC.GetAllocatedBytesForCurrentThread();
    Filter();
    long allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;
    if (System.Environment.GetEnvironmentVariable("ELEMENT_BENCHMARK") == "1")
    {
      var timer = new System.Diagnostics.Stopwatch();
      var times = new double[11];
      for (int i = 0; i < times.Length; i++)
      {
        timer.Restart();
        Filter();
        timer.Stop();
        times[i] = timer.Elapsed.TotalMilliseconds;
      }
      System.Array.Sort(times);
      System.Console.WriteLine(
        $"Decoration filter: {count} events, unique={unique}, {allocated} bytes, median {times[5]:F3} ms"
      );
    }
    // These chains resolve in order. The thousands of unreachable triggers
    // do not need to be indexed even when every one has a distinct name.
    Check(allocated < 65536, $"Decoration tag index grew to {allocated} B");
    Check(display.Count == count / 4 * 3, "Keep hitboxes and all reachable gameplay tags");
    for (int i = 0; i < display.Count; i++)
      Check(ReferenceEquals(display[i], moves[i + i / 3]), "Multi-tag filtering keeps source order and whole tokens");
  }

  private static LevelEvent Track(float opacity, bool disabled)
  {
    LevelEvent track = Fixture(LevelEventType.MoveTrack, ("opacity", opacity));
    track.disabled = new Dictionary<string, bool> { ["opacity"] = disabled };
    return track;
  }

  private static LevelEvent Fixture(LevelEventType type, params (string Key, object Value)[] properties)
  {
    var result = (LevelEvent)RuntimeHelpers.GetUninitializedObject(typeof(LevelEvent));
    result.eventType = type;
    var data = new Dictionary<string, object>();
    foreach (var (key, value) in properties)
      data.Add(key, value);
    typeof(LevelEvent)
      .GetField("data", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
      .SetValue(result, data);
    return result;
  }
}
