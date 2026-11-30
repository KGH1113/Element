using System;
using System.Collections.Generic;
using Element.Application.Images;
using Element.Presentation.Overlay.Images;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Images;

/// <summary>
/// An image's input method: every picture of the Images folder as a tile
/// (its transparent parts on a checkerboard), the picked one ringed, then
/// a tile that adds files and one that opens the folder. A picked image the
/// folder doesn't have leads, hollow, under its name.
/// </summary>
internal sealed class ImageLibraryViewModel : ViewModel
{
  private readonly OverlayImages _images;
  private readonly IImageLibraryActions _actions;
  private readonly Action<string> _pick;
  private int _libraryRevision = -1;

  public ImageLibraryViewModel(OverlayImages images, IImageLibraryActions actions)
  {
    _images = images;
    _actions = actions;
    _pick = name => _actions.PickImage(name);
    CanPickFiles = images?.Library?.CanPickFiles ?? false;
    Add = Command(() => _actions.AddImageFiles());
    Folder = Command(() => _actions.OpenImagesFolder());
  }

  /// <summary>The folder's pictures, by name.</summary>
  public ImageTileViewModel[] Tiles = Array.Empty<ImageTileViewModel>();

  /// <summary>The system has a file dialog: the add tile opens it. Without one it opens the folder, and the folder tile steps out.</summary>
  public readonly bool CanPickFiles;

  /// <summary>The picked image's name when the folder doesn't have it; empty otherwise.</summary>
  public readonly State<string> Missing = new("");

  public Command Add { get; }

  public Command Folder { get; }

  /// <summary>The list as it is now, <paramref name="picked"/> ringed. The folder is read again each time the list opens.</summary>
  public void Show(string picked, bool opening)
  {
    IOverlayImageLibrary library = _images?.Library;
    if (library == null)
      return;
    if (opening)
      library.Refresh();
    if (library.Revision != _libraryRevision)
    {
      _libraryRevision = library.Revision;
      Rebuild(library.Names);
    }
    bool found = string.IsNullOrEmpty(picked);
    foreach (ImageTileViewModel tile in Tiles)
    {
      bool on = string.Equals(tile.Name, picked, StringComparison.OrdinalIgnoreCase);
      found |= on;
      tile.Picked.Value = on;
      tile.Thumbnail.Value = _images.Get(tile.Name)?.Thumbnail;
    }
    Missing.Value = found ? "" : System.IO.Path.GetFileNameWithoutExtension(picked);
  }

  // A tile keeps its view model while its file stays.
  private void Rebuild(IReadOnlyList<string> names)
  {
    ImageTileViewModel[] previous = Tiles;
    ImageTileViewModel[] next = new ImageTileViewModel[names.Count];
    for (int i = 0; i < next.Length; i++)
    {
      string name = names[i];
      ImageTileViewModel tile = Array.Find(previous, item => item.Name == name);
      next[i] = tile ?? Own(new ImageTileViewModel(name, _pick));
    }
    Tiles = next;
  }
}
