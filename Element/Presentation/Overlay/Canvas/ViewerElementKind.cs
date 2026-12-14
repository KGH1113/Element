using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Presentation.Overlay.KeyViewer;

namespace Element.Presentation.Overlay.Canvas;

internal sealed class ViewerElementKind : OverlayElementKind<ViewerOverlayElement>
{
  private readonly OverlayCanvasHost _host;

  public ViewerElementKind(OverlayCanvasHost host) => _host = host;

  public override bool Owns(string templateId) => templateId == OverlayElementKinds.KeyViewer;

  protected override ViewerOverlayElement Make() => new(Layer, _host);

  public static OverlayLayoutSettings NewSettings(KeyViewerTab tab) =>
    new()
    {
      Id = OverlayElementIds.New(OverlayElementKinds.KeyViewer),
      TemplateId = OverlayElementKinds.KeyViewer,
      KeyViewer = KeyViewerLayout.Select(tab),
    };
}
