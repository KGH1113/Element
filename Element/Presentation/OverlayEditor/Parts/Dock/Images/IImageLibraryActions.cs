namespace Element.Presentation.OverlayEditor.Parts.Dock.Images;

/// <summary>What the image list asks of the editor that shows it.</summary>
internal interface IImageLibraryActions
{
  /// <summary>A picture clicked: the picked image becomes it.</summary>
  void PickImage(string name);

  /// <summary>The add tile: the system's file dialog, then the first file added is picked.</summary>
  void AddImageFiles();

  /// <summary>The folder tile: the Images folder opens, for files put there by hand.</summary>
  void OpenImagesFolder();
}
