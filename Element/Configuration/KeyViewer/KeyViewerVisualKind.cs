namespace Element.Configuration.KeyViewer;

/// <summary>Content that shares the position, layer, box and image controls of a statistic. Saved by name: append, never reorder.</summary>
public enum KeyViewerVisualKind
{
  Statistic,
  Image,
  Knob,

  /// <summary>A box that draws what its metric counted lately (<see cref="KeyViewerGraph"/>); its text is left out.</summary>
  Graph,
}
