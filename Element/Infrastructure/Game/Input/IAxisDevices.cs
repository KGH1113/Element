namespace Element.Infrastructure.Game.Input;

/// <summary>
/// The knob-like axes of the controllers that are plugged in, in a fixed order
/// while nothing is plugged or unplugged. <see cref="KeyViewerAxes"/> turns them into rotations.
/// </summary>
internal interface IAxisDevices
{
  /// <summary>Counts up each time the axes listed changed; <see cref="Refresh"/> is what notices.</summary>
  int Version { get; }

  /// <summary>How many axes there are.</summary>
  int Count { get; }

  /// <summary>Looks at what is plugged in; cheap when nothing changed, so it may be asked every frame.</summary>
  void Refresh();

  /// <summary>The axis's saved id, the same on every run for the same kind of device.</summary>
  string Id(int index);

  /// <summary>A short name for the player: the device and its axis.</summary>
  string Label(int index);

  /// <summary>Where the axis is along its travel, 0 to 1.</summary>
  float Position(int index);
}
