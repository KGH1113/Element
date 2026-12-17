using System;
using System.Threading.Tasks;
using Element.Application.Files;
using Element.Application.Images;

namespace Element.Application.KeyViewer;

/// <summary>The native picker runs on the game's thread. Parsing a preset with embedded images does not.</summary>
internal sealed class KeyViewerImport
{
  private readonly IFileDialogs _dialogs;
  private readonly Func<string, KeyViewerPreset> _read;
  private readonly Action<string, Exception> _error;
  public readonly IOverlayImageLibrary Images;

  public KeyViewerImport(
    IFileDialogs dialogs,
    Func<string, KeyViewerPreset> read,
    IOverlayImageLibrary images,
    Action<string, Exception> error
  )
  {
    _dialogs = dialogs;
    _read = read;
    Images = images;
    _error = error;
  }

  // A null result means the player dismissed the picker.
  public Task<KeyViewerPreset> Open(string title)
  {
    try
    {
      var file =
        _dialogs?.Open(
          new FileDialogRequest
          {
            Title = title,
            Extension = "json",
            TypeName = "DM Note / ElementNote",
          }
        ) ?? FileDialogResult.Unavailable(null);
      if (file.Status == FileDialogStatus.Cancelled)
        return null;
      if (file.Status != FileDialogStatus.Chosen)
        return DialogError(file.Exception);
      return Task.Run(() => _read(file.Path));
    }
    catch (Exception error)
    {
      return DialogError(error);
    }
  }

  private Task<KeyViewerPreset> DialogError(Exception error)
  {
    if (error != null)
      _error?.Invoke("Open a key viewer preset", error);
    return Task.FromResult(new KeyViewerPreset { Problem = KeyViewerPresetProblem.Dialog });
  }
}
