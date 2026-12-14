namespace Element.Configuration.KeyViewer;

/// <summary>What a key viewer's stat box counts.</summary>
public enum KeyViewerStatKind
{
  /// <summary>Keys pressed in the last second.</summary>
  Kps,

  /// <summary>The average of the keys pressed per second this play.</summary>
  KpsAverage,

  /// <summary>The most keys pressed in one second this play.</summary>
  KpsMax,

  /// <summary>Every key press counted together.</summary>
  Total,
}
