using System.Collections.Generic;

namespace Element.Application.Images
{

/// <summary>
/// The images in the mod's Images folder, which updates keep: what the image
/// list shows, adding files to it, and reading and storing them for profiles.
/// Images are named by their file name.
/// </summary>
internal interface IOverlayImageLibrary
{
  /// <summary>The image files in the folder, by name.</summary>
  IReadOnlyList<string> Names { get; }

  /// <summary>Changes whenever a file is added, removed or written again.</summary>
  int Revision { get; }

  /// <summary>Reads the folder again, for files added by hand.</summary>
  void Refresh();

  /// <summary>False where no file dialog exists; the folder opens instead.</summary>
  bool CanPickFiles { get; }

  /// <summary>Shows the system's file dialog and copies the chosen images into the folder.</summary>
  OverlayImageImport ImportFiles(string title);

  void OpenFolder();

  /// <summary>The file's full path; null when the folder has no such image.</summary>
  string PathOf(string name);

  /// <summary>Changes when the file is written again, so a replaced picture is read anew; 0 when it is missing.</summary>
  long Stamp(string name);

  /// <summary>The file's bytes; false when it is missing or can't be read.</summary>
  bool TryRead(string name, out byte[] bytes);

  /// <summary>
  /// Keeps <paramref name="bytes"/> as an image named after
  /// <paramref name="preferredName"/>, and gives the name it has: the same
  /// picture already in the folder is used as it is, and another one of that
  /// name is not written over. Null when it could not be written.
  /// </summary>
  string Store(string preferredName, byte[] bytes);
}

}
