namespace Element.Domain.KeyViewer;

/// <summary>The numbers a stat's graph is drawn from, oldest first, and the two it scales and dashes by.</summary>
internal interface IKeyViewerGraphSamples
{
  int Count { get; }

  float this[int index] { get; }

  /// <summary>The graph's top; never below 1.</summary>
  float Max { get; }

  /// <summary>Where the dashed average line lies.</summary>
  float Average { get; }
}
