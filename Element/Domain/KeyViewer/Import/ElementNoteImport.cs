using System.Collections.Generic;
using Element.Configuration.KeyViewer;

namespace Element.Domain.KeyViewer.Import;

/// <summary>
/// What an ElementNote store.json or preset turned into: its key viewers, the
/// shared note settings when the file has them, the pictures and fonts they
/// use, and what Element can't carry over.
/// </summary>
internal sealed class ElementNoteImport
{
  public ElementNoteImportProblem Problem;

  public List<KeyViewerTab> Tabs = new();

  /// <summary>The file's shared note settings; null when it has none (a single viewer's preset).</summary>
  public KeyViewerNoteSettings Notes;

  /// <summary>The viewers ElementNote had on screen, when the file says; empty otherwise.</summary>
  public string SelectedHand = string.Empty;
  public string SelectedFoot = string.Empty;

  public List<ElementNoteImportFile> Files = new();

  /// <summary>ElementNote settings the file uses that Element leaves behind, by their ElementNote names, sorted.</summary>
  public SortedSet<string> Dropped = new();

  public bool Succeeded => Problem == ElementNoteImportProblem.None;

  public static ElementNoteImport Failed(ElementNoteImportProblem problem) => new() { Problem = problem };
}
