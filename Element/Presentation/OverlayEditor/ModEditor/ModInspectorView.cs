using ElementUI;
using ElementUI.Ugui;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.ModEditor;

/// <summary>
/// The Inspector part on a mod's editing screen: Element's property column
/// (<see cref="ModEditorColumn"/>) where the mod put it, as wide as the text
/// editor's column and as tall as it is given, holding the mod's rows.
/// </summary>
internal sealed class ModInspectorView : NativeView
{
  private const float IdealHeight = 480;

  private readonly IModEditorSurface _surface;
  private readonly View _rows;
  private RectTransform _place;

  public ModInspectorView(IModEditorSurface surface, View rows)
  {
    _surface = surface;
    _rows = rows;
  }

  protected override void Build(RectTransform rect)
  {
    _place = rect;
    _surface.InspectorShown(rect, _rows);
  }

  protected override Size PreferredSize(Proposal proposal) =>
    new(ModEditorColumn.Width, ModPreviewView.Offered(proposal.Height, IdealHeight));

  protected override void Resized(float width, float height) => _surface.InspectorResized(_place, height);

  protected override void Teardown() => _surface.InspectorGone(_place);
}
