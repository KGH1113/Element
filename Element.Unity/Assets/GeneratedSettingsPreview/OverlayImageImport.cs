using System.Collections.Generic;

namespace Element.Application.Images
{

/// <summary>What adding image files did: the names they have in the folder, and what was turned away.</summary>
internal sealed class OverlayImageImport
{
  public readonly List<string> Added = new();

  // File names that are no PNG or JPEG picture.
  public readonly List<string> Unreadable = new();

  // File names of pictures too large to draw.
  public readonly List<string> TooLarge = new();

  // File names that could not be copied into the folder.
  public readonly List<string> Failed = new();

  public bool Cancelled;
}

}
