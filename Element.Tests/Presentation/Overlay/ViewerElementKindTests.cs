using System.Collections.Generic;
using System.Linq;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Presentation.Overlay.Canvas;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Presentation.Overlay;

internal static class ViewerElementKindTests
{
  [Suite("placing a viewer and changing its tab undo independently and missing tabs keep their limb")]
  public static void Placement()
  {
    var viewers = KeyViewerFirstRun.Settings();
    List<OverlayLayoutSettings> layouts = new();
    var history = new LayoutHistory();
    history.Reset(layouts);
    var hand = KeyViewerLayout.Resolve(viewers, null);
    var layout = ViewerElementKind.NewSettings(hand);
    layouts.Add(layout);
    history.Commit(layouts);
    Equal(OverlayElementKinds.KeyViewer, layout.TemplateId);
    Equal("hand-16k", layout.KeyViewer.TabId);
    layout.KeyViewer = KeyViewerLayout.Select(viewers.Find("foot-4k"));
    history.Commit(layouts);
    history.Undo(layouts);
    Equal("hand-16k", layout.KeyViewer.TabId);
    history.Undo(layouts);
    Check(!layout.Enabled, "undo placing");
    history.Redo(layouts);
    history.Redo(layouts);
    Equal("foot-4k", layout.KeyViewer.TabId);
    layout.KeyViewer.TabId = "missing";
    Equal(KeyViewerLimb.Foot, KeyViewerLayout.Resolve(viewers, layout.KeyViewer).Limb);
    Equal("foot-0k", KeyViewerLayout.Resolve(viewers, layout.KeyViewer).Id);
  }

  [Suite("placed viewers keep key, ghost and stat pictures and fonts until removed")]
  public static void Assets()
  {
    var viewers = KeyViewerFirstRun.Settings();
    var hand = viewers.Find("hand-16k");
    var key = hand.Keys.First(k => k.Binding == "2");
    key.Style.IdleImage = "idle.png";
    key.Ghost.Style.ActiveImage = "ghost.png";
    key.Ghost.Counter.Font = "Ghost count";
    hand.Stats[0].Style.Font = "Speed";
    var layouts = new[] { ViewerElementKind.NewSettings(hand) };
    var images = ViewerElementKind.Assets(viewers, layouts, fonts: false);
    var fonts = ViewerElementKind.Assets(viewers, layouts, fonts: true);
    Check(images.Contains("idle.png") && images.Contains("ghost.png"), "pictures for both states");
    Check(fonts.Contains("Ghost count") && fonts.Contains("Speed"), "counter and stat fonts");
    layouts[0].Enabled = false;
    Check(!images.Any() && !fonts.Any(), "deleted viewer releases its assets");
  }
}
