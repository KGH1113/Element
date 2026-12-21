using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal interface IKeyViewerEditorContext
{
  EditorFramePanel Frame { get; }
  bool CanNavigate { get; }
  KeyViewerTab Tab { get; }
  Vector2 PlaceNew(float width, float height);
  KeyViewerNoteSettings Notes { get; }
  IReadOnlyList<int> Keys { get; }
  IReadOnlyList<int> Stats { get; }
}
