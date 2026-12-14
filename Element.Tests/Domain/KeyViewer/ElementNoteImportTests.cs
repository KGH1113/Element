using System.IO;
using System.Linq;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer.Import;
using Element.Infrastructure.ElementNote;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.KeyViewer;

/// <summary>
/// ElementNote's store.json and presets become Element key viewers with
/// every setting Element has; the rest is named, and pictures and fonts come along.
/// </summary>
internal static class ElementNoteImportTests
{
  [Suite("ElementNote's store.json and presets become Element key viewers")]
  public static void Run()
  {
    Store();
    Preset();
    Files();
    Problems();
    Colors();
  }

  private static void Store()
  {
    ElementNoteImport import = ElementNoteConverter.FromJson(KeyViewerFixtures.Read("store.json"));
    Check(import.Succeeded, "a store.json imports: " + import.Problem);
    Check(
      string.Join(",", import.Tabs.Select(t => t.Id)) == "my-hand,my-foot,4key",
      "listed viewers first, then built-in ones"
    );
    KeyViewerTab hand = import.Tabs[0];
    Check(hand.Name == "My very lo" && hand.Limb == KeyViewerLimb.Hand, "names are cut to ten letters");
    Check(
      import.Tabs[1].Limb == KeyViewerLimb.Foot && import.Tabs[2].Name == "4K",
      "foot viewers and built-in tab names"
    );
    Check(import.SelectedHand == "my-hand" && import.SelectedFoot == "my-foot", "the viewers on screen are known");

    KeyViewerNoteSettings notes = import.Notes;
    Check(
      notes.Speed == 600 && notes.TrackHeight == 250 && notes.Reverse && notes.FadeTop == 40,
      "shared note settings"
    );
    Check(
      notes.ReverseFadeBottom == 60 && notes.DelayedNotes && notes.ShortNoteThresholdMs == 80,
      "short-note settings"
    );
    Check(notes.ShortNoteMinLength == 25 && notes.KeyDisplayDelayMs == 15, "key delay");
    KeyViewerTab foot = import.Tabs[1];
    Check(
      foot.OwnNotes && foot.Notes.Speed == 300 && foot.Notes.TrackHeight == 250,
      "a viewer's own notes start from the shared ones"
    );
    Check(!hand.OwnNotes, "viewers without their own notes follow the shared ones");

    // ElementNote draws by zIndex: J (1), K (2), then D (3).
    Check(
      string.Join(",", hand.Keys.Select(k => k.Binding)) == "LEFT SHIFT+J,K,D",
      "keys drawn back to front: " + string.Join(",", hand.Keys.Select(k => k.Binding))
    );
    KeyViewerKey d = hand.Keys[2];
    Check(d.Id == "key-d" && hand.Keys[1].Id == "my-hand-k2", "ElementNote's ids are kept, missing ones made");
    Check(d.X == 10 && d.Y == 20 && d.Width == 50 && d.Height == 55 && d.Rotation == 15, "place, size and rotation");
    Check(hand.Keys[1].Height == 60 && hand.Keys[1].Hidden, "missing height is 60; hidden keys stay hidden");
    Check(d.DisplayText == "Dee" && d.LayerName == "Left" && d.LimiterExcluded, "label, layer name and key limiter");

    KeyViewerKeyStyle style = d.Style;
    Check(style.IdleBackground == new Color(0x11 / 255f, 0x22 / 255f, 0x33 / 255f, 1), "hex colors");
    Check(style.ActiveBackground == new Color(10 / 255f, 20 / 255f, 30 / 255f, .5f), "rgba colors");
    Check(style.IdleText == new Color(0xAA / 255f, 0xBB / 255f, 0xCC / 255f, 1), "short hex colors");
    Check(
      style.IdleBorder == KeyViewerKeyStyle.DefaultIdleBorder && style.BorderWidth == 3 && style.Radius == 10,
      "ElementNote's fallbacks where nothing is set"
    );
    Check(style.FontSize == 20 && !style.Bold && style.Italic, "letter size, weight and slant");
    Check(style.Font == OverlayFontKey.Create("Pretendard", OverlayFontKey.RegularStyle), "custom fonts by family");
    Check(
      style.IdleImage == "idle.png"
        && style.IdleImageFit == OverlayImageFit.Fit
        && style.ActiveImageFit == OverlayImageFit.Stretch,
      "pictures and their fit"
    );

    KeyViewerNoteStyle note = d.Note;
    Check(note.Gradient && note.GradientTop == Color.red && note.GradientBottom == Color.blue, "gradient notes");
    Check(note.Opacity == 70 && note.OpacityTop == 100 && note.OpacityBottom == 20, "note opacities");
    Check(
      note.Alignment == KeyViewerNoteAlignment.Left && note.BorderSide == KeyViewerNoteBorderSide.Vertical,
      "alignment and border sides"
    );
    Check(
      note.Glow
        && note.GlowOwnColor
        && note.GlowColor == Color.green
        && note.GlowOpacityTop == KeyViewerNoteStyle.SameOpacity,
      "glow"
    );
    Check(
      !hand.Keys[0].Note.GlowOwnColor && hand.Keys[0].Note.Opacity == 90 && hand.Keys[0].Note.Radius == 2,
      "plain notes keep ElementNote's defaults"
    );

    KeyViewerCounterStyle counter = d.Counter;
    Check(
      !counter.Enabled
        && counter.Placement == KeyViewerCounterPlacement.Outside
        && counter.Side == KeyViewerCounterSide.Bottom,
      "count placement"
    );
    Check(
      counter.Arrangement == KeyViewerCounterArrangement.Between
        && counter.Gap == 9
        && counter.FontSize == 12
        && !counter.Bold,
      "count layout"
    );
    Check(counter.IdleFill == new Color(1, 1, 1, 128 / 255f) && counter.ActiveStroke == Color.black, "count colors");
    Check(
      counter.Animated
        && counter.AnimationScale == 1.15f
        && counter.AnimationDurationMs == 360
        && counter.CurveY1 == 1.56f,
      "count animation"
    );
    Check(hand.Keys[0].Counter.SameAs(new KeyViewerCounterStyle()), "a key without count settings takes the defaults");

    KeyViewerGhost ghost = d.Ghost;
    Check(
      ghost.Enabled && ghost.Binding == "F" && ghost.DisplayText == "Eff" && ghost.IsActiveFor(d.Binding),
      "ghost keys"
    );
    Check(
      ghost.Style.IdleTransparent && ghost.Note.Color == new Color(1, 1, 0, 1) && ghost.Note.BorderWidth == 3,
      "ghosts keep their own look"
    );

    KeyViewerStat stat = hand.Stats.Single();
    Check(stat.Kind == KeyViewerStatKind.KpsAverage && stat.Label == "AVG" && stat.Width == 170, "stat boxes");

    string dropped = string.Join(" | ", import.Dropped);
    foreach (string name in new[] { "className", "soundEnabled", "soundPath", "graphPositions", "keyCounters" })
      Check(import.Dropped.Contains(name), name + " is named as dropped: " + dropped);
    Check(
      !import.Dropped.Contains("customCSS") && !import.Dropped.Contains("custom CSS/JS"),
      "unused custom CSS isn't named: " + dropped
    );
  }

