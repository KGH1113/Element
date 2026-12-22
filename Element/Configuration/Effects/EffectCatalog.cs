namespace Element.Configuration.Effects;

public static class EffectCatalog
{
  public const RemovedEffects All = (RemovedEffects)((1L << 23) - 1);

  /// <summary>Removals that change how a map plays. No default preset includes them.</summary>
  public const RemovedEffects GameplayEffects = RemovedEffects.HitboxDecorations;
  public const RemovedEffects FilterEffects = RemovedEffects.Filters | RemovedEffects.AdvancedFilters;
  public const RemovedEffects TrackEffects =
    RemovedEffects.TrackAnimations
    | RemovedEffects.TrackMovement
    | RemovedEffects.TrackPosition
    | RemovedEffects.TrackColors
    | RemovedEffects.TrackOpacity;

  public static readonly EffectDefinition[] Entries =
  {
    new(RemovedEffects.CameraMotion, EffectGroup.Screen),
    new(RemovedEffects.ScreenFlash, EffectGroup.Screen),
    new(RemovedEffects.ScreenShake, EffectGroup.Screen),
    new(RemovedEffects.Filters, EffectGroup.Screen),
    new(RemovedEffects.AdvancedFilters, EffectGroup.Screen),
    new(RemovedEffects.Backgrounds, EffectGroup.Scene),
    new(RemovedEffects.Decorations, EffectGroup.Scene),
    new(RemovedEffects.HitboxDecorations, EffectGroup.Scene),
    new(RemovedEffects.Particles, EffectGroup.Scene),
    new(RemovedEffects.TrackAnimations, EffectGroup.Track),
    new(RemovedEffects.TrackMovement, EffectGroup.Track),
    new(RemovedEffects.TrackPosition, EffectGroup.Track),
    new(RemovedEffects.TrackColors, EffectGroup.Track),
    new(RemovedEffects.TrackOpacity, EffectGroup.Track),
    new(RemovedEffects.PlanetOrbit, EffectGroup.Planets),
    new(RemovedEffects.PlanetScale, EffectGroup.Planets),
    new(RemovedEffects.PlanetRadius, EffectGroup.Planets),
    new(RemovedEffects.HitSounds, EffectGroup.Other),
    new(RemovedEffects.HoldSounds, EffectGroup.Other),
    new(RemovedEffects.HideIcons, EffectGroup.Other),
    new(RemovedEffects.RepeatEvents, EffectGroup.Other),
    new(RemovedEffects.FrameRate, EffectGroup.Other),
    new(RemovedEffects.Checkpoints, EffectGroup.Other),
  };

  public static int Count(RemovedEffects effects)
  {
    ulong value = (ulong)(effects & All);
    int count = 0;
    while (value != 0)
    {
      value &= value - 1;
      count++;
    }
    return count;
  }
}
