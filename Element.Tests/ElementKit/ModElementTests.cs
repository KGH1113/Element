using System;
using System.Collections.Generic;
using System.Linq;
using Element.Application.Mods;
using Element.Configuration;
using Element.Configuration.Overlay;
using Element.Domain.Layout;
using Element.Infrastructure.Mods;
using Element.Presentation.Overlay.Mods;
using Element.Tests.Support;
using Element.Tests.Support.Fakes;
using ElementKit;
using ElementKit.Hosting;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.ElementKit;

// Overlay elements other mods draw: found by Element in a mod's assembly with
// no call from the mod, checked, offered while their mod is on, and their
// settings kept through undo, saving and a missing mod.
internal static class ModElementTests
{
  private const string ModId = "Bars";

  // A base of the mod's own, with nothing to change and a body of one word; left alone.
  internal abstract class Base : OverlayElement<object>
  {
    protected override ElementUI.View Body(ElementContext<object> element) => ElementUI.UI.Text("bars");
  }

  [global::ElementKit.Element("bars", "막대", "Bars")]
  internal sealed class Bars : Base { }

  [global::ElementKit.Element("bars", "또 막대", "Bars again")]
  internal sealed class Twin : Base { }

  [global::ElementKit.Element("Bad Key", "나쁨", "Bad")]
  internal sealed class BadKey : Base { }

  [global::ElementKit.Element("unnamed", "", "")]
  internal sealed class Unnamed : Base { }

  [global::ElementKit.Element("needs-argument", "인자", "Argument")]
  internal sealed class NeedsArgument : Base
  {
    public NeedsArgument(int size) => _ = size;
  }

  [global::ElementKit.Element("throws", "실패", "Throws")]
  internal sealed class Throws : Base
  {
    public Throws() => throw new InvalidOperationException("no element today");
  }

  [Serializable]
  internal sealed class ScreenSettings
  {
    public int Width = 3;
  }

  // An element whose body reads its settings and an editing screen, both written with ElementUI.
  [global::ElementKit.Element("screen", "화면", "Screen", Scales = true, ScreenSurface = true)]
  internal sealed class WithScreen : OverlayElement<ScreenSettings>
  {
    public ElementContext<ScreenSettings> Seen;
    public bool UseEditorParts;

    protected override ElementUI.View Body(ElementContext<ScreenSettings> element)
    {
      Seen = element;
      return ElementUI.UI.Text(element.L("화면", "Screen"));
    }

    protected override ElementUI.View Toolbar(EditorViewModel<ScreenSettings> vm) =>
      UseEditorParts ? EditorParts.FontPicker("Font", default) : ElementUI.UI.Text(vm.L("너비", "Width"));

    protected override ElementUI.View Editor(EditorViewModel<ScreenSettings> vm) =>
      ElementUI.UI.Text(vm.L("화면", "Screen"));
  }

  // Not offered, and said so.
  internal sealed class Unmarked : Base { }

  // Built with a newer ElementKit: found, said so, and not offered until Element is updated.
  [global::ElementKit.Element("future", "미래", "Future", 99)]
  internal sealed class ZFuture : Base { }

  private static bool _active = true;

  [Suite("ElementKit elements: found without a call, checked, offered while on, settings kept")]
  public static void Run()
  {
    _active = true;
    ElementsAreFoundAndChecked();
    InstancesAreMadeAndTheirFailuresKept();
    BodiesReadTheirElement();
    BodiesPollTheirMod();
    ScreenPlacementChangesOnlyWhenNeeded();
    OnlyElementReachesUgui();
    PaintsFollowTheHighlight();
    TheCatalogFollowsTheMods();
    OnlyKitModsAreRead();
    SettingsAreKeptThroughUndoAndSaving();
  }

