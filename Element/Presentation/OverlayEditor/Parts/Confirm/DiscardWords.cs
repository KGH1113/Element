using T = Element.Presentation.Localization.Strings.EditorParts;

namespace Element.Presentation.OverlayEditor.Parts.Confirm;

/// <summary>
/// The question every editor's Cancel asks when something changed, in the
/// same words wherever it is asked: the layout editor and the full-screen editors.
/// </summary>
internal static class DiscardWords
{
  public static string Title => T.Discard.Title;

  /// <summary>Throws the edit away.</summary>
  public static string Discard => T.Discard.Confirm;

  /// <summary>Leaves things as they are; focused, so Enter is safe.</summary>
  public static string KeepEditing => T.Discard.Keep;
}
