using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Element.Application.Mods;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Mods;
using Element.Presentation.Overlay.Values;
using Element.Tests.Support;
using Element.Tests.Support.Fakes;
using ElementKit.Hosting;
using ElementKit.Values;
using static Element.Tests.Support.Assert;

namespace Element.Tests.ElementKit;

// Another mod's values from ElementKit, through Element's overlay: found in
// [Value] fields of [ValueGroup] classes, checked, read once a frame, hidden
// while the mod is off and kept by texts.
internal static class ElementKitTests
{
  // What a mod keeps in static fields; Element finds them and reads them each frame.
  [global::ElementKit.ValueGroup("예시", "Sample")]
  private static class ModFields
  {
    [global::ElementKit.Value("left-keys", "왼손 키", "Left keys", Sample = 3)]
    public static double LeftKeys = double.NaN;

    [global::ElementKit.Value("rest", "남은 시간", "Rest", Sample = 87)]
    public static TimeSpan? Rest;

    [global::ElementKit.Value("pattern", "지금 패턴", "Pattern", Sample = "2 + 2 + 1")]
    public static string Pattern;

    [global::ElementKit.Value("Left Keys", "왼손", "Left", Sample = 1)]
    public static int Spaced;

    [global::ElementKit.Value("left-keys", "왼손 2", "Left 2", Sample = 1)]
    public static float Twice;

    [global::ElementKit.Value("empty", "빈 값", "Empty", Sample = "")]
    public static string NoSample;

    [global::ElementKit.Value("flag", "깃발", "Flag", Sample = 1)]
    public static bool NotAValue;
  }

  // A [Value] in a class with no heading: players couldn't see it, and are told.
  private static class Loose
  {
    [global::ElementKit.Value("loose", "떠돎", "Loose", Sample = 1)]
    public static double Value = double.NaN;
  }

  // A class whose values fail to be made; the rest of the mod still shows.
  [global::ElementKit.ValueGroup("깨짐", "Broken")]
  private static class Broken
  {
    [global::ElementKit.Value("broken", "깨짐", "Broken", Sample = 1)]
    public static double Value = Fail();

    private static double Fail() => throw new InvalidOperationException("no values today");
  }

  // Built with a newer ElementKit than this Element's.
  [global::ElementKit.ValueGroup("미래", "Future", 99)]
  private static class Future
  {
    [global::ElementKit.Value("future", "미래", "Future", Sample = 1)]
    public static double Value = 1;
  }

  private static bool _active = true;

  [Suite("ElementKit values: checked on attach, shown, hidden while off, kept across reloads")]
  public static void Run()
  {
    Reset();
    try
    {
      List<string> reports = Attach();
      ProblemsAreReportedAndSkipped(reports);
      OverlayValues values = new();
      ModValues feed = new(null, _ => { });
      feed.Pump(values);
      AttachedValuesJoinTheDock();
      TheModsNameReachesTheDock(feed, values);
      SetValuesReachTheOverlay(feed, values);
      UnchangedValuesCostNothing(feed, values);
      TurnedOffModsStepAside(feed, values);
      ReloadsAndDetachesKeepTexts(feed, values);
      ANewCanvasGetsEveryValue(feed);
      AnInvalidModIdAddsNothing();
      AFeedFindsItsModsValues();
    }
    finally
    {
      Reset();
    }
  }

  private static List<string> Attach()
  {
    List<string> reports = new();
    KitRegistry.Attach("Sample", typeof(ElementKitTests).Assembly, () => _active, reports.Add);
    return reports;
  }

  private static void ProblemsAreReportedAndSkipped(List<string> reports)
  {
    string all = string.Join(" | ", reports);
    Check(
      reports.Any(r => r.Contains("\"Left Keys\"") && r.Contains("left-keys")),
      "a key texts can't save is explained: " + all
    );
    Check(reports.Any(r => r.Contains("Two values use the key \"left-keys\"")), "a repeated key is explained");
    Check(reports.Any(r => r.Contains("\"empty\"") && r.Contains("example")), "a missing example is explained");
    Check(reports.Any(r => r.Contains("NotAValue") && r.Contains("Boolean")), "a field of another type is explained");
    Check(
      reports.Any(r => r.Contains("Loose.Value") && r.Contains("[ValueGroup(")),
      "a value without a heading says how to show it"
    );
    Check(reports.Any(r => r.Contains("Broken") && r.Contains("no values today")), "a class that fails is named");
    Check(
      reports.Any(r => r.Contains("Future") && r.Contains("ElementKit 99")),
      "values built for a newer Element wait for it"
    );
    Value left = Accepted().SingleOrDefault(value => value.Key == "left-keys");
    Check(left != null && left.FullKey == "Sample/left-keys", "values learn their mod's id");
    Check(
      Accepted().Select(value => value.Key).SequenceEqual(new[] { "left-keys", "rest", "pattern" }),
      "only the faulty values are left out, in the order the fields are written"
    );
  }

