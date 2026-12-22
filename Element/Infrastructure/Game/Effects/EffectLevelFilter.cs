using System;
using System.Collections.Generic;
using System.Reflection;
using ADOFAI;
using Element.Configuration.Effects;

namespace Element.Infrastructure.Game.Effects;

/// <summary>Produces render input without changing the editor's serializable level data.</summary>
internal static class EffectLevelFilter
{
  private static readonly MethodInfo MemberwiseCopy = typeof(object).GetMethod(
    "MemberwiseClone",
    BindingFlags.Instance | BindingFlags.NonPublic
  );
  private static readonly char[] TagSeparator = { ' ' };

  // The game ignores these "no tag" values (RDUtils.IsNoneConditionalTag) and stores
  // "NONE" by default. Korean and capitalized spellings appear in saved levels too.
  private static readonly HashSet<string> NoneTags = new(StringComparer.OrdinalIgnoreCase)
  {
    "NONE",
    "无",
    "無",
    "AUCUN",
    "ŽÁDNÝ",
    "NICHTS",
    "없음",
  };

  private static readonly string[] ColorProperties =
  {
    "trackColor",
    "secondaryTrackColor",
    "trackColorType",
    "trackColorAnimDuration",
    "trackColorPulse",
    "trackPulseLength",
    "trackStyle",
    "trackTexture",
    "trackTextureScale",
    "trackGlowIntensity",
    "trackShadowColor",
  };

  private static readonly string[] AnimationProperties =
  {
    "trackAnimation",
    "beatsAhead",
    "trackDisappearAnimation",
    "beatsBehind",
  };

  public static LevelData Create(
    LevelData source,
    RemovedEffects effects,
    int cameraZoom,
    List<LevelEvent> events = null
  )
  {
    if (source == null || effects == RemovedEffects.None)
      return source;

    // A shallow copy preserves all game-version-specific metadata. Only collections
    // and settings that this filter writes are copied below; event originals stay intact.
    var result = (LevelData)MemberwiseCopy.Invoke(source, null);
    result.trackSettings = source.trackSettings.Copy();
    if (Has(effects, RemovedEffects.TrackColors))
      CopyProperties(
        new LevelEvent(0, LevelEventType.TrackSettings, GCS.settingsInfo["TrackSettings"]),
        result.trackSettings,
        ColorProperties
      );
    if (Has(effects, RemovedEffects.TrackAnimations))
      FixAnimations(result.trackSettings);

    // Without its moves, a camera pinned to a tile or a fixed spot would never
    // follow the planets. Start from the game's default camera, as Enhanced
    // Effect Remover does, at the player's zoom. The game reads this setting
    // when it builds the first tile, inside ApplyEventsToFloors.
    if (Has(effects, RemovedEffects.CameraMotion))
      result.cameraSettings = FollowingCamera(
        new LevelEvent(0, LevelEventType.CameraSettings, GCS.settingsInfo["CameraSettings"]),
        cameraZoom
      );

    if (Has(effects, RemovedEffects.Backgrounds))
    {
      result.backgroundSettings = source.backgroundSettings.Copy();
      result.backgroundSettings["bgImage"] = "";
      result.backgroundSettings["backgroundColor"] = "101010ff";
      result.backgroundSettings["showDefaultBGIfNoImage"] = false;
      result.backgroundSettings["showDefaultBGTile"] = false;
      result.backgroundSettings["defaultBGShapeType"] = BGShapeType.Disabled;
      if (result.backgroundSettings.ContainsKey("customBGPrefab"))
        result.backgroundSettings["customBGPrefab"] = "";
      result.miscSettings = source.miscSettings.Copy();
      result.miscSettings["bgVideo"] = "";
    }

    List<LevelEvent> sourceEvents = events ?? source.levelEvents;
    KeptDecorations kept = KeptDecorations.For(effects, sourceEvents, source.decorations);
    result.levelEvents = new EventsArray<LevelEvent> { Capacity = sourceEvents.Count };
    foreach (LevelEvent item in sourceEvents)
    {
      if (ShouldRemove(item, effects, kept))
        continue;
      result.levelEvents.Add(Transform(item, result.trackSettings, effects));
    }
    // DecorationsArray.Add flags the editor's decoration list for a full refresh,
    // which costs O(decorations²). This copy is render input only, so add through
    // List<T> and leave the editor list alone.
    result.decorations = new DecorationsArray<LevelEvent> { Capacity = source.decorations.Count };
    List<LevelEvent> decorations = result.decorations;
    foreach (LevelEvent item in source.decorations)
      if (!ShouldRemove(item, effects, kept))
        decorations.Add(item);
    return result;
  }

