namespace Element.Domain.KeyViewer.Import;

/// <summary>
/// A picture or font the imported viewers use, to be put in Element's Images
/// or Fonts folder under <see cref="Name"/>: either the bytes a preset carries
/// or a file on this PC that ElementNote points at.
/// </summary>
internal sealed class ElementNoteImportFile
{
  public ElementNoteImportFile(ElementNoteImportFileKind kind, string name, byte[] bytes, string sourcePath)
  {
    Kind = kind;
    Name = name;
    Bytes = bytes;
    SourcePath = sourcePath ?? string.Empty;
  }

  public ElementNoteImportFileKind Kind { get; }

  /// <summary>The file name in Element's folder; the viewers' styles name it.</summary>
  public string Name { get; }

  /// <summary>The file's contents when the ElementNote file carries them; otherwise null.</summary>
  public byte[] Bytes { get; }

  /// <summary>Where ElementNote keeps the file on this PC when <see cref="Bytes"/> is null.</summary>
  public string SourcePath { get; }
}
