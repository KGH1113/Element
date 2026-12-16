using System.Collections.Generic;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Layers;

/// <summary>
/// Where a carried row lands: above the first row whose middle is below the
/// pointer, or at the end of its kind. Read from where the rows are drawn, so
/// a scrolled list still lands right. The list keeps it inside the row's own kind.
/// </summary>
internal sealed class KeyViewerLayerDrop : IDropDestination<KeyViewerLayerDrag>
{
  private readonly KeyViewerLayersViewModel _list;
  private readonly IReadOnlyDictionary<string, RectTransform> _rows;
  private readonly Vector3[] _corners = new Vector3[4];

  /// <param name="rows">Each shown row's frame by its key.</param>
  public KeyViewerLayerDrop(KeyViewerLayersViewModel list, IReadOnlyDictionary<string, RectTransform> rows)
  {
    _list = list;
    _rows = rows;
  }

  public DropState Over(KeyViewerLayerDrag value, Vector2 position)
  {
    _list.Over(value, Before(position));
    return DropState.Accepts;
  }

  public void Drop(KeyViewerLayerDrag value, Vector2 position) => _list.Drop(value, Before(position));

  public void Refused(KeyViewerLayerDrag value, Vector2 position) { }

  public void Left() => _list.Leave();

  // The first row, front-most first, whose middle is below the pointer (origin bottom left).
  private int Before(Vector2 position)
  {
    KeyViewerLayerRowViewModel[] rows = _list.Rows;
    for (int i = 0; i < rows.Length; i++)
    {
      if (!_rows.TryGetValue(rows[i].Key, out RectTransform row) || row == null)
        continue;
      row.GetWorldCorners(_corners);
      float middle = (_corners[0].y + _corners[1].y) * .5f;
      if (middle < position.y)
        return i;
    }
    return rows.Length;
  }
}
