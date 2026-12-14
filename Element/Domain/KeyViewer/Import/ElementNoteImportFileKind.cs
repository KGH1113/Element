namespace Element.Domain.KeyViewer.Import;

/// <summary>Which of Element's folders an imported file goes into.</summary>
internal enum ElementNoteImportFileKind
{
  /// <summary>The Images folder; key pictures name it.</summary>
  Image,

  /// <summary>The Fonts folder; key fonts find it by its family name.</summary>
  Font,
}