  private static IEnumerable<Value> Accepted() =>
    KitRegistry
      .Snapshot.Single(mod => mod.Id == "Sample")
      .Groups.Where(group => group.KoreanName == "예시")
      .SelectMany(group => group.Values)
      .Where(value => value.Accepted);

  private static void AttachedValuesJoinTheDock()
  {
    OverlayValueSection section = OverlayValueCatalog
      .Sections()
      .Single(s => s.Group != null && s.Group.Source == "Sample");
    Check(
      section.Group.Heading.Korean == "예시" && section.Group.Heading.English == "Sample",
      "the group names its heading"
    );
    Check(
      section
        .Values.Select(value => value.Key)
        .SequenceEqual(new[] { "Sample/left-keys", "Sample/rest", "Sample/pattern" }),
      "accepted values are offered in the order they were made"
    );
    Check(
      Definition("Sample/rest").Sample == "1:27" && Definition("Sample/rest").Kind == OverlayValueKind.Time,
      "a time shows m:ss"
    );
    Check(
      Definition("Sample/pattern").Sample == "2 + 2 + 1" && !Definition("Sample/pattern").IsNumeric,
      "words stay words"
    );
  }

  // The dock lists a mod by the name the mod list shows; without one, by its id.
  private static void TheModsNameReachesTheDock(ModValues feed, OverlayValues values)
  {
    Check(SampleGroup().SourceName == "Sample", "a mod with no name of its own goes by its id");
    KitRegistry.Attach("Sample", typeof(ElementKitTests).Assembly, () => _active, _ => { }, "Sample Mod");
    feed.Pump(values);
    Check(SampleGroup().SourceName == "Sample Mod", "a mod's name reaches the dock");
    Check(
      OverlayValueCatalog.Folders().Count(folder => folder.Source == "Sample") == 1
        && OverlayValueCatalog.Folders().Single(folder => folder.Source == "Sample").ModName == "Sample Mod",
      "and names its place there"
    );
  }

  private static OverlayValueGroup SampleGroup() =>
    OverlayValueCatalog.Sections().Single(s => s.Group != null && s.Group.Source == "Sample").Group;

  private static void SetValuesReachTheOverlay(ModValues feed, OverlayValues values)
  {
    OverlayValueId left = Definition("Sample/left-keys").Id;
    Check(!values.TryGet(left, out _), "nothing shows before the mod sets a value");
    ModFields.LeftKeys = 5;
    ModFields.Rest = TimeSpan.FromSeconds(65.4);
    ModFields.Pattern = "<b>2</b> + 1";
    feed.Pump(values);
    Check(
      Text(values, "Sample/left-keys") == "5" && values.TryGetNumber(left, out double number) && number == 5,
      "a number shows"
    );
    Check(Text(values, "Sample/rest") == "1:05", "a time shows as m:ss");
    Check(
      !Text(values, "Sample/pattern").Contains("<b>")
        && Text(values, "Sample/pattern").StartsWith("<noparse><</noparse>b>2"),
      "markup in words is never read"
    );
    Check(
      OverlayVariable.Parse("{Sample/left-keys}*2").TryNumber(values, out double doubled, out _) && doubled == 10,
      "players calculate with it"
    );

    Task.Run(() => ModFields.LeftKeys = 6).Wait();
    feed.Pump(values);
    Check(Text(values, "Sample/left-keys") == "6", "a value set on another thread shows on the next frame");
    ModFields.LeftKeys = double.NaN;
    ModFields.Pattern = null;
    ModFields.Rest = null;
    feed.Pump(values);
    Check(
      !values.TryGet(left, out _)
        && !values.TryGet(Definition("Sample/pattern").Id, out _)
        && !values.TryGet(Definition("Sample/rest").Id, out _),
      "NaN, null and a null time clear the value"
    );
    ModFields.LeftKeys = 6;
    ModFields.Pattern = "<b>2</b> + 1";
    ModFields.Rest = TimeSpan.FromSeconds(65.4);
    feed.Pump(values);
  }