  private static void Preset()
  {
    ElementNoteImport import = ElementNoteConverter.FromJson(KeyViewerFixtures.Read("preset-tab.json"));
    Check(
      import.Succeeded && import.Tabs.Count == 1 && import.Notes == null,
      "a single viewer's preset imports without shared notes"
    );
    KeyViewerTab tab = import.Tabs[0];
    Check(tab.Id == "solo" && tab.Name == "Solo", "the preset's viewer");
    Check(tab.Keys[1].Binding == "Q|W", "keys that each count are joined with |");
    KeyViewerKey a = tab.Keys[0];
    Check(a.Style.Bold && a.Style.Font == OverlayFontKey.Create("Cute Font", "Bold"), "fontBold makes the font bold");
    Check(a.Style.ActiveImage == "elementnote-img-1.png", "embedded pictures get a file name");
    Check(
      a.Note.Gradient && a.Note.GradientTop == Color.red && a.Note.GradientBottom == Color.blue,
      "v2 gradients keep their ends"
    );
    Check(tab.Keys[1].Style.IdleImage.Length == 0, "pictures from the web are left out");
    string dropped = string.Join(" | ", import.Dropped);
    Check(import.Dropped.Contains("borderGradient"), "border gradients are named: " + dropped);
    Check(import.Dropped.Contains("pictures from the web"), "web pictures are named: " + dropped);
    Check(
      import.Dropped.Any(d => d.StartsWith("noteGradient")),
      "a sideways three-color gradient is named: " + dropped
    );
    Check(
      !import.Dropped.Contains("graphPositions") && !import.Dropped.Contains("layerGroups"),
      "empty parts aren't named: " + dropped
    );

    ElementNoteImportFile image = import.Files.Single(f => f.Kind == ElementNoteImportFileKind.Image);
    ElementNoteImportFile font = import.Files.Single(f => f.Kind == ElementNoteImportFileKind.Font);
    Check(image.Name == "elementnote-img-1.png" && image.Bytes.Length == 8, "the embedded picture comes along");
    Check(font.Name == "Cute Font.ttf" && font.Bytes.Length == 4, "the embedded font comes along");
  }

