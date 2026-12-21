using System.IO;
using System.Linq;
using Element.Application.KeyViewer;
using Element.Application.Settings;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Infrastructure.Storage.KeyViewer;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.Storage.KeyViewer;

internal static class NotePresetTests
{
  private static KeyViewerPreset Load(string text)
  {
    using var input = new StringReader(text);
    var preset = NotePresetReader.Parse(input);
    Equal(KeyViewerPresetProblem.None, preset.Problem);
    var settings = new ElementSettings { KeyViewers = new KeyViewerSettings { Tabs = preset.Tabs } };
    Check(settings.KeyViewers.SameAs(SettingsXml.Clone(settings).KeyViewers), "import survives a settings save");
    return preset;
  }

  [Suite("a DM Note single-tab export pairs slots before z-order, reads chords and plays their real bindings")]
  public static void Single()
  {
    var preset = Load(
      """
      {
        "keys":{"4key":["LEFT CTRL",{"keys":["a","Right Alt","A"],"match":"all"},
          {"keys":["RETURN","TAB"],"match":"any"},25]},
        "keyPositions":{"4key":[
          {"dx":0,"dy":1,"zIndex":2,"displayText":"Ctrl","count":235},
          {"dx":75,"dy":2,"width":72,"height":52,"zIndex":1,"rotation":-12,"shadow":null},
          {"dx":150,"dy":3,"zIndex":3,"hidden":true,"fontBold":false},
          {"dx":225,"dy":4,"zIndex":4,"layerName":"Right","fontBold":true}
        ]},
        "selectedKeyType":"4key","noteEffect":false
      }
      """
    );
    Equal(KeyViewerPresetWarning.None, preset.Warnings);
    var tab = preset.Tabs.Single();
    Equal("4K", tab.Name);
    Equal(tab, preset.Preferred);
    Sequence(new[] { "A+21", "LEFT CTRL", "RETURN|TAB", "25" }, tab.Keys.Select(k => k.Binding).ToArray());
    Equal(75f, tab.Keys[0].X);
    Equal(52f, tab.Keys[0].Height);
    Equal(-12f, tab.Keys[0].Rotation);
    Equal("Ctrl", tab.Keys[1].DisplayText);
    Check(tab.Keys[2].Hidden, "hidden flag");
    Check(!tab.Keys[2].Style.Bold && tab.Keys[3].Style.Bold, "explicit bold overrides the old default");
    Equal("Right", tab.Keys[3].LayerName);
    Check(tab.Keys.All(key => !key.Note.Enabled), "global note switch");
    var play = new KeyViewerPlay(tab, new());
    Equal(0, play.Count(1));
    play.Press("A", 1);
    Check(!play.IsDown(0), "half the chord is not enough");
    play.Press("21", 1);
    play.Press("TAB", 1);
    Check(play.IsDown(0) && play.IsDown(2), "chord and either-key binding light together");
    play.Release("A", 2);
    Check(!play.IsDown(0) && play.IsDown(2), "each binding releases separately");
  }

  [Suite("ElementNote full export keeps hand and foot layouts, a 0K tab, order, selection and note overrides")]
  public static void Multiple()
  {
    var preset = Load(
      """
      {
        "keys":{"h":["X"],"f":["Y"],"empty":[]},
        "keyPositions":{"h":[{"dx":0}],"f":[{"dx":1}],"empty":[]},
        "tabs":[{"id":"h","viewerKind":"hand","name":"Hands"},{"id":"f","viewerKind":"foot","name":"Feet"}],
        "customTabs":[{"id":"empty","name":"0K"},{"id":"f","name":"Legacy"}],
        "tabOrder":["empty","f","h"],"selectedViewerTabs":{"hand":"h","foot":"f"},
        "selectedKeyType":"f","noteSettings":{"speed":550,"trackHeight":245,"fadePosition":"both"},
        "tabNoteOverrides":{"f":{"speed":710,"reverse":true,"reverseFadeTopPx":21,"keyDisplayDelayMs":8}}
      }
      """
    );
    Sequence(new[] { "0K", "Feet", "Hands" }, preset.Tabs.Select(t => t.Name).ToArray());
    var foot = preset.Preferred;
    Equal(foot, preset.Tabs[1]);
    Equal(KeyViewerLimb.Foot, foot.Limb);
    Equal(0, preset.Tabs[0].Keys.Count);
    Check(foot.OwnNotes && foot.Notes.Reverse, "override is local");
    Equal(710, foot.Notes.Speed);
    Equal(245, foot.Notes.TrackHeight);
    Equal(21, foot.Notes.ReverseFadeTop);
    Equal(8, foot.Notes.KeyDisplayDelayMs);
    Equal(550, preset.Tabs[2].Notes.Speed);
    Equal(50, preset.Tabs[2].Notes.FadeBottom);
  }