  internal static void FilterEditorDecorations(List<LevelEvent> items, LevelData source, RemovedEffects effects)
  {
    if (items == null || source?.levelEvents == null || (effects & (DecorationEffects | RemovedEffects.Particles)) == 0)
      return;
    KeptDecorations kept = KeptDecorations.For(effects, source.levelEvents, source.decorations);
    items.RemoveAll(item => ShouldRemove(item, effects, kept));
  }

  /// <summary>Sets the zoom on a default camera. The game unboxes "zoom" as a float.</summary>
  internal static LevelEvent FollowingCamera(LevelEvent defaults, int zoom)
  {
    defaults["zoom"] = (float)EffectPreset.ClampCameraZoom(zoom);
    return defaults;
  }

  public static bool RemovesEvent(LevelEventType type, RemovedEffects effects)
  {
    RemovedEffects required = type switch
    {
      LevelEventType.MoveCamera => RemovedEffects.CameraMotion,
      LevelEventType.Flash => RemovedEffects.ScreenFlash,
      LevelEventType.ShakeScreen => RemovedEffects.ScreenShake,
      LevelEventType.SetFilter
      or LevelEventType.HallOfMirrors
      or LevelEventType.Bloom
      or LevelEventType.ScreenTile
      or LevelEventType.ScreenScroll => RemovedEffects.Filters,
      LevelEventType.SetFilterAdvanced => RemovedEffects.AdvancedFilters,
      LevelEventType.CustomBackground => RemovedEffects.Backgrounds,
      LevelEventType.AddParticle or LevelEventType.SetParticle or LevelEventType.EmitParticle =>
        RemovedEffects.Particles,
      LevelEventType.AnimateTrack => RemovedEffects.TrackAnimations,
      LevelEventType.MoveTrack => RemovedEffects.TrackMovement,
      LevelEventType.PositionTrack => RemovedEffects.TrackPosition,
      LevelEventType.ColorTrack or LevelEventType.RecolorTrack => RemovedEffects.TrackColors,
      LevelEventType.SetPlanetRotation => RemovedEffects.PlanetOrbit,
      LevelEventType.ScalePlanets => RemovedEffects.PlanetScale,
      LevelEventType.ScaleRadius => RemovedEffects.PlanetRadius,
      LevelEventType.SetHitsound or LevelEventType.PlaySound => RemovedEffects.HitSounds,
      LevelEventType.SetHoldSound => RemovedEffects.HoldSounds,
      LevelEventType.Hide => RemovedEffects.HideIcons,
      LevelEventType.RepeatEvents => RemovedEffects.RepeatEvents,
      LevelEventType.SetFrameRate => RemovedEffects.FrameRate,
      LevelEventType.Checkpoint => RemovedEffects.Checkpoints,
      _ => RemovedEffects.None,
    };
    return required != RemovedEffects.None && Has(effects, required);
  }

  private static bool ShouldRemove(LevelEvent item, RemovedEffects effects, KeptDecorations kept)
  {
    if (RemovesEvent(item.eventType, effects))
      return true;
    if (kept == null || !IsDecorationEvent(item.eventType))
      return false;
    // Decorations that gameplay conditions or input events drive stay under every option.
    if (kept.Matches(item, "tag", kept.GameplayTags) || kept.Matches(item, "eventTag", kept.GameplayTags))
      return false;
    // A hitbox kills the planet or fires events, so only its own option removes it.
    if (IsHitboxDecoration(item))
      return Has(effects, RemovedEffects.HitboxDecorations);
    if (!Has(effects, RemovedEffects.Decorations))
      return false;
    // Keep the moves of kept hitbox decorations: where a hitbox is decides where the planet dies.
    return kept.HitboxTags == null || !kept.Matches(item, "tag", kept.HitboxTags);
  }

  /// <summary>
  /// What the decoration options keep: decorations tied to gameplay conditions and,
  /// while hitbox decorations stay, the tags their moves target.
  /// </summary>
  private sealed class KeptDecorations
  {
    public HashSet<string> GameplayTags;
    public HashSet<string> HitboxTags;
    private Dictionary<string, string[]> _parts;

    // This cache belongs to one filtering pass. Keep its size independent
    // of the number of distinct tag combinations in a large chart.
    public string[] Parts(string value)
    {
      _parts ??= new Dictionary<string, string[]>(StringComparer.Ordinal);
      if (!_parts.TryGetValue(value, out string[] parts))
      {
        parts = value.Split(TagSeparator, StringSplitOptions.RemoveEmptyEntries);
        if (_parts.Count < 1024)
          _parts.Add(value, parts);
      }
      return parts;
    }

