using System.Collections.Generic;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Layers;

/// <summary>A row being carried: the boxes it stands for (the picked ones of its kind when it is picked), by their index in the viewer.</summary>
internal sealed class KeyViewerLayerDrag
{
  public KeyViewerLayerDrag(string key, bool stat, IReadOnlyList<int> indices, string name)
  {
    Key = key;
    Stat = stat;
    Indices = indices;
    Name = name;
  }

  /// <summary>The row's key in the list.</summary>
  public string Key { get; }

  /// <summary>Whether it carries stat boxes (stats, graphs, images, knobs) rather than keys: those only reorder among themselves.</summary>
  public bool Stat { get; }

  /// <summary>The carried boxes' indexes, in the viewer's drawing order.</summary>
  public IReadOnlyList<int> Indices { get; }

  /// <summary>What the row is called, shown beside the pointer.</summary>
  public string Name { get; }
}
