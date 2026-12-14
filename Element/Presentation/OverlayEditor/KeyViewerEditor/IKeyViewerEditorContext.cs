using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal interface IKeyViewerEditorContext
{
  EditorFramePanel Frame { get; }
  KeyViewerTab Tab { get; }
  KeyViewerNoteSettings Notes { get; }
  IReadOnlyList<int> Keys { get; }
  IReadOnlyList<int> Stats { get; }
}
