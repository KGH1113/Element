using System.Collections.Generic;
using System.Text;
using Element.Application.Settings;
using Element.Configuration;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Defaults;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Values;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.Overlay;

// Times, keys and lists as values; the clock; and storages run by their conditions.
internal static class TimeKeysStorageTests
{
  [Suite("times, keys and lists save, compare and look up; the clock follows renders; storages keep and change")]
  public static void Run()
  {
    PiecesSaveAndRead();
    TimesAreNumbers();
    KeysAndListsCompare();
    ClockMovesOnceAFrameAndFollowsRenders();
    StoragesStartRunAndWatch();
    StoragesOfEveryType();
    OldCombosGrowOnce();
    NewStoragesStartFromTheirType();
  }

  private static void PiecesSaveAndRead()
  {
    string[] saved =
    {
      "time(\"14:30:00\")",
      "key(\"K\")",
      "list(key(\"D\");key(\"K\");3;\"Perfect\")",
      "has({pressed-keys};key(\"K\"))",
      "timetext({clock})",
      "{clock}-time(\"0:01\")",
    };
    foreach (string text in saved)
      Check(
        OverlayVariable.Parse(text).Serialize() == text,
        "saves as read: " + text + " → " + OverlayVariable.Parse(text).Serialize()
      );
    Check(OverlayVariable.Parse("count(list(1;2;3))").TryNumber(new OverlayVariableTests_Numbers(), out double three, out _) && three == 3, "개수 counts a list's items");
  }

  private static void TimesAreNumbers()
  {
    Check(OverlayTimes.TryParse("14:30:00", out double day) && day == 52200, "hours, minutes and seconds");
    Check(OverlayTimes.TryParse("1:27.5", out double song) && song == 87.5, "minutes and seconds with decimals");
    Check(!OverlayTimes.TryParse("1.5:00", out _), "only the seconds take decimals");
    Check(new StringBuilder().AppendClock(52325.9).ToString() == "14:32:05", "written as the time of day, cut to the second");
    Check(new StringBuilder().AppendClock(86400 + 5).ToString() == "00:00:05", "past midnight it reads the next day");
    OverlayVariableTests_Numbers numbers = new();
    OverlayVariable calculation = OverlayVariable.Parse("time(\"1:00\")*2+1");
    Check(calculation.TryNumber(numbers, out double result, out _) && result == 121, "a time is its seconds in a calculation");
    Check(
      OverlayVariableTypes.Fits(OverlayValueType.Number, OverlayValueType.Time)
        && OverlayVariableTypes.Fits(OverlayValueType.Time, OverlayValueType.Number),
      "a time goes where a number does, and a number where a time does"
    );
  }

  private static void KeysAndListsCompare()
  {
    OverlayValues values = new();
    OverlayDatum held = new();
    held.SetList();
    held.AddItem().SetWords(OverlayValueType.Key, "D");
    held.AddItem().SetWords(OverlayValueType.Key, "K");
    values.SetDatum(OverlayValueId.PressedKeys, held, new StringBuilder("D K"), 2);
    Check(Bool("has({pressed-keys};key(\"K\"))", values), "the keys held include K");
    Check(!Bool("has({pressed-keys};key(\"J\"))", values), "and not J");
    Check(Bool("has(list(1;2;3);2)", values), "a list typed out holds its items");
    Check(Bool("has(list(\"Perfect\";\"Miss\");\" miss \")", values), "words are looked up as a comparison sees them");
    Check(Bool("key(\"K\")=key(\"K\")", values) && !Bool("key(\"K\")=key(\"J\")", values), "keys compare by being the same");
    Check(Bool("list(1;2)=list(1;2)", values), "lists compare item by item");
    StringBuilder words = new();
    Check(
      OverlayVariableEvaluator.TryAppendText(words, OverlayVariable.Parse("timetext(time(\"14:30:00\"))"), values)
        && words.ToString() == "14:30:00",
      "시각 쓰기 writes HH:MM:SS"
    );
  }

  private static void ClockMovesOnceAFrameAndFollowsRenders()
  {
    OverlayClock clock = new();
    Check(clock.Advance(1, 100, 52200, 0) && clock.Now == 52200, "it starts at the time of day");
    Check(!clock.Advance(1, 100.5, 52200.5, 0), "once a frame, however often it is asked");
    clock.Advance(2, 100.5, 52200.5, 0);
    Check(clock.Now == 52200.5 && clock.FrameTime == .5, "it follows the steady stopwatch, and says how long the frame took");
    clock.Advance(3, 110, 52210, 60);
    Check(System.Math.Abs(clock.Now - (52200.5 + 1d / 60)) < 1e-9, "a render moves it one of its frames, however long that took");
    Check(System.Math.Abs(clock.FrameTime - 1d / 60) < 1e-12, "and the frame time is one of the render's frames");
    clock.Advance(4, 111, 52211, 0);
    Check(clock.Now == 52211 && clock.FrameTime == 0, "after the render it goes back to the wall");
  }