    public bool Matches(LevelEvent item, string property, HashSet<string> tags) =>
      tags.Count != 0 && Matches(item.GetString(property), tags);

    public bool Matches(string value, HashSet<string> tags)
    {
      if (string.IsNullOrEmpty(value))
        return false;
      if (value.IndexOf(' ') < 0)
        return tags.Contains(value);
      foreach (string part in Parts(value))
        if (tags.Contains(part))
          return true;
      return false;
    }

    public void Follow(string targets, HashSet<string> tags, Queue<string> pending = null)
    {
      if (targets.IndexOf(' ') < 0)
      {
        if (tags.Add(targets))
          pending?.Enqueue(targets);
        return;
      }
      foreach (string target in Parts(targets))
        if (tags.Add(target))
          pending?.Enqueue(target);
    }

    public static KeptDecorations For(
      RemovedEffects effects,
      IEnumerable<LevelEvent> events,
      IEnumerable<LevelEvent> decorations
    )
    {
      if ((effects & DecorationEffects) == 0)
        return null;
      var kept = new KeptDecorations
      {
        HitboxTags =
          Has(effects, RemovedEffects.Decorations) && !Has(effects, RemovedEffects.HitboxDecorations)
            ? HitboxDecorationTags(decorations)
            : null,
      };
      kept.GameplayTags = GameplayDecorationTags(events, kept);
      return kept;
    }
  }

  private const RemovedEffects DecorationEffects = RemovedEffects.Decorations | RemovedEffects.HitboxDecorations;

  /// <summary>True for a decoration whose hitbox kills the planet or fires events.</summary>
  internal static bool IsHitboxDecoration(LevelEvent item)
  {
    if (!item.GetData().TryGetValue("hitbox", out object value))
      return false;
    return value switch
    {
      HitboxType hitbox => hitbox != HitboxType.None,
      string name => Enum.TryParse(name, true, out HitboxType parsed) && parsed != HitboxType.None,
      _ => false,
    };
  }

  private static HashSet<string> HitboxDecorationTags(IEnumerable<LevelEvent> decorations)
  {
    var tags = new HashSet<string>(StringComparer.Ordinal);
    if (decorations == null)
      return tags;
    foreach (LevelEvent item in decorations)
      if (IsHitboxDecoration(item) && item.ContainsKey("tag"))
        AddTags(item.GetString("tag"), tags);
    return tags;
  }

  private static LevelEvent Transform(LevelEvent item, LevelEvent trackSettings, RemovedEffects effects)
  {
    bool opacity =
      Has(effects, RemovedEffects.TrackOpacity)
      && (item.eventType == LevelEventType.MoveTrack || item.eventType == LevelEventType.PositionTrack)
      && ChangesOpacity(item);
    bool legacy =
      item.eventType == LevelEventType.ChangeTrack
      && Has(effects, RemovedEffects.TrackAnimations | RemovedEffects.TrackColors);
    if (!opacity && !legacy)
      return item;
    LevelEvent result = item.Copy();
    if (opacity)
    {
      result["opacity"] = 100f;
      result.disabled["opacity"] = false;
    }
    if (legacy)
    {
      if (Has(effects, RemovedEffects.TrackColors))
        CopyProperties(trackSettings, result, ColorProperties);
      if (Has(effects, RemovedEffects.TrackAnimations))
        CopyProperties(trackSettings, result, AnimationProperties);
    }
    return result;
  }

  // Copy only events that would change opacity. A disabled or 100% opacity
  // already renders fully opaque, and copying every MoveTrack of a large level
  // on each load produced hundreds of MB of garbage.
  internal static bool ChangesOpacity(LevelEvent item)
  {
    if (!item.ContainsKey("opacity"))
      return false;
    if (item.disabled != null && item.disabled.TryGetValue("opacity", out bool disabled) && disabled)
      return false;
    return !item.TryGet("opacity", out float value) || value != 100f;
  }

  /// <summary>
  /// One tile animation for the whole map, as Enhanced Effect Remover plays it:
  /// the map's opening appearance shows tiles 8 beats ahead, and a passed tile
  /// fades out at once. Mid-map changes (AnimateTrack, ChangeTrack) are dropped.
  /// </summary>
  internal static void FixAnimations(LevelEvent settings)
  {
    settings["beatsAhead"] = 8f;
    settings["trackDisappearAnimation"] = TrackAnimationType2.Fade;
    settings["beatsBehind"] = 0f;
  }