  [Suite("KPS, graphs, knobs and sprite boxes remain separate across the key layer")]
  public static void Boxes()
  {
    var preset = Load(
      """
      {
        "keys":{"v":["A","B"]},"keyPositions":{"v":[{"dx":0,"zIndex":1},{"dx":90,"zIndex":3}]},
        "statPositions":{"v":[{"statType":"kpsAvg","dx":0,"dy":85,"displayText":"AVG","zIndex":2}]},
        "graphPositions":{"v":[{"statType":"kpsMax","dx":0,"dy":85,"width":270,"graphType":"bar",
          "graphSpeed":4800,"showAvgLine":false,"graphAnimationEnabled":false,"graphColor":"#172636aa","zIndex":0}]},
        "knobPositions":{"v":[{"dx":250,"axisId":"pad-0","sensitivity":1.5,"reverse":true,"zIndex":3}]},
        "spritePositions":{"v":[{"dx":10,"dy":20,"imageRect":{"x":-5,"y":-2,"width":36,"height":41},"zIndex":4}]}
      }
      """
    );
    Equal(KeyViewerPresetWarning.Axis, preset.Warnings);
    var boxes = preset.Tabs.Single().Stats;
    Equal(4, boxes.Count);
    var graph = boxes[0];
    Equal(KeyViewerVisualKind.Graph, graph.Visual.Kind);
    Equal(KeyViewerStatKind.KpsMax, graph.Kind);
    Equal(0, graph.KeysBelow);
    Check(graph.Graph.Bars && !graph.Graph.Animated && !graph.Graph.ShowAverage, "bar settings");
    Equal(4800f, graph.Graph.Speed);
    Equal(170 / 255f, graph.Graph.Color.a, .001f, "graph alpha");
    Equal(KeyViewerVisualKind.Statistic, boxes[1].Visual.Kind);
    Equal(1, boxes[1].KeysBelow);
    Equal(KeyViewerStatKind.KpsAverage, boxes[1].Kind);
    Equal("AVG", boxes[1].Label);
    Equal(KeyViewerVisualKind.Knob, boxes[2].Visual.Kind);
    Equal(-1, boxes[2].KeysBelow);
    Check(boxes[2].Visual.Reverse && boxes[2].Visual.Sensitivity == 1.5f, "knob settings");
    Equal(KeyViewerVisualKind.Image, boxes[3].Visual.Kind);
    Equal(5f, boxes[3].X);
    Equal(18f, boxes[3].Y);
    Equal(36f, boxes[3].Width);
    Equal(41f, boxes[3].Height);
  }

  [Suite("paint, a counter, a gradient note and an independent ghost survive a preset import")]
  public static void Look()
  {
    var preset = Load(
      """
      {"keys":{"custom-9":["Z"]},"customTabs":[{"id":"custom-9","name":"별"}],
        "keyPositions":{"custom-9":[{
          "dx":-32,"dy":100,"borderWidth":1.5,"borderRadius":9,"imageFit":"contain","activeImageFit":"fill",
          "backgroundColor":"rgba(186, 113, 43, 0.25)","activeBackgroundColor":"#F208","fontWeight":400,
          "fontItalic":true,"fontStrikethrough":true,"fontColor":"rgb(100% 10% 20% / 50%)",
          "counter":{"align":"right","alignMode":"between","gap":12,"fill":{"idle":"#efefef","active":"#fff"},
            "animation":{"enabled":true,"scale":1.25,"durationMs":400,"bezier":[0.3,0.4,0.5,0.6]}},
          "noteColor":{"top":"#ff0000","bottom":"#00f"},"noteOpacity":80,"noteAlignment":"right",
          "noteGlowEnabled":true,"noteGlowColor":"#0f0","noteOffsetY":-2,
          "ghost":{"enabled":true,"key":"Space","settings":{"displayText":"G","counter":{"enabled":false},
            "activeBackgroundColor":"transparent","noteEffectEnabled":false}}
        }]}}
      """
    );
    var key = preset.Tabs.Single().Keys.Single();
    Equal("별", preset.Preferred.Name);
    Equal(.25f, key.Style.IdleBackground.a);
    Equal(136 / 255f, key.Style.ActiveBackground.a, .001f, "short hex alpha");
    Equal(.5f, key.Style.IdleText.a);
    Equal(1.5f, key.Style.BorderWidth);
    Equal(OverlayImageFit.Fit, key.Style.IdleImageFit);
    Equal(OverlayImageFit.Stretch, key.Style.ActiveImageFit);
    Check(!key.Style.Bold && key.Style.Italic && key.Style.Strikethrough, "typography");
    Equal(KeyViewerCounterSide.Right, key.Counter.Side);
    Equal(KeyViewerCounterArrangement.Between, key.Counter.Arrangement);
    Equal(12f, key.Counter.Gap);
    Equal(400, key.Counter.AnimationDurationMs);
    Equal(.6f, key.Counter.CurveY2);
    Check(key.Note.Gradient && key.Note.Glow && key.Note.GlowOwnColor, "note and glow");
    Equal(1f, key.Note.GradientTop.r);
    Equal(1f, key.Note.GradientBottom.b);
    Equal(-2f, key.Note.OffsetY);
    Equal("SPACE", key.Ghost.Binding);
    Equal("G", key.Ghost.DisplayText);
    Check(key.Ghost.Enabled && !key.Ghost.Counter.Enabled && !key.Ghost.Note.Enabled, "ghost-specific settings");
  }

  [Suite("only a legacy overlay marked as a ghost and matching the whole box folds into its owner")]
  public static void Legacy()
  {
    var tab = Load(
      """
      {"keys":{"a":["A","D","F","S","B"]},"positions":{"a":[
        {"dx":0},{"dx":0,"className":"red ghost","displayText":"old"},
        {"dx":90},{"dx":90,"keyLimiterExcluded":true,"width":120},{"dx":90}
      ]}}
      """
    ).Preferred;
    Equal(4, tab.Keys.Count);
    Check(tab.Keys[0].Ghost.Enabled, "folded");
    Equal("D", tab.Keys[0].Ghost.Binding);
    Equal("old", tab.Keys[0].Ghost.DisplayText);
    Check(!tab.Keys[1].Ghost.Enabled && tab.Keys[2].LimiterExcluded, "different boxes keep their own layers");
    Equal("B", tab.Keys[3].Binding);
  }
}