  private static void ElementsAreFoundAndChecked()
  {
    List<string> reports = new();
    List<ElementClass> found = ElementClasses.Find(ModId, typeof(ModElementTests).Assembly, reports.Add);
    string all = string.Join(" | ", reports);
    Check(
      found
        .Select(type => type.FullKey)
        .SequenceEqual(new[] { "Bars/bars", "Bars/combo", "Bars/throws", "Bars/screen", "Bars/future" }),
      "only well-made elements are offered: " + string.Join(",", found.Select(type => type.FullKey)) + " / " + all
    );
    Check(found[0].Type == typeof(Bars) && found[0].Info.KoreanName == "막대", "an element keeps its class and names");
    Check(
      reports.Any(r => r.Contains("\"Bad Key\"") && r.Contains("hand-bars")),
      "a key layouts can't keep is explained"
    );
    Check(reports.Any(r => r.Contains("Twin") && r.Contains("\"bars\"")), "a repeated key is explained");
    Check(reports.Any(r => r.Contains("Unnamed") && r.Contains("Korean and English")), "a missing name is explained");
    Check(
      reports.Any(r => r.Contains("NeedsArgument") && r.Contains("constructor that takes nothing")),
      "a class Element can't make is explained"
    );
    Check(
      reports.Any(r => r.Contains("Unmarked") && r.Contains("[Element(")),
      "an unmarked element says how to offer it"
    );
    Check(reports.All(r => !r.Contains("+Base")), "an abstract base of the mod's own is left alone");
    Check(
      reports.Any(r => r.Contains("ZFuture") && r.Contains("ElementKit 99")) && found.Last().NeedsNewerElement,
      "an element built for a newer Element says so"
    );
    Check(
      reports.All(r => !r.Contains("+Bars ") && !r.Contains("+WithScreen") && !r.Contains("+Throws ")),
      "elements Element can offer are offered without a word"
    );
    Check(
      ElementClasses.Find("bad id!", typeof(ModElementTests).Assembly, reports.Add).Count == 0,
      "a mod id layouts can't keep offers nothing"
    );
  }

  private static void InstancesAreMadeAndTheirFailuresKept()
  {
    List<ElementClass> found = ElementClasses.Find(ModId, typeof(ModElementTests).Assembly, _ => { });
    OverlayElement bars = found.Single(type => type.Info.Key == "bars").Create(out Exception none);
    Check(bars is Bars && none == null, "Element makes an instance per placed element");
    bars.RunLoad("{\"groups\":12}");
    Check(bars.RunSave() == "", "an element with nothing to change saves nothing");
    Check(bars.RunBody() != null, "and still has a body");
    Check(
      bars.RunEditor(true, out ElementUI.ViewModel noModel) == null && noModel == null,
      "an element without Editor has no editing screen"
    );
    Check(bars.RunToolbar(true, out noModel) == null && noModel == null, "a toolbar is optional");
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 10000; i++)
      bars.RunToolbar(true, out _);
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(allocated == 0, $"keeping an element without a toolbar selected allocated {allocated} bytes");
    ElementClass typeWithScreen = found.Single(type => type.Info.Key == "screen");
    Check(typeWithScreen.Info.Scales && !found[0].Info.Scales, "only elements that opt in get scale handles");
    Check(
      typeWithScreen.HasEditor && typeWithScreen.HasToolbar && !found[0].HasEditor && !found[0].HasToolbar,
      "an element has an editing screen and a toolbar only when its class writes them"
    );
    WithScreen withScreen = (WithScreen)typeWithScreen.Create(out _);
    Check(
      withScreen.RunToolbar(true, out ElementUI.ViewModel toolbar) != null
        && toolbar is EditorViewModel<ScreenSettings> controls
        && controls.Settings == withScreen.Settings
        && controls.Korean,
      "a toolbar edits the placed element's own settings in the player's language"
    );
    toolbar.Dispose();
    withScreen.UseEditorParts = true;
    try
    {
      withScreen.RunToolbar(false, out _);
      Check(false, "a toolbar cannot open a picker from the editing screen");
    }
    catch (InvalidOperationException errorFromPicker)
    {
      Check(errorFromPicker.Message.Contains("OverlayElement<T>.Editor"), "the error says where EditorParts work");
    }
    ElementUI.View screen = withScreen.RunEditor(false, out ElementUI.ViewModel model);
    Check(
      screen != null
        && model is EditorViewModel<ScreenSettings> editor
        && editor.Settings == withScreen.Settings
        && editor.L("화면", "Screen") == "Screen",
      "Editor's screen reads the element's own settings, in the player's language"
    );
    model.Dispose();
    OverlayElement failed = found.Single(type => type.Info.Key == "throws").Create(out Exception error);
    Check(
      failed == null && error is InvalidOperationException && error.Message == "no element today",
      "a constructor's own failure is kept, unwrapped"
    );

