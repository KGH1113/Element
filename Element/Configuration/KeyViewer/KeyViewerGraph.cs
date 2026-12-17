using System;
using System.Xml.Serialization;
using UnityEngine;

namespace Element.Configuration.KeyViewer;

/// <summary>
/// What a graph box draws: what its own metric (the box's <see cref="KeyViewerStat.Kind"/>)
/// counted over the last moments, as a line or as bars. A graph is a box of its
/// own (<see cref="KeyViewerVisualKind.Graph"/>), not a switch on a stat; a
/// stat box saved before that carried one, and the migration splits it off.
/// </summary>
[Serializable]
[CopiedInPlace]
public sealed class KeyViewerGraph
{
  public const float MinSpeed = 500;
  public const float MaxSpeed = 5000;
  public const float DefaultSpeed = 1000;

  public static readonly Color DefaultColor = new(134 / 255f, 239 / 255f, 172 / 255f, 1f);

  /// <summary>Whether the line or bars move between samples.</summary>
  public bool Animated = true;

  /// <summary>
  /// Read only: a stat saved before graphs were boxes of their own wrote its switch
  /// here as <c>Enabled</c>. The migration splits such a stat into a stat and a graph box
  /// and clears it; it is never written.
  /// </summary>
  [XmlElement("Enabled")]
  public bool LegacyCombined;

  public bool ShouldSerializeLegacyCombined() => false;

  /// <summary>Bars instead of a line.</summary>
  public bool Bars;

  /// <summary>The dashed line across a line graph at the average.</summary>
  public bool ShowAverage = true;

  /// <summary>
  /// How much the graph remembers, in milliseconds (500 to 5000): it shows one sample
  /// for every 100 of them, taken every 50 ms, as ElementNote's graph does.
  /// </summary>
  public float Speed = DefaultSpeed;

  public KeyViewerColor Color = DefaultColor;

  /// <summary>A speed the graph can draw: a missing or broken one is the default, the rest is rounded into range.</summary>
  public static float NormalizeSpeed(float speed) =>
    float.IsNaN(speed) || float.IsInfinity(speed) || speed <= 0
      ? DefaultSpeed
      : Mathf.Clamp(Mathf.Floor(speed + .5f), MinSpeed, MaxSpeed);

  public KeyViewerGraph Clone() => (KeyViewerGraph)MemberwiseClone();

  public bool SameAs(KeyViewerGraph other) =>
    other != null
    && Animated == other.Animated
    && Bars == other.Bars
    && ShowAverage == other.ShowAverage
    && Speed == other.Speed
    && KeyViewerCopy.Same(Color, other.Color);
}
