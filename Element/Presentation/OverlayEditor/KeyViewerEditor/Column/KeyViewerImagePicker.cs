using System;
using Element.Application.Images;
using Element.Configuration.Overlay;
using Element.Presentation.Overlay.Images;
using Element.Presentation.OverlayEditor.Parts.Dock.Images;
using Element.Presentation.OverlayEditor.Parts.Property;
using ElementUI;
using T = Element.Presentation.Localization.Strings.KeyViewerKeys;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// A key's picture for one state, picked from the Images folder the way a
/// shape picks its fill: the folder's pictures (and Upload) under Image,
/// how the picture fits its key under Style. One list is open at a time.
/// </summary>
internal sealed class KeyViewerImagePicker : IImageLibraryActions, IDisposable
{
  private readonly OverlayImages _images;
  private ImageLibraryViewModel _list;
  private Func<string> _image;
  private Action<string> _pick;
  private Func<OverlayImageFit> _fit;
  private Action<OverlayImageFit> _pickFit;

  public KeyViewerImagePicker(OverlayImages images) => _images = images;

  /// <summary>Whether there is a folder of pictures to pick from.</summary>
  public bool Available => _images?.Library != null;

  /// <summary>The pictures, for the state the four delegates read and write; the list before goes.</summary>
  public ImageLibraryViewModel Open(
    Func<string> image,
    Action<string> pick,
    Func<OverlayImageFit> fit,
    Action<OverlayImageFit> pickFit
  )
  {
    _image = image;
    _pick = pick;
    _fit = fit;
    _pickFit = pickFit;
    _list?.Dispose();
    _list = new ImageLibraryViewModel(_images, this, Array.Empty<PropertyButtonViewModel>());
    _list.Show(_image(), true);
    _list.ShowLook(_fit());
    return _list;
  }

  public void PickImage(string name)
  {
    // The picked one again takes the picture off.
    string next = string.Equals(name, _image?.Invoke(), StringComparison.OrdinalIgnoreCase) ? "" : name ?? "";
    _pick?.Invoke(next);
    _list?.Show(next, false);
  }

  public void AddImageFiles()
  {
    IOverlayImageLibrary library = _images?.Library;
    if (library == null)
      return;
    OverlayImageImport added = library.ImportFiles(T.Images.Upload);
    if (added.Added.Count > 0)
      PickImage(added.Added[0]);
    else
      _list?.Show(_image?.Invoke() ?? "", true);
  }

  public void OpenImagesFolder() => _images?.Library?.OpenFolder();

  public void PickFit(OverlayImageFit fit)
  {
    _pickFit?.Invoke(fit);
    _list?.ShowLook(fit);
  }

  public void Dispose()
  {
    _list?.Dispose();
    _list = null;
  }
}