  // The reader puts pictures and fonts into Element's folders and leaves files already there.
  private static void Files()
  {
    string root = Path.Combine(Path.GetTempPath(), "element-import-" + System.Guid.NewGuid().ToString("N"));
    try
    {
      Directory.CreateDirectory(root);
      string source = Path.Combine(root, "store-idle.png");
      File.WriteAllBytes(source, new byte[] { 1, 2, 3 });
      string preset = Path.Combine(root, "preset.json");
      File.WriteAllText(
        preset,
        KeyViewerFixtures.Read("preset-tab.json").Replace("https://example.com/key.png", source.Replace("\\", "\\\\"))
      );
      ElementNoteImport import = ElementNoteKeyViewerReader.Read(preset);
      Check(import.Succeeded, "a preset file reads: " + import.Problem);
      Check(import.Tabs[0].Keys[1].Style.IdleImage == "store-idle.png", "a picture on this PC keeps its name");
      string images = Path.Combine(root, "Images");
      string fonts = Path.Combine(root, "Fonts");
      Directory.CreateDirectory(images);
      File.WriteAllBytes(Path.Combine(images, "elementnote-img-1.png"), new byte[] { 9 });
      ElementNoteKeyViewerReader.SaveFiles(import, images, fonts);
      Check(File.ReadAllBytes(Path.Combine(images, "store-idle.png")).Length == 3, "pictures on this PC are copied");
      Check(File.ReadAllBytes(Path.Combine(images, "elementnote-img-1.png")).Length == 1, "a file already there stays");
      Check(File.ReadAllBytes(Path.Combine(fonts, "Cute Font.ttf")).Length == 4, "embedded fonts are written");
      Check(
        ElementNoteKeyViewerReader.Read(Path.Combine(root, "none.json")).Problem == ElementNoteImportProblem.Missing,
        "a missing file says so"
      );
    }
    finally
    {
      Directory.Delete(root, true);
    }
  }

  private static void Problems()
  {
    Check(
      ElementNoteConverter.FromJson("not json").Problem == ElementNoteImportProblem.Unreadable,
      "text that isn't JSON"
    );
    Check(
      ElementNoteConverter.FromJson("[1]").Problem == ElementNoteImportProblem.Unreadable,
      "JSON that isn't an object"
    );
    Check(
      ElementNoteConverter.FromJson("{\"theme\":1}").Problem == ElementNoteImportProblem.NoKeyViewers,
      "JSON without key viewers"
    );
    ElementNoteImport bare = ElementNoteConverter.FromJson("{\"keys\":{\"x\":[\"A\"]}}");
    Check(
      bare.Succeeded && bare.Tabs[0].Keys[0].SameAs(new KeyViewerKey { Id = "x-k0", Binding = "A" }),
      "a key with no position takes ElementNote's defaults"
    );
  }

  private static void Colors()
  {
    Check(ElementNoteColor.TryParse("rgba(255, 0, 0, 0.5)", out Color c) && c == new Color(1, 0, 0, .5f), "rgba");
    Check(
      ElementNoteColor.TryParse("rgb(0 255 0 / 50%)", out c) && c == new Color(0, 1, 0, .5f),
      "space-separated rgb"
    );
    Check(ElementNoteColor.TryParse("#00FF0080", out c) && c == new Color(0, 1, 0, 128 / 255f), "hex with alpha");
    Check(ElementNoteColor.TryParse("transparent", out c) && c == Color.clear, "transparent");
    Check(
      !ElementNoteColor.TryParse("hsl(0, 0%, 0%)", out _) && !ElementNoteColor.TryParse("#12", out _),
      "unknown forms are refused"
    );
  }
}
