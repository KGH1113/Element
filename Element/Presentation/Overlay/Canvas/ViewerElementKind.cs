using System.Collections.Generic;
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

  public static OverlayLayoutSettings NewSettings(KeyViewerTab tab, float referenceScale = 1) =>
    new()
    {
      Id = OverlayElementIds.New(OverlayElementKinds.KeyViewer),
      TemplateId = OverlayElementKinds.KeyViewer,
      KeyViewer = KeyViewerLayout.Select(tab, referenceScale),
    };

  public static IEnumerable<string> Assets(
    KeyViewerSettings viewers,
    IEnumerable<OverlayLayoutSettings> layouts,
    bool fonts
  )
  {
    if (viewers == null)
      yield break;
    foreach (var layout in layouts)
    {
      if (layout == null || !layout.Enabled || layout.TemplateId != OverlayElementKinds.KeyViewer)
        continue;
      var tab = KeyViewerLayout.Resolve(viewers, layout.KeyViewer);
      if (tab == null)
        continue;
      foreach (var key in tab.Keys)
      {
        yield return fonts ? key.Style.Font : key.Style.IdleImage;
        yield return fonts ? key.Counter.Font : key.Style.ActiveImage;
        var ghost = key.Ghost;
        if (ghost == null || !ghost.IsActiveFor(key.Binding))
          continue;
        yield return fonts ? ghost.Style.Font : ghost.Style.IdleImage;
        yield return fonts ? ghost.Counter.Font : ghost.Style.ActiveImage;
      }
      foreach (var stat in tab.Stats)
      {
        yield return fonts ? stat.Style.Font : stat.Style.IdleImage;
        yield return fonts ? stat.Counter.Font : stat.Style.ActiveImage;
      }
    }
  }
}
