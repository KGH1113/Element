namespace Element.Configuration.Effects;

/// <summary>One removable effect and the group it is listed under; its words are in the locale files, by its flag.</summary>
public sealed class EffectDefinition
{
  public RemovedEffects Flag { get; }
  public EffectGroup Group { get; }

  internal EffectDefinition(RemovedEffects flag, EffectGroup group)
  {
    Flag = flag;
    Group = group;
  }
}
