using ElementUI;
using ElementUI.Ugui;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.ModEditor;

/// <summary>
/// The Inspector part on a mod's editing screen: Element's property column
/// (<see cref="ModEditorColumn"/>) where the mod put it. The active tool
/// contributes to the same layout as the preview, even though its panel is mounted separately.
/// </summary>
internal sealed class ModInspectorView : NativeView
{
  private const float IdealHeight = 480;

  private readonly IModEditorSurface _surface;
  private readonly View _rows;
  private float _width;

  public ModInspectorView(IModEditorSurface surface, View rows)
  {
    _surface = surface;
    _rows = rows;
  }

  protected override void Build(RectTransform rect)
  {
    _width = ModEditorColumn.Width;
    _surface.InspectorShown(rect, _rows, RequestWidth);
  }

  private void RequestWidth(float width)
  {
    if (_width == width)
      return;
    _width = width;
    SizeChanged();
  }

  protected override Size PreferredSize(Proposal proposal) =>
    new(_width, ModPreviewView.Offered(proposal.Height, IdealHeight));

  protected override void Resized(float width, float height) => _surface.InspectorResized(Rect, width, height);

  protected override void Teardown() => _surface.InspectorGone(Rect);
}
