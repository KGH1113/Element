namespace Element.Domain.KeyViewer.Import;

/// <summary>Why nothing could be imported.</summary>
internal enum ElementNoteImportProblem
{
  None,

  /// <summary>There is no file there.</summary>
  Missing,

  /// <summary>The file couldn't be read or isn't JSON.</summary>
  Unreadable,

  /// <summary>The JSON holds no ElementNote key viewers.</summary>
  NoKeyViewers,
}
