using ElementUI;
using static ElementUI.UI;
using Row = Element.Presentation.OverlayEditor.Parts.Inspector.InspectorRowStyle;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// The key viewer editor's property column: the rows for what is picked, or
/// the page one of them opened, under a back row naming it.
/// </summary>
internal sealed class KeyViewerColumnView : View<KeyViewerColumnViewModel>
{
  private readonly KeyViewerColumnParts _parts;

  public KeyViewerColumnView(KeyViewerColumnViewModel vm, KeyViewerColumnParts parts)
    : base(vm) => _parts = parts;

  // A key has two appearance states. A stat or graph has one. If the
  // selection changes while a page is open, rebuild its state-specific rows.
  public override View Body =>
    Switch(() => VM.Page.Value, code => Switch(() => VM.Edit.StatCount == 0, _ => Page(code)));

  private View Page(int code)
  {
    KeyViewerColumnPage page = KeyViewerColumnViewModel.PageOf(code);
    bool ghost = KeyViewerColumnViewModel.IsGhost(code);
    if (page == KeyViewerColumnPage.Rows)
      return VStack(16, HAlignment.Leading, KeyViewerPartPages.Add(_parts), KeyViewerKeyPages.Rows(_parts));
    return VStack(
      spacing: Row.Gap,
      HAlignment.Leading,
      _parts.Back(KeyViewerPageNames.Of(page, ghost)),
      page switch
      {
        KeyViewerColumnPage.Place => KeyViewerKeyPages.Place(_parts),
        KeyViewerColumnPage.Look => KeyViewerKeyPages.Look(_parts, ghost),
        KeyViewerColumnPage.Images => KeyViewerKeyPages.Images(_parts, ghost),
        KeyViewerColumnPage.Words => KeyViewerKeyPages.Words(_parts, ghost),
        KeyViewerColumnPage.Ghost => KeyViewerKeyPages.Ghost(_parts),
        KeyViewerColumnPage.Notes => KeyViewerPartPages.Notes(_parts, ghost),
        KeyViewerColumnPage.Counter => KeyViewerPartPages.Counter(_parts, ghost),
        KeyViewerColumnPage.ViewerNotes => KeyViewerPartPages.ViewerNotes(_parts),
        _ => KeyViewerKeyPages.Rows(_parts),
      }
    );
  }
}
