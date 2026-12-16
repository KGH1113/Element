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
  private readonly System.Func<string> _variant;
  private RectTransform _place;

  public ModPreviewView(IModEditorSurface surface) => _surface = surface;

  /// <summary>A preview of other settings, whose JSON <paramref name="variant"/> makes (<c>vm.Preview</c>).</summary>
  public ModPreviewView(IModEditorSurface surface, System.Func<string> variant)
  {
    _surface = surface;
    _variant = variant;
  }

  protected override void Build(RectTransform rect)
  {
    _place = rect;
    if (_variant != null)
      _surface.VariantShown(rect, _variant);
    else
      _surface.PreviewShown(rect);
  }

  protected override Size PreferredSize(Proposal proposal) =>
    new(Offered(proposal.Width, IdealWidth), Offered(proposal.Height, IdealHeight));

  protected override void Resized(float width, float height)
  {
    if (_variant != null)
      _surface.VariantResized(_place, width, height);
    else
      _surface.PreviewResized(_place, width, height);
  }

  protected override void Teardown()
  {
    if (_variant != null)
      _surface.VariantGone(_place);
    else
      _surface.PreviewGone(_place);
  }

  internal static float Offered(float offered, float ideal) =>
    float.IsNaN(offered) || float.IsInfinity(offered) ? ideal : offered;
}
