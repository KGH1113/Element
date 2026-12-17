using System.IO;
using System.Xml.Serialization;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.Overlay.KeyViewer;
using Element.Presentation.Ui.Theme;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.KeyViewer;

internal static class KeyViewerColorTests
{
  [Suite("viewer highlights keep a local alpha and a fixed color stays fixed when the accent changes")]
  public static void Resolve()
  {
    KeyViewerColor fixedColor = new Color(.1f, .2f, .3f, .36f);
    var linked = new KeyViewerColor(fixedColor.Custom, true);
    Color a = new(.7f, .8f, .9f, .05f);
    Check(linked != fixedColor, "equal RGB may refer to different sources");
    Check(fixedColor.Resolve(a) == fixedColor.Custom, "plain paint");
    Check(linked.Resolve(a) == new Color(.7f, .8f, .9f, .36f), "only RGB follows the accent");
    Check(linked.Resolve(Color.green) == new Color(0, 1, 0, .36f), "resolve again with another accent");
  }

  [Suite("key viewer highlights survive clones and XML without changing old RGBA fields")]
  public static void Save()
  {
    var settings = KeyViewerFirstRun.Settings();
    var tab = settings.Find(KeyViewerFirstRun.HandTab);
    var key = tab.Keys[1];
    var graph = tab.Stats.Find(s => s.Visual.Kind == KeyViewerVisualKind.Graph);
    var text = tab.Stats.Find(s => s.Visual.Kind == KeyViewerVisualKind.Statistic);
    var plain = settings.Clone();
    using var xml = new StringWriter();
    new XmlSerializer(typeof(KeyViewerSettings)).Serialize(xml, plain);
    Check(!xml.ToString().Contains("<Highlight>"), "a fixed color adds nothing to old viewer files");
    key.Style.ActiveText.Highlight = true;
    Check(!plain.SameAs(settings), "the link alone changes equality");
    key.Ghost.Style.IdleBackground = new KeyViewerColor(new Color(.5f, .4f, .3f, .2f), true);
    key.Counter.ActiveStroke.Highlight = true;
    key.Note.GradientBottom.Highlight = true;
    key.Ghost.Note.GlowColor.Highlight = true;
    graph.Graph.Color.Highlight = true;
    text.Counter.IdleFill.Highlight = true;
    Check(settings.SameAs(settings.Clone()), "copy and undo preserve every source");
    var read = SettingsXml.Clone(settings);
    Check(read.SameAs(settings), "all linked and plain paints round-trip");
    var loaded = read.Find(KeyViewerFirstRun.HandTab);
    Check(
      loaded.Keys[1].Ghost.Style.IdleBackground.Highlight && loaded.Keys[1].Ghost.Style.IdleBackground.a == .2f,
      "hidden ghost remembers its own opacity"
    );
    Check(
      !loaded.Keys[1].Style.IdleText.Highlight && !loaded.Keys[0].Style.ActiveText.Highlight,
      "other paints are independent"
    );
    Check(
      loaded.Stats.Find(s => s.Visual.Kind == KeyViewerVisualKind.Graph).Graph.Color.Highlight,
      "a graph with just a source change is saved"
    );
  }

  [Suite("the opacity of viewer note colors multiplies the body, border and independent glow")]
  public static void Notes()
  {
    var paint = new KeyViewerColor(new Color(.4f, .3f, .2f, .5f), true);
    var style = new KeyViewerNoteStyle
    {
      Gradient = true,
      GradientTop = paint,
      GradientBottom = new Color(1, 1, 1, .25f),
      OpacityTop = 80,
      OpacityBottom = 60,
      BorderColor = paint,
      BorderOpacity = 40,
      Glow = true,
      GlowOwnColor = true,
      GlowColor = paint,
      GlowOpacity = 60,
    };
    var ink = new KeyViewerNotePaint(style);
    Check(ink.Top == new Color(UiTheme.Accent.r, UiTheme.Accent.g, UiTheme.Accent.b, .4f), "top follows the highlight");
    Check(ink.Bottom == new Color(1, 1, 1, .15f), "bottom stays white");
    Equal(.2f, ink.BorderColor.a);
    Equal(.3f, ink.GlowTop.a);
    style.GlowOwnColor = false;
    Equal(.6f, new KeyViewerNotePaint(style).GlowTop.a);
    style.Gradient = false;
    style.Color = Color.clear;
    style.BorderColor = Color.clear;
    Check(!new KeyViewerNotePaint(style).Visible, "transparent note and border draw nothing");
  }
}
