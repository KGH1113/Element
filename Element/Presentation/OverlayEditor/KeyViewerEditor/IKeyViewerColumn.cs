using System;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal interface IKeyViewerColumn : IDisposable
{
  void Build(RectTransform area, IKeyViewerEditorContext context, IKeyViewerEditorActions actions);
  void Refresh(bool restored);
  void Tick();
  void SetTesting(bool active);
  bool Typing { get; }
  bool Escape();
}
