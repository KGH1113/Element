using System.Collections.Generic;
using Element.Domain.KeyViewer;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Layers;

/// <summary>A row being carried: the boxes it stands for (every picked box, keys and stats, when it is picked), by their place in the viewer.</summary>
internal sealed class KeyViewerLayerDrag
{
  public KeyViewerLayerDrag(int orderVersion, IReadOnlyList<KeyViewerLayer> layers, string name)
  {
    OrderVersion = orderVersion;
    Layers = layers;
    Name = name;
  }

  /// <summary>The row order these indices belong to at pickup.</summary>
  public int OrderVersion { get; }

  /// <summary>The carried boxes, in the viewer's drawing order, back to front.</summary>
  public IReadOnlyList<KeyViewerLayer> Layers { get; }

  /// <summary>What the row is called, shown beside the pointer.</summary>
  public string Name { get; }
}
