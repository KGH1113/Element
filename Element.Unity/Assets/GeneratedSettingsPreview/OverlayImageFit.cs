namespace Element.Configuration.Overlay
{

// How an image sits in the box of the shape it fills.
public enum OverlayImageFit
{
  /// <summary>All of it shows, as large as fits; the rest of the box stays clear.</summary>
  Fit,

  /// <summary>It covers the whole box, as small as that allows; what reaches past the box is cut off.</summary>
  Fill,

  /// <summary>It takes the box's width and height, whatever its own shape.</summary>
  Stretch,
}

}
