using System;

namespace Element.Presentation.OverlayEditor.Kinds;

internal interface IViewerEditor : IContentEditor
{
  void Open(string tabId, Action<bool> closed);
}
