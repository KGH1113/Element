using System;
using Element.Configuration.KeyViewer;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Kinds;

internal sealed class ViewerMenuViewModel : ViewModel
{
  public readonly KeyViewerSettings Viewers;
  public readonly string Selected;
  public readonly Action<KeyViewerTab> Pick;

  public ViewerMenuViewModel(KeyViewerSettings viewers, string selected, Action<KeyViewerTab> pick)
  {
    Viewers = viewers;
    Selected = selected;
    Pick = pick;
  }
}
