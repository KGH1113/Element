using System;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal interface IKeyViewerCanvas : IDisposable
{
  void Build(RectTransform area, IKeyViewerEditorContext context, IKeyViewerEditorActions actions);
  void Refresh(bool restored);
  void Tick();
  void Key(Event key);
  void ShowPressed(int key, bool pressed);
  bool Escape();
}
