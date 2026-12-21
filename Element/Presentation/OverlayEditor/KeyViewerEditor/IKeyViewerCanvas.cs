using System;
using Element.Application.Input;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal interface IKeyViewerCanvas : IDisposable, ITrackpadViewport
{
  void Build(RectTransform area, IKeyViewerEditorContext context, IKeyViewerEditorActions actions);
  void Refresh(bool restored);
  Vector2 PlaceNew(float width, float height);
  void Tick();
  void Key(Event key);
  void SetTesting(bool active);
  void ShowPressed(int key, bool pressed);
  bool Escape();
}
