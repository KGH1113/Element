using System.Collections.Generic;
using Element.Configuration.KeyViewer;

namespace Element.Domain.KeyViewer;

/// <summary>Boxes copied in the key viewer editor, and how many times they were pasted since.</summary>
internal sealed class KeyViewerClipboard
{
  public readonly List<KeyViewerKey> Keys = new();
  public readonly List<KeyViewerStat> Stats = new();

  /// <summary>Each paste lands another 20 pixels down and right.</summary>
  public int Pasted;

  public bool Empty => Keys.Count == 0 && Stats.Count == 0;
}
