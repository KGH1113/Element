using System;
using System.Collections.Generic;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// What the player picked on the key viewer's canvas, by place in the tab:
/// keys (<see cref="Configuration.KeyViewer.KeyViewerTab.Keys"/>), stats
/// (<see cref="Configuration.KeyViewer.KeyViewerTab.Stats"/>), both, or
/// nothing, which shows the whole viewer's rows.
/// </summary>
internal sealed class KeyViewerColumnSelection
{
  public static readonly KeyViewerColumnSelection None = new(Array.Empty<int>(), Array.Empty<int>());

  public KeyViewerColumnSelection(IReadOnlyList<int> keys, IReadOnlyList<int> stats)
  {
    Keys = keys ?? Array.Empty<int>();
    Stats = stats ?? Array.Empty<int>();
  }

  public IReadOnlyList<int> Keys { get; }

  public IReadOnlyList<int> Stats { get; }

  public bool IsEmpty => Keys.Count == 0 && Stats.Count == 0;

  public static KeyViewerColumnSelection OfKeys(params int[] keys) => new(keys, Array.Empty<int>());

  public static KeyViewerColumnSelection OfStats(params int[] stats) => new(Array.Empty<int>(), stats);
}
