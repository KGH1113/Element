using Element.Configuration.Overlay;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Images
{

/// <summary>What an image's input method asks of the editor that shows it.</summary>
internal interface IImageLibraryActions
{
  /// <summary>A picture clicked: the picked image becomes it.</summary>
  void PickImage(string name);

  /// <summary>Upload: the system's file dialog; the files are copied into the Images folder and the first is picked.</summary>
  void AddImageFiles();

  /// <summary>The folder's line: the Images folder opens, for files put there by hand.</summary>
  void OpenImagesFolder();

  /// <summary>One of the fit keys: the image sits so in its box.</summary>
  void PickFit(OverlayImageFit fit);
}

}
