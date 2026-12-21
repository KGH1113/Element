using ElementUI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Layers;

/// <summary>
/// One row of the Elements list: a key or a stat-kind box as it looks now.
/// The list keeps a row for as long as its box keeps its id, so a row that
/// moves in the order is the same row, not a new one. Only the list sets these.
/// </summary>
internal sealed class KeyViewerLayerRowViewModel : ViewModel
{
  public KeyViewerLayerRowViewModel(string key, bool stat)
  {
    Key = key;
    Stat = stat;
  }

  /// <summary>"k:" or "s:" and the box's id.</summary>
  public readonly string Key;

  /// <summary>Whether it is in the viewer's stats (stats, graphs, images, knobs) rather than its keys.</summary>
  public readonly bool Stat;

  /// <summary>Where the box is in its list of the viewer now; the list's order is the drawing order, back to front.</summary>
  public int Index;

  public KeyViewerLayerKind Kind;

  /// <summary>Its layer name, else its label or binding.</summary>
  public string Name = "";

  /// <summary>A key's label as small as the swatch holds it.</summary>
  public string Tile = "";

  /// <summary>A key's idle look: its box on the swatch, and its letters.</summary>
  public UiColor TileFill,
    TileInk;

  public bool Selected;

  /// <summary>Hidden from the viewer while kept in the editor.</summary>
  public bool Hidden;

  /// <summary>A carried row would land just above (or, below the last of its kind, just under) this one.</summary>
  public bool InsertAbove,
    InsertBelow;

  // What the name was worked out from: strings are only read again when another one was set.
  internal string SourceLayer,
    SourceText,
    SourceBinding;

  // The refresh that last saw its box.
  internal int Pass;
}
