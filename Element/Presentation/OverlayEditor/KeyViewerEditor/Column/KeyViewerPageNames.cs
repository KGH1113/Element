using Element.Presentation.Localization;
using T = Element.Presentation.Localization.Strings.KeyViewerKeys;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>What the rows and back rows call each page.</summary>
internal static class KeyViewerPageNames
{
  public static string Of(KeyViewerColumnPage page, bool ghost)
  {
    string name = Name(page);
    return ghost && page != KeyViewerColumnPage.Ghost ? T.Page.Ghost + " · " + name : name;
  }

  public static string Name(KeyViewerColumnPage page) =>
    page switch
    {
      KeyViewerColumnPage.Place => T.Page.Place,
      KeyViewerColumnPage.Look => T.Page.Look,
      KeyViewerColumnPage.Images => T.Page.Images,
      KeyViewerColumnPage.Words => Strings.Common.Text,
      KeyViewerColumnPage.Notes => T.Page.Notes,
      KeyViewerColumnPage.Counter => T.Page.Count,
      KeyViewerColumnPage.Ghost => T.Page.Ghost,
      KeyViewerColumnPage.ViewerNotes => T.Page.Notes,
      _ => "",
    };
}