    List<string> warned = new();
    ModElements types = new(new ListedModAssemblies(), warned.Add);
    ElementClass throws = found.Single(type => type.Info.Key == "throws");
    types.Failed(throws, "drawing", error);
    types.Failed(throws, "drawing", error);
    Check(
      warned.Count == 1
        && warned[0].Contains("[Bars]")
        && warned[0].Contains("Throws")
        && warned[0].Contains("no element today"),
      "a failure is logged once, naming the mod"
    );
  }

  private static void BodiesReadTheirElement()
  {
    WithScreen element = (WithScreen)
      ElementClasses
        .Find(ModId, typeof(ModElementTests).Assembly, _ => { })
        .Single(type => type.Info.Key == "screen")
        .Create(out _);
    element.RunLoad(null);
    element.RunShow(true, false);
    Check(element.RunBody() != null && element.Seen != null, "Element builds the body with the element's context");
    ElementContext<ScreenSettings> seen = element.Seen;
    Check(
      seen.IsPreview && !seen.Korean && seen.L("화면", "Screen") == "Screen",
      "the body reads where it shows, in the player's language"
    );
    ScreenSettings before = seen.Settings;
    Check(before.Width == 3, "a new element's body reads the defaults");
    element.RunLoad(null);
    Check(
      !ReferenceEquals(before, seen.Settings),
      "after undo or Cancel the body reads the settings Element loaded last"
    );
    element.RunShow(false, true);
    Check(!seen.IsPreview && seen.Korean, "in the game, and in Korean");
    Check(element.RunBody() != null, "a body is built again whenever Element draws the element anew");
  }

  // A mod's plain state, as an element reads it once a frame.
  private static int _combo;

  [global::ElementKit.Element("combo", "콤보", "Combo")]
  internal sealed class Combo : OverlayElement<object>
  {
    public Polled<int> Read;

    protected override ElementUI.View Body(ElementContext<object> element)
    {
      Read = element.Poll(() => _combo);
      return ElementUI.UI.Text("combo");
    }
  }

  private static void BodiesPollTheirMod()
  {
    _combo = 3;
    Combo element = new();
    element.RunBody();
    Polled<int> first = element.Read;
    Check(first.Value == 3, "a poll reads the mod's state when the body is built");
    _combo = 5;
    Check(first.Value == 3, "and keeps it until Element reads again");
    element.RunPolls();
    Check(first.Value == 5, "Element reads it once a frame while the element shows");
    element.RunBody();
    _combo = 7;
    element.RunPolls();
    Check(first.Value == 5 && element.Read.Value == 7, "a new body polls on its own; the old one's polls are dropped");
  }

  private sealed class SurfaceReader : ElementUI.ViewModel
  {
    public int Reads;
    public readonly ElementUI.Computed<float> Width;

    public SurfaceReader(ElementContext<ScreenSettings> context) => Width = Computed(() => Read(context.ScreenRect));

    [ElementUI.Pure]
    private float Read(Rect rect)
    {
      Reads++;
      return rect.width;
    }
  }

  private static void ScreenPlacementChangesOnlyWhenNeeded()
  {
    List<ElementClass> found = ElementClasses.Find(ModId, typeof(ModElementTests).Assembly, _ => { });
    Check(
      found.Single(t => t.Type == typeof(WithScreen)).Info.ScreenSurface && !found[0].Info.ScreenSurface,
      "only the requested element gets a screen layer"
    );
    WithScreen element = new();
    element.RunBody();
    ElementContext<ScreenSettings> context = element.Seen;
    Check(!context.Shown && context.Covers.Count == 0 && context.ScreenRect.width == 0, "a body starts hidden");
    ScreenSurfaceState surface = element.Surface = new();
    Rect bounds = new(30, 20, 140, 60);
    List<Rect> covers = new() { new Rect(50, 31, 21, 10) };
    Check(
      surface.Update(bounds, true, covers) && context.Shown && context.ScreenRect.Equals(bounds),
      "placement reaches the body"
    );
    using SurfaceReader reader = new(context);
    Check(reader.Width.Value == 140, "an expression sees the screen width");
    int reads = reader.Reads;
    IReadOnlyList<Rect> first = context.Covers;
    Check(!surface.Update(bounds, true, covers), "a repeated placement stays quiet");
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 10000; i++)
      surface.Update(bounds, true, covers);
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(allocated == 0, $"quiet screen placements allocated {allocated} bytes");
    Check(
      reader.Width.Value == 140 && reader.Reads == reads && ReferenceEquals(first, context.Covers),
      "quiet frames keep the same covers and do not wake readers"
    );
    covers[0] = new Rect(51, 31, 21, 10);
    Check(
      surface.Update(bounds, true, covers) && first[0].x == 50 && context.Covers[0].x == 51,
      "a moved cover replaces the snapshot"
    );
    Check(reader.Width.Value == 140 && reader.Reads == reads, "changing covers leaves screen position readers alone");
    bounds.width = 210;
    Check(
      surface.Update(bounds, true, null) && reader.Width.Value == 210 && reader.Reads > reads,
      "a resize wakes readers"
    );
    Check(
      surface.Update(bounds, false, null)
        && !context.Shown
        && context.Covers.Count == 0
        && !surface.Update(bounds, false, null),
      "hiding clears covers and reports only once"
    );
  }

  private static void OnlyElementReachesUgui()
  {
    Check(
      ModBodyPanel.IsTrusted(typeof(ModBodyPanel).Assembly)
        && ModBodyPanel.IsTrusted(typeof(OverlayElement).Assembly)
        && ModBodyPanel.IsTrusted(typeof(ElementUI.UI).Assembly),
      "Element, ElementKit and ElementUI draw the parts of a mod's body"
    );
    Check(
      !ModBodyPanel.IsTrusted(typeof(ModElementTests).Assembly) && !ModBodyPanel.IsTrusted(null),
      "a mod's own code can't reach UGUI there"
    );
  }

  private static void PaintsFollowTheHighlight()
  {
    Color before = KitTheme.Current.Highlight;
    try
    {
      KitTheme.Current.SetHighlight(new Color(.2f, .4f, .6f));
      Color highlight = Painting.Solid(Paint.HighlightColor(.5f));
      Check(
        highlight == new Color(.2f, .4f, .6f, .5f),
        "a paint that follows the highlight takes it, with its own opacity"
      );
      Check(Painting.Solid(Paint.Solid(Color.green)) == Color.green, "a color of its own stays");
      Check(Painting.Solid(null) == Color.white, "no paint is white");
    }
    finally
    {
      KitTheme.Current.SetHighlight(before);
    }
  }

  private static void TheCatalogFollowsTheMods()
  {
    ListedModAssemblies mods = new();
    ModElements types = new(mods, _ => { });
    types.Refresh();
    Check(
      types.Offered.Count == 0 && types.Find("Bars/bars") == null,
      "nothing is offered before a mod declares elements"
    );
    mods.Add(new ModAssembly(ModId, typeof(ModElementTests).Assembly, () => _active));
    types.Refresh();
    Check(types.Find("Bars/bars")?.Type == typeof(Bars) && types.Offered.Count == 4, "a mod that loads later is found");
    Check(
      types.Find("Bars/future") == null && types.NeedsNewerElement("Bars/future"),
      "an element built for a newer Element isn't offered, and its place says why"
    );
    int version = types.Version;
    types.Refresh();
    Check(types.Version == version, "nothing new changes nothing");
    _active = false;
    types.Refresh();
    Check(
      types.Find("Bars/bars") == null && types.IsTurnedOff("Bars/bars") && types.Offered.Count == 0,
      "a turned-off mod's elements step aside"
    );
    _active = true;
    types.Refresh();
    Check(types.Find("Bars/bars") != null && types.Version > version, "turning it on brings them back");
    mods.Remove(ModId);
    types.Refresh();
    Check(
      types.Find("Bars/bars") == null && !types.IsTurnedOff("Bars/bars"),
      "an unloaded mod's elements are gone, not off"
    );
  }

  private static void OnlyKitModsAreRead()
  {
    Check(
      ElementClasses.UsesKit(typeof(Bars).Assembly) && !ElementClasses.UsesKit(typeof(string).Assembly),
      "only mods built against ElementKit are read"
    );
  }

  private static void SettingsAreKeptThroughUndoAndSaving()
  {
    OverlayLayoutSettings element = new()
    {
      Id = "mod:1",
      TemplateId = "Bars/bars",
      Mod = new OverlayModSettings
      {
        Data = "{\"groups\":16}",
        Width = 480,
        Height = 96,
      },
    };
    List<OverlayLayoutSettings> layouts = new() { element };
    LayoutHistory history = new();
    history.Reset(layouts);
    element.Mod.Data = "{\"groups\":32}";
    history.Commit(layouts);
    Check(history.CanUndo, "a settings change is its own undo step");
    history.Undo(layouts);
    Check(layouts[0].Mod.Data == "{\"groups\":16}", "undo brings the settings back");
    history.Redo(layouts);
    Check(layouts[0].Mod.Data == "{\"groups\":32}", "and redo takes them forward");

    OverlayLayoutSettings drawnAgain = layouts[0].Clone();
    drawnAgain.Mod.Width = 500;
    drawnAgain.Mod.KoreanName = "다른 이름";
    Check(drawnAgain.SameAs(layouts[0]), "the size and names it last drew with are not an edit");

    ElementSettings copy = SettingsXml.Clone(new ElementSettings { OverlayLayouts = layouts });
    OverlayLayoutSettings saved = copy.OverlayLayouts.Single();
    Check(
      saved.TemplateId == "Bars/bars" && saved.Mod.Data == "{\"groups\":32}" && saved.Mod.Width == 480,
      "settings survive saving, as profiles and Settings.xml do"
    );
    Check(
      OverlayElementKinds.IsMod(saved.TemplateId) && OverlayElementKinds.ModOf(saved.TemplateId) == ModId,
      "a saved element names the mod that draws it"
    );
    Check(
      !OverlayElementKinds.IsMod(OverlayElementKinds.Text) && !OverlayElementKinds.IsMod(""),
      "Element's own kinds are not mods'"
    );
  }
}
