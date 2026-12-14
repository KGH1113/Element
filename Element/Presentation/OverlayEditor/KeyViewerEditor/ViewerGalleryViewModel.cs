using System;
using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using ElementUI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal sealed class ViewerGalleryViewModel : ViewModel
{
  public const int PageSize = 6;
  public readonly List<KeyViewerTab> Tabs;
  public readonly KeyViewerTab Current;
  public readonly int Page;
  public readonly Action<KeyViewerTab> Choose,
    More;
  public readonly Action<int> Turn;
  public readonly Action Add;
  public readonly State<string> Editing = new("");
  public string Name = "";
  private readonly Action<KeyViewerTab, string> _rename;

  public ViewerGalleryViewModel(
    List<KeyViewerTab> tabs,
    KeyViewerTab current,
    int page,
    Action<KeyViewerTab> choose,
    Action<KeyViewerTab> more,
    Action add,
    Action<int> turn,
    Action<KeyViewerTab, string> rename
  )
  {
    Tabs = tabs;
    Current = current;
    Page = page;
    Choose = choose;
    More = more;
    Add = add;
    Turn = turn;
    _rename = rename;
  }

  public void Begin(KeyViewerTab tab)
  {
    Name = tab.Name;
    Editing.Value = tab.Id;
  }

  public void End(bool cancelled)
  {
    if (Editing.Value == "")
      return;
    KeyViewerTab tab = Tabs.Find(t => t.Id == Editing.Value);
    Editing.Value = "";
    if (!cancelled && tab != null)
      _rename(tab, Name);
  }
}
