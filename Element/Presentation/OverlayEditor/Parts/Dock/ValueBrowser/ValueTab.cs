namespace Element.Presentation.OverlayEditor.Parts.Dock.ValueBrowser;

/// <summary>Where a value in the dock comes from: one entry each in the values' sidebar.</summary>
internal enum ValueTab
{
  /// <summary>What the game reads, and what mods add: it changes by itself.</summary>
  Game,

  /// <summary>Functions: values go in, one new value comes out.</summary>
  Functions,
}
