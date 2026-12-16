using System.Collections.Generic;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal interface IKeyViewerEditorActions
{
  // After changing the working tab or shared notes. Pass null for a separate step.
  void Edited(object mergeKey);

  // A selection can span keys and other elements. Pass neither to clear it.
  void Select(IReadOnlyList<int> keys = null, IReadOnlyList<int> stats = null);
  void ShowPressed(int key, bool pressed);
}
