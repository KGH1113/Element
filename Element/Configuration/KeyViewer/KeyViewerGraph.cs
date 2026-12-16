using System;
using UnityEngine;

namespace Element.Configuration.KeyViewer;

/// <summary>
/// A graph a stat box can draw behind its text: what the stat counted over the
/// last moments as a line or as bars. It follows the stat's own kind. Off by
/// default, so a stat saved without one looks as it always did.
/// </summary>
[Serializable]
[CopiedInPlace]
public sealed class KeyViewerGraph
{
  public const float MinSpeed = 500;
  public const float MaxSpeed = 5000;
  public const float DefaultSpeed = 1000;

  public static readonly Color DefaultColor = new(134 / 255f, 239 / 255f, 172 / 255f, 1f);

  public bool Enabled;

  /// <summary>Bars instead of a line.</summary>
  public bool Bars;

  /// <summary>The dashed line across a line graph at the average.</summary>
  public bool ShowAverage = true;

  /// <summary>
  /// How much the graph remembers, in milliseconds (500 to 5000): it shows one sample
  /// for every 100 of them, taken every 50 ms, as ElementNote's graph does.
  /// </summary>
  public float Speed = DefaultSpeed;

  public Color Color = DefaultColor;

  /// <summary>A speed the graph can draw: a missing or broken one is the default, the rest is rounded into range.</summary>
  public static float NormalizeSpeed(float speed) =>
    float.IsNaN(speed) || float.IsInfinity(speed) || speed <= 0
      ? DefaultSpeed
      : Mathf.Clamp(Mathf.Floor(speed + .5f), MinSpeed, MaxSpeed);

  public KeyViewerGraph Clone() => (KeyViewerGraph)MemberwiseClone();

  public bool SameAs(KeyViewerGraph other) =>
    other != null
    && Enabled == other.Enabled
    && Bars == other.Bars
    && ShowAverage == other.ShowAverage
    && Speed == other.Speed
    && KeyViewerCopy.Same(Color, other.Color);
}
