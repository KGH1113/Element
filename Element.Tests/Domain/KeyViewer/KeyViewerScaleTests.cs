using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using Element.Configuration.Overlay;
using Element.Domain.ElementNoteMod;
using Element.Domain.KeyViewer;
using Element.Presentation.Overlay.Canvas;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.KeyViewer;

internal static class KeyViewerScaleTests
{
  [Suite("a viewer pixel maps to the old desktop point at 100%, independent of the Retina backing resolution")]
  public static void Display()
  {
    Vector2 hd = new(1920, 1080);
    Vector2 qhd = new(2560, 1440);
    Equal(1f, KeyViewerScale.Reference(hd, hd, null));
    Equal(1f, KeyViewerScale.Reference(2 * hd, hd, null));
    Equal(.75f, KeyViewerScale.Reference(qhd, qhd, null), .0001f, "a 1440p desktop");
    Equal(.75f, KeyViewerScale.Reference(2 * qhd, qhd, null), .0001f, "the same desktop on Retina");
    Equal(.75f, KeyViewerScale.Reference(hd, qhd, null), .0001f, "lower game resolution");
    Equal(.75f, KeyViewerScale.Reference(hd, new(2560, 1600), null), .0001f, "letterboxed");
    Equal(.75f, KeyViewerScale.Reference(hd, new(3440, 1440), null), .0001f, "pillarboxed");
    Equal(1.5f, KeyViewerScale.Reference(hd, new(1280, 720), null), .0001f, "windowed");
    Equal(1f, KeyViewerScale.Reference(hd, default, null));
    Equal(1f, KeyViewerScale.Reference(hd, new(float.NaN, 1), null));
    Equal(1f, KeyViewerScale.Reference(hd, new(1, 1), null));
  }

  [Suite("a matching placement keeps its transform, reference and anchor through switching, copying and saving")]
  public static void Saved()
  {
    var tabs = KeyViewerFirstRun.Settings();
    var viewer = ViewerElementKind.NewSettings(tabs.Find("hand-16k"), 0);
    viewer.Customized = true;
    viewer.Scale = .75f;
    viewer.OffsetX = 170;
    viewer.OffsetY = 18;
    var other = viewer.Clone();
    other.Scale = .53f;
    var hand = new OverlayLayoutSettings
    {
      TemplateId = ElementNoteModViewer.TemplateId,
      Customized = true,
      Scale = .7500001f,
    };
    var foot = hand.Clone();
    foot.Scale = .74999994f;
    var layouts = new List<OverlayLayoutSettings> { hand, foot, viewer, other };
    Equal(.75f, KeyViewerScale.Reference(default, default, layouts));
    Equal(1f, KeyViewerScale.Reference(new(1920, 1080), new(1920, 1080), layouts));
    var original = viewer.Clone();
    KeyViewerScale.RememberMatching(layouts);
    Equal(.75f, viewer.KeyViewer.ReferenceScale);
    Equal(0f, other.KeyViewer.ReferenceScale);
    Check(!viewer.SameAs(original), "reference participates in history");
    original.KeyViewer.ReferenceScale = .75f;
    Check(viewer.SameAs(original), "nothing else changed");
    viewer.KeyViewer = KeyViewerLayout.Select(tabs.Find("foot-4k"), viewer.KeyViewer.ReferenceScale);
    var serializer = new XmlSerializer(typeof(OverlayKeyViewerSettings));
    var xml = new StringWriter();
    serializer.Serialize(xml, viewer.KeyViewer);
    var restored = (OverlayKeyViewerSettings)serializer.Deserialize(new StringReader(xml.ToString()));
    Equal(.75f, restored.ReferenceScale);
    Check(restored.SameAs(viewer.Clone().KeyViewer), "scale and tab round trip");
    foot.Scale = .62f;
    Equal(1f, KeyViewerScale.Reference(default, default, layouts));
    KeyViewerScale.RememberMatching(layouts);
    Equal(.75f, viewer.KeyViewer.ReferenceScale);
    hand.Enabled = false;
    foot.Customized = false;
    Equal(1f, KeyViewerScale.Reference(default, default, layouts));
    KeyViewerScale.RememberMatching(null);
  }
}
