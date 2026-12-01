using System;
using System.Collections.Generic;
using Element.Application.Images;
using Element.Configuration.Overlay;
using Element.Presentation.Overlay.Images;
using Element.Presentation.OverlayEditor.Parts.Property;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Images
{

/// <summary>
/// An image's input method, in two tabs. Image: the Images folder (its line
/// opens it), an upload tile that copies files into it, and every picture
/// in it, the picked one ringed; a picked image the folder doesn't have
/// leads, hollow, under its name. Style: how the picture fits its box, then
/// its style fields (the flips, keeping its ratio, the tint), which open in
/// the dock like any field.
/// </summary>
internal sealed class ImageLibraryViewModel : ViewModel
{
  private readonly OverlayImages _images;
  private readonly IImageLibraryActions _actions;
  private readonly Action<string> _pick;
  private int _libraryRevision = -1;

  /// <param name="fields">The style fields, which the editor fills and opens.</param>
  public ImageLibraryViewModel(OverlayImages images, IImageLibraryActions actions, PropertyButtonViewModel[] fields)
  {
    foreach (PropertyButtonViewModel field in fields ?? Array.Empty<PropertyButtonViewModel>())
      Own(field);
    Fields = fields ?? Array.Empty<PropertyButtonViewModel>();
    _images = images;
    _actions = actions;
    _pick = name => _actions.PickImage(name);
    CanPickFiles = images?.Library?.CanPickFiles ?? false;
    Upload = Command(() => _actions.AddImageFiles());
    Folder = Command(() => _actions.OpenImagesFolder());
    PickFit = Command(() => _actions.PickFit(OverlayImageFit.Fit));
    PickFill = Command(() => _actions.PickFit(OverlayImageFit.Fill));
    PickStretch = Command(() => _actions.PickFit(OverlayImageFit.Stretch));
    ShowImage = Command(() => Tab.Value = ImageTab.Image);
    ShowStyle = Command(() => Tab.Value = ImageTab.Style);
  }

  /// <summary>The tab shown; it stays as it was left while the editor is open.</summary>
  public readonly State<ImageTab> Tab = new(ImageTab.Image);

  /// <summary>The folder's pictures, by name.</summary>
  public ImageTileViewModel[] Tiles = Array.Empty<ImageTileViewModel>();

  /// <summary>The system has a file dialog: the upload tile opens it. Without one it opens the folder.</summary>
  public readonly bool CanPickFiles;

  /// <summary>The picked image's name when the folder doesn't have it; empty otherwise.</summary>
  public readonly State<string> Missing = new("");

  /// <summary>How the image sits in its box.</summary>
  public readonly State<OverlayImageFit> Fit = new(OverlayImageFit.Fit);

  /// <summary>The picture the fit keys draw: the one picked; null while none is ready.</summary>
  public readonly State<Texture> Picture = new(null);

  /// <summary>The style fields: the flips, keeping the ratio, the tint.</summary>
  public readonly PropertyButtonViewModel[] Fields;

  public Command Upload { get; }

  public Command Folder { get; }

  public Command PickFit { get; }

  public Command PickFill { get; }

  public Command PickStretch { get; }

  public Command ShowImage { get; }

  public Command ShowStyle { get; }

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
    Missing.Value = found ? "" : picked;
    Picture.Value = string.IsNullOrEmpty(picked) ? null : _images.Get(picked)?.Thumbnail;
  }

  /// <summary>How the picture sits in its box, as the fill has it now.</summary>
  public void ShowLook(OverlayImageFit fit) => Fit.Value = fit;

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

}
