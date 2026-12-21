using System;
using Element.Configuration.KeyViewer;

namespace Element.Presentation.OverlayEditor.Kinds;

internal interface IViewerEditor : IContentEditor
{
  /// <summary>Returns the layout to apply to this placement, or null on cancel.</summary>
  void Open(string tabId, Action<KeyViewerTab> closed);
}
