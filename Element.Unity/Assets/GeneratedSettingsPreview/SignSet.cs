namespace Element.Presentation.OverlayEditor.Parts.Dock
{

// Which signs a comparison can have, by what it compares.
internal enum SignSet : byte
{
  /// <summary>Numbers: &lt; ≤ = ≠ ≥ &gt;.</summary>
  Numbers,

  /// <summary>Words: = ≠ and "contains".</summary>
  Words,

  /// <summary>Colors, images, true or false, points, fonts: = and ≠.</summary>
  Equal,
}

}
