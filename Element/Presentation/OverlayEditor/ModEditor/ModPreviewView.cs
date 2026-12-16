using ElementUI;
using ElementUI.Ugui;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.ModEditor;

/// <summary>
/// The Preview part on a mod's editing screen: the room the mod gave it,
/// where the editor draws the element's live preview. It takes all it is
/// offered; offered nothing, a modest box.
/// </summary>
internal sealed class ModPreviewView : NativeView
{
  private const float IdealWidth = 320,
    IdealHeight = 200;

  private readonly IModEditorSurface _surface;
  private RectTransform _place;

  public ModPreviewView(IModEditorSurface surface) => _surface = surface;

  protected override void Build(RectTransform rect)
  {
    _place = rect;
    _surface.PreviewShown(rect);
  }

  protected override Size PreferredSize(Proposal proposal) =>
    new(Offered(proposal.Width, IdealWidth), Offered(proposal.Height, IdealHeight));

  protected override void Resized(float width, float height) => _surface.PreviewResized(_place, width, height);

  protected override void Teardown() => _surface.PreviewGone(_place);

  internal static float Offered(float offered, float ideal) =>
    float.IsNaN(offered) || float.IsInfinity(offered) ? ideal : offered;
}
