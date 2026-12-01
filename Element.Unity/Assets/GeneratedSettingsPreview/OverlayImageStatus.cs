namespace Element.Presentation.Overlay.Images
{

// Where an image stands.
internal enum OverlayImageStatus
{
  /// <summary>Not asked for yet, or being read.</summary>
  Loading,

  /// <summary>Ready to draw.</summary>
  Ready,

  /// <summary>The Images folder has no file of that name.</summary>
  Missing,

  /// <summary>The file is no picture this mod can read.</summary>
  Unreadable,

  /// <summary>The picture is too large to draw.</summary>
  TooLarge,
}

}