  private static void StoragesStartRunAndWatch()
  {
    OverlayValues values = new();
    OverlayStorages storages = new(values);
    OverlayLayoutSettings layout = new() { Id = "combo/title" };
    layout.Storages.Add(
      new OverlayStorageSettings
      {
        Key = "xp",
        Name = "XP 콤보",
        Initial = "0",
        Rules =
        {
          new OverlayStorageRule
          {
            When = "all(changed({hit-count}))",
            Value = "if(all({last-hit}=\"Pure Perfect\");{@combo/title|xp}+1;0)",
          },
        },
      }
    );
    storages.Configure(new List<OverlayLayoutSettings> { layout });
    Check(
      OverlayValueCatalog.TryGet("@combo/title|xp", out OverlayValueDefinition xp) && xp.IsStorage && xp.KoreanName == "XP 콤보",
      "a storage is a value, by its element and its key"
    );
    Check(values.TryGetNumber(xp.Id, out double start) && start == 0, "it starts at its first value");
    Hit(values, storages, "Pure Perfect", 1);
    Hit(values, storages, "Pure Perfect", 2);
    Check(values.TryGetNumber(xp.Id, out double two) && two == 2, "each hit counts once, also two of the same in a row");
    storages.Step();
    Check(values.TryGetNumber(xp.Id, out double still) && still == 2, "a frame with no hit changes nothing");
    Hit(values, storages, "Perfect −", 3);
    Check(values.TryGetNumber(xp.Id, out double broken) && broken == 0, "another judgment starts it over");
    values.Settle();
    values.Set(OverlayValueId.HitCount, new StringBuilder("0"), 0);
    storages.Step();
    Check(values.TryGetNumber(xp.Id, out double fresh) && fresh == 0, "a level start puts it back, and is no change");
    storages.Configure(new List<OverlayLayoutSettings>());
    Check(
      OverlayValueCatalog.TryGet("@combo/title|xp", out OverlayValueDefinition gone) && !gone.Available,
      "a storage deleted keeps its name, showing nothing"
    );
    OverlayValueCatalog.ForgetExtensions();
  }

  private static void StoragesOfEveryType()
  {
    OverlayValues values = new();
    OverlayStorages storages = new(values);
    OverlayLayoutSettings layout = new() { Id = "e" };
    layout.Storages.Add(new OverlayStorageSettings { Key = "k", Initial = "key(\"J\")" });
    layout.Storages.Add(new OverlayStorageSettings { Key = "l", Initial = "list(1;2)" });
    layout.Storages.Add(new OverlayStorageSettings { Key = "t", Initial = "time(\"1:00\")" });
    storages.Configure(new List<OverlayLayoutSettings> { layout });
    Check(Bool("{@e|k}=key(\"J\")", values), "a storage holding a key compares as a key");
    Check(Bool("has({@e|l};2)", values), "a storage holding a list is looked up");
    Check(
      OverlayValueCatalog.TryGet("@e|t", out OverlayValueDefinition time)
        && OverlayVariableTypes.TypeOf(OverlayPiece.ValuePiece(time.Id)) == OverlayValueType.Time,
      "a storage takes its first value's type"
    );
    Check(OverlayVariable.Parse("{@e|t}*2").TryNumber(values, out double twice, out _) && twice == 120, "and calculates");
    OverlayValueCatalog.ForgetExtensions();
  }

  // Settings from before 1.1 get the built-ins added in today's form, and the combos that always grew are marked
  // to grow; the combo added already grows by its storage, so it keeps one storage and one growth.
  private static void OldCombosGrowOnce()
  {
    ElementSettings old = new() { SettingsVersion = 0, OverlayLayouts = new List<OverlayLayoutSettings>() };
    SettingsMigrator.Migrate(old);
    OverlayLayoutSettings combo = old.OverlayLayouts.Find(layout => layout.Id == OverlayElementDefaults.ComboId);
    Check(combo != null && combo.Storages.Count == 1, "a combo added by an update has one storage: " + combo?.Storages.Count);
    OverlayTextRun number = combo.Text.Runs.Find(run => run.IsValue);
    Check(
      !number.Animate && number.SizeFormula.Split(new[] { "map(" }, System.StringSplitOptions.None).Length == 3,
      "and grows once: " + number.SizeFormula
    );
  }

  // A storage made from its type starts from that type's first value, read back as that type.
  private static void NewStoragesStartFromTheirType()
  {
    foreach (OverlayValueType type in OverlayStorageTypes.Offered)
    {
      OverlayStorageSettings storage = new() { Type = OverlayStorageTypes.Name(type), Initial = OverlayStorageTypes.Initial(type) };
      Check(OverlayStorageTypes.Of(storage) == type, "a storage keeps its type by name: " + type);
      OverlayVariable first = OverlayVariable.Parse(storage.Initial);
      Check(
        storage.Initial.Length == 0 || OverlayVariableTypes.Check(first, type) == null,
        "its first value is of its type: " + type + " " + storage.Initial
      );
    }
    OverlayVariable empty = OverlayVariable.Parse(OverlayStorageTypes.Initial(OverlayValueType.List));
    Check(empty.Count == 1 && empty[0].Kind == OverlayPieceKind.Function && empty[0].Slots.Length == 0,
      "an empty list is read back with no items: " + empty.Serialize());
    Check(OverlayStorageTypes.Of(new OverlayStorageSettings { Initial = "time(\"1:00\")" }) == OverlayValueType.Time,
      "a storage kept without its type takes its first value's");
  }

  private static void Hit(OverlayValues values, OverlayStorages storages, string judgment, int count)
  {
    values.Set(OverlayValueId.LastHit, judgment);
    values.Set(OverlayValueId.HitCount, new StringBuilder(count.ToString()), count);
    storages.Step();
  }

  private static bool Bool(string formula, IOverlayNumberSource source) =>
    OverlayVariable.Parse(formula).TryBool(source, out bool value) && value;

  private sealed class OverlayVariableTests_Numbers : Dictionary<OverlayValueId, double>, IOverlayNumberSource
  {
    public bool TryGetNumber(OverlayValueId id, out double number) => TryGetValue(id, out number);
  }
}
