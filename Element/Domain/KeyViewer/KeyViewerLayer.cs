namespace Element.Domain.KeyViewer;

/// <summary>One box in the drawing order. A ghost always shares its owner's layer.</summary>
internal readonly struct KeyViewerLayer
{
  public readonly bool Stat;
  public readonly int Index;

  public KeyViewerLayer(bool stat, int index)
  {
    Stat = stat;
    Index = index;
  }
}
