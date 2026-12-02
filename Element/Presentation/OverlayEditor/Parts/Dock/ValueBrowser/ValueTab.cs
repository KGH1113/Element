namespace Element.Presentation.OverlayEditor.Parts.Dock.ValueBrowser;

/// <summary>Where a value in the dock comes from: one tab each.</summary>
internal enum ValueTab
{
  /// <summary>What the game reads, and what mods add: it changes by itself.</summary>
  Game,

  /// <summary>What is written or picked in place: a number, words, a color… It stays as it was written.</summary>
  Fixed,

  /// <summary>Functions: values go in, one new value comes out.</summary>
  Functions,
}