  private static void CopyProperties(LevelEvent source, LevelEvent destination, string[] names)
  {
    foreach (string name in names)
      if (source.ContainsKey(name))
        destination[name] = source[name];
  }

  private static HashSet<string> GameplayDecorationTags(IEnumerable<LevelEvent> events, KeptDecorations kept)
  {
    var tags = new HashSet<string>(StringComparer.Ordinal);
    foreach (LevelEvent item in events)
    {
      if (item.eventType != LevelEventType.SetConditionalEvents && item.eventType != LevelEventType.SetInputEvent)
        continue;
      foreach (KeyValuePair<string, object> property in item.GetData())
        if (property.Key.EndsWith("Tag", StringComparison.OrdinalIgnoreCase) && property.Value is string value)
          AddTags(value, tags);
    }
    if (tags.Count == 0 || FollowInOrder(events, kept, tags))
      return tags;

    // Store a single target directly. Repeated moves commonly name exactly
    // the same pair of tags, regardless of how many tiles a level has.
    var references = new Dictionary<string, (string First, HashSet<string> More)>(StringComparer.Ordinal);
    void Link(string trigger, string targets)
    {
      if (!references.TryGetValue(trigger, out var links))
        references.Add(trigger, (targets, null));
      else if (links.First != targets)
      {
        if (links.More == null)
        {
          links.More = new HashSet<string>(StringComparer.Ordinal);
          references[trigger] = links;
        }
        links.More.Add(targets);
      }
    }
    foreach (LevelEvent item in events)
    {
      if (!IsDecorationEvent(item.eventType))
        continue;
      string triggers = item.GetString("eventTag");
      if (string.IsNullOrWhiteSpace(triggers))
        continue;
      string targets = item.GetString("tag");
      if (string.IsNullOrWhiteSpace(targets))
        continue;
      if (triggers.IndexOf(' ') < 0)
        Link(triggers, targets);
      else
        foreach (string trigger in kept.Parts(triggers))
          Link(trigger, targets);
    }
    // Split targets only when reachable. Visiting each tag once also bounds
    // work for loops and long chains of conditional decoration events.
    var pending = new Queue<string>(tags);
    while (pending.Count > 0)
      if (references.TryGetValue(pending.Dequeue(), out var links))
      {
        kept.Follow(links.First, tags, pending);
        if (links.More != null)
          foreach (string more in links.More)
            kept.Follow(more, tags, pending);
      }
    return tags;
  }

  // When all reachable events occur in dependency order, skip indexing
  // unrelated moves. A new tag after a missed trigger could make an earlier
  // event reachable. Fall back to the full graph once, never rescan per tag.
  private static bool FollowInOrder(IEnumerable<LevelEvent> events, KeptDecorations kept, HashSet<string> tags)
  {
    string skipped = null;
    foreach (LevelEvent item in events)
    {
      if (!IsDecorationEvent(item.eventType))
        continue;
      string triggers = item.GetString("eventTag");
      // Repeated triggers stay unreachable until the set grows. From
      // that point on we switch to the graph and no longer use this hint.
      if (triggers == skipped || string.IsNullOrWhiteSpace(triggers))
        continue;
      if (!kept.Matches(triggers, tags))
      {
        skipped = triggers;
        continue;
      }
      string targets = item.GetString("tag");
      if (string.IsNullOrWhiteSpace(targets))
        continue;
      int before = tags.Count;
      kept.Follow(targets, tags);
      if (skipped != null && before != tags.Count)
        return false;
    }
    return true;
  }

  private static void AddTags(string value, HashSet<string> tags)
  {
    if (string.IsNullOrWhiteSpace(value))
      return;
    if (value.IndexOf(' ') < 0)
    {
      if (!NoneTags.Contains(value))
        tags.Add(value);
      return;
    }
    foreach (string part in value.Split(TagSeparator, StringSplitOptions.RemoveEmptyEntries))
      if (!NoneTags.Contains(part))
        tags.Add(part);
  }

  private static bool IsDecorationEvent(LevelEventType type) =>
    type
      is LevelEventType.DecorationSettings
        or LevelEventType.AddDecoration
        or LevelEventType.AddText
        or LevelEventType.SetText
        or LevelEventType.MoveDecorations
        or LevelEventType.AddObject
        or LevelEventType.SetObject
        or LevelEventType.SetDefaultText;

  private static bool Has(RemovedEffects value, RemovedEffects flag) => (value & flag) != 0;
}