  private static void UnchangedValuesCostNothing(ModValues feed, OverlayValues values)
  {
    values.TakeChanges();
    ModFields.LeftKeys = 6;
    ModFields.Pattern = "<b>2</b> + 1";
    feed.Pump(values);
    Check(values.TakeChanges().IsEmpty, "the same value again redraws nothing");

    for (int i = 0; i < 100; i++)
      feed.Pump(values);
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 10000; i++)
      feed.Pump(values);
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(allocated == 0, "a frame with nothing new allocates nothing (" + allocated + " bytes)");
  }

  private static void TurnedOffModsStepAside(ModValues feed, OverlayValues values)
  {
    OverlayValueId left = Definition("Sample/left-keys").Id;
    _active = false;
    feed.Pump(values);
    Check(
      !Definition("Sample/left-keys").Available && !values.TryGet(left, out _),
      "a turned-off mod's values show nothing"
    );
    Check(OverlayValueCatalog.Sections().All(s => s.Group == null || s.Group.Source != "Sample"), "and leave the dock");
    _active = true;
    feed.Pump(values);
    Check(
      Definition("Sample/left-keys").Available && Text(values, "Sample/left-keys") == "6",
      "turning it on brings the latest value back"
    );
  }

  private static void ReloadsAndDetachesKeepTexts(ModValues feed, OverlayValues values)
  {
    OverlayValueId left = Definition("Sample/left-keys").Id;
    Attach();
    feed.Pump(values);
    Check(
      Definition("Sample/left-keys").Id == left && Text(values, "Sample/left-keys") == "6",
      "a reload keeps the value's place"
    );

    KitRegistry.Detach("Sample");
    feed.Pump(values);
    Check(
      !Definition("Sample/left-keys").Available && !values.TryGet(left, out _),
      "a detached mod's values show nothing"
    );
    Check(OverlayVariable.Parse("{Sample/left-keys}+1").Serialize() == "{Sample/left-keys}+1", "texts keep them");
    Attach();
    feed.Pump(values);
    Check(
      Definition("Sample/left-keys").Available && Definition("Sample/left-keys").Id == left,
      "attaching again brings them back in place"
    );
  }

  private static void ANewCanvasGetsEveryValue(ModValues feed)
  {
    OverlayValues fresh = new();
    feed.Pump(fresh);
    Check(
      Text(fresh, "Sample/left-keys") == "6" && Text(fresh, "Sample/rest") == "1:05",
      "a new canvas shows the latest values"
    );
  }

  private static void AnInvalidModIdAddsNothing()
  {
    List<string> reports = new();
    Check(
      KitRegistry.Attach("2fast", typeof(ElementKitTests).Assembly, () => true, reports.Add) == null,
      "a mod id texts can't save adds nothing"
    );
    Check(reports.Count == 1 && reports[0].Contains("\"2fast\""), "and says why");
  }

  // Given UMM's mods, the feed finds their values itself, and lets them go with their mod.
  private static void AFeedFindsItsModsValues()
  {
    Reset();
    ListedModAssemblies mods = new();
    OverlayValues values = new();
    ModValues feed = new(mods, _ => { });
    mods.Add(new ModAssembly("Sample", typeof(ElementKitTests).Assembly, () => _active, "Sample Mod"));
    ModFields.LeftKeys = 7;
    feed.Pump(values);
    Check(
      Text(values, "Sample/left-keys") == "7" && SampleGroup().SourceName == "Sample Mod",
      "a loaded mod's values show with no call from it"
    );
    mods.Remove("Sample");
    feed.Pump(values);
    Check(!Definition("Sample/left-keys").Available, "and step aside when the mod goes");
  }

  private static OverlayValueDefinition Definition(string key)
  {
    Check(OverlayValueCatalog.TryGet(key, out OverlayValueDefinition definition), key + " is in the catalog");
    return definition;
  }

  private static string Text(OverlayValues values, string key) =>
    values.TryGet(Definition(key).Id, out StringBuilder text) ? text.ToString() : null;

  private static void Reset()
  {
    KitRegistry.Clear();
    OverlayValueCatalog.ForgetExtensions();
    _active = true;
    ModFields.LeftKeys = double.NaN;
    ModFields.Rest = null;
    ModFields.Pattern = null;
  }
}
