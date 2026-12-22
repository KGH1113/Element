using System.Collections.Generic;
using System.Text;
using Element.Application.Settings;
using Element.Configuration;
using Element.Configuration.Overlay;
using Element.Domain.Layout;
using Element.Domain.Overlay.Defaults;
using Element.Domain.Overlay.Gradient;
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
    SharedStorageHistoryAndUsage();
    StoredTypesSurviveReload();
    ReusedSnapshotStrings();
    ChangedOutsideStorage();
    PreviousValues();
    PreviousInStorage();
    RemainderOnTheKeypad();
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
    Check(
      OverlayVariable.Parse("count(list(1;2;3))").TryNumber(new OverlayVariableTests_Numbers(), out double three, out _)
        && three == 3,
      "개수 counts a list's items"
    );
  }

  private static void TimesAreNumbers()
  {
    Check(OverlayTimes.TryParse("14:30:00", out double day) && day == 52200, "hours, minutes and seconds");
    Check(OverlayTimes.TryParse("1:27.5", out double song) && song == 87.5, "minutes and seconds with decimals");
    Check(!OverlayTimes.TryParse("1.5:00", out _), "only the seconds take decimals");
    Check(
      new StringBuilder().AppendClock(52325.9).ToString() == "14:32:05",
      "written as the time of day, cut to the second"
    );
    Check(new StringBuilder().AppendClock(86400 + 5).ToString() == "00:00:05", "past midnight it reads the next day");
    OverlayVariableTests_Numbers numbers = new();
    OverlayVariable calculation = OverlayVariable.Parse("time(\"1:00\")*2+1");
    Check(
      calculation.TryNumber(numbers, out double result, out _) && result == 121,
      "a time is its seconds in a calculation"
    );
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
    Check(
      Bool("key(\"K\")=key(\"K\")", values) && !Bool("key(\"K\")=key(\"J\")", values),
      "keys compare by being the same"
    );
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
    Check(
      clock.Now == 52200.5 && clock.FrameTime == .5,
      "it follows the steady stopwatch, and says how long the frame took"
    );
    clock.Advance(3, 110, 52210, 60);
    Check(
      System.Math.Abs(clock.Now - (52200.5 + 1d / 60)) < 1e-9,
      "a render moves it one of its frames, however long that took"
    );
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
    List<OverlayStorageSettings> entries = new();
    OverlayElementMigration.CollectStorages(new() { layout }, entries);
    storages.Configure(entries);
    Check(
      OverlayValueCatalog.TryGet("@combo/title|xp", out OverlayValueDefinition xp)
        && xp.IsStorage
        && xp.GivenName?.Korean == "XP 콤보",
      "a storage is a value, by its element and its key"
    );
    Check(values.TryGetNumber(xp.Id, out double start) && start == 0, "it starts at its first value");
    storages.MarkSaved();
    storages.Step();
    Check(!storages.HasUnsavedValues, "a quiet frame needs no disk write");
    Hit(values, storages, "XPerfect", 1);
    Check(storages.HasUnsavedValues && entries[0].Current.Number == 1, "a changed result is ready for the next save");
    Hit(values, storages, "XPerfect", 2);
    Check(
      values.TryGetNumber(xp.Id, out double two) && two == 2,
      "each hit counts once, also two of the same in a row"
    );
    storages.MarkSaved();
    storages.Step();
    Check(!storages.HasUnsavedValues, "a saved value stays clean");
    Check(values.TryGetNumber(xp.Id, out double still) && still == 2, "a frame with no hit changes nothing");
    ElementSettings loaded = SettingsXml.Clone(new ElementSettings { OverlayStorages = entries });
    values = new OverlayValues();
    storages = new OverlayStorages(values);
    storages.Configure(loaded.OverlayStorages);
    Check(
      values.TryGetNumber(xp.Id, out double reloaded) && reloaded == 2 && !storages.HasUnsavedValues,
      "fresh runtime restores the last value from settings XML without dirtying it"
    );
    Hit(values, storages, "XPerfect", 1);
    Check(
      values.TryGetNumber(xp.Id, out double resumed) && resumed == 3 && entries[0].Current.Number == 2,
      "the restored rule resumes from the saved count, independent of the old session"
    );
    Hit(values, storages, "Perfect −", 2);
    Check(values.TryGetNumber(xp.Id, out double broken) && broken == 0, "another judgment starts it over");
    Hit(values, storages, "XPerfect", 3);
    values.Settle();
    values.Set(OverlayValueId.HitCount, new StringBuilder("0"), 0);
    storages.Step();
    Check(
      values.TryGetNumber(xp.Id, out double fresh) && fresh == 1,
      "a level start preserves the current value and is no change"
    );
    storages.Configure(new());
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
    List<OverlayStorageSettings> entries = new();
    OverlayElementMigration.CollectStorages(new() { layout }, entries);
    storages.Configure(entries);
    Check(Bool("{@e|k}=key(\"J\")", values), "a storage holding a key compares as a key");
    Check(Bool("has({@e|l};2)", values), "a storage holding a list is looked up");
    Check(
      OverlayValueCatalog.TryGet("@e|t", out OverlayValueDefinition time)
        && OverlayVariableTypes.TypeOf(OverlayPiece.ValuePiece(time.Id)) == OverlayValueType.Time,
      "a storage takes its first value's type"
    );
    Check(
      OverlayVariable.Parse("{@e|t}*2").TryNumber(values, out double twice, out _) && twice == 120,
      "and calculates"
    );
    OverlayValueCatalog.ForgetExtensions();
  }

  // Settings from before 1.1 get the built-ins added in today's form, and the combos that always grew are marked
  // to grow; the combo added already grows by its storage, so it keeps one storage and one growth.
  private static void OldCombosGrowOnce()
  {
    ElementSettings old = new() { SettingsVersion = 0, OverlayLayouts = new List<OverlayLayoutSettings>() };
    SettingsMigrator.Migrate(old);
    OverlayLayoutSettings combo = old.OverlayLayouts.Find(layout => layout.Id == OverlayElementDefaults.ComboId);
    Check(combo != null && combo.Storages.Count == 0 && old.OverlayStorages.Count == 1, "the combo storage is global");
    OverlayTextRun number = combo.Text.Runs.Find(run => run.IsValue);
    Check(
      !number.Animate
        && !number.SizeFormula.Contains("map(")
        && number.SizeFormula.Split(new[] { "0.3846" }, System.StringSplitOptions.None).Length == 2,
      "and grows once: " + number.SizeFormula
    );
    OverlayValues values = new();
    OverlayStorages runtime = new(values);
    old.OverlayStorages[0].Current = new() { Type = "time", Number = 60 };
    runtime.Configure(old.OverlayStorages);
    OverlayVariable size = OverlayVariable.Parse(number.SizeFormula);
    double At(double seconds)
    {
      values.Set(OverlayValueId.Clock, new StringBuilder("now"), seconds);
      Check(size.TryNumber(values, out double value, out _), "the default size formula computes");
      return value;
    }
    double normal = At(61);
    Check(
      normal > 0 && At(60) > normal * 1.38 && At(60.25) > normal && At(60.5) == normal && At(0) == normal,
      "the combo grows for half a second and ignores a time left over from the previous day"
    );
    OverlayValueCatalog.ForgetExtensions();
  }

  // A storage made from its type starts from that type's first value, read back as that type.
  private static void NewStoragesStartFromTheirType()
  {
    foreach (OverlayValueType type in OverlayStorageTypes.Offered)
    {
      OverlayStorageSettings storage = new()
      {
        Type = OverlayStorageTypes.Name(type),
        Initial = OverlayStorageTypes.Initial(type),
      };
      Check(OverlayStorageTypes.Of(storage) == type, "a storage keeps its type by name: " + type);
      OverlayVariable first = OverlayVariable.Parse(storage.Initial);
      Check(
        storage.Initial.Length == 0 || OverlayVariableTypes.Check(first, type) == null,
        "its first value is of its type: " + type + " " + storage.Initial
      );
    }
    Check(OverlayStorageTypes.Initial(OverlayValueType.List) == "list()", "a list storage starts with nothing in it");
    Check(
      OverlayStorageTypes.Of(new OverlayStorageSettings { Initial = "time(\"1:00\")" }) == OverlayValueType.Time,
      "a storage kept without its type takes its first value's"
    );
  }

  private static void SharedStorageHistoryAndUsage()
  {
    OverlayLayoutSettings first = new() { Id = "text:combo", Text = new() };
    OverlayLayoutSettings second = new() { Id = "shape:score", Shape = new() };
    first.Storages.Add(
      new()
      {
        Key = "best",
        Type = "number",
        Initial = "1",
      }
    );
    second.Storages.Add(
      new()
      {
        Key = "best",
        Type = "number",
        Initial = "2",
      }
    );
    List<OverlayLayoutSettings> layouts = new() { first, second };
    List<OverlayStorageSettings> entries = new();
    OverlayElementMigration.CollectStorages(layouts, entries);
    OverlayElementMigration.CollectStorages(layouts, entries);
    const string key = "@text:combo|best";
    Check(
      entries.Count == 2
        && entries[0].Key == key
        && entries[1].Key == "@shape:score|best"
        && first.Storages.Count + second.Storages.Count == 0,
      "local names remain distinct on repeated migration"
    );
    OverlayValues values = new();
    OverlayStorages runtime = new(values);
    runtime.Configure(entries);
    first.Text.Runs.Add(new() { Value = "\"{@text:combo|best}\"" });
    second.Shape.WidthFormula = "if(all({combo}>=10);{@text:combo|best}*2;1)";
    Check(
      OverlayStorageUse.Elements(layouts, key).Count == 1 && OverlayStorageUse.Elements(layouts, key)[0] == second.Id,
      "the nested read counts and literal text mentioning the key does not"
    );
    first.Text.Runs[0].SizeFormula = key;
    Check(OverlayStorageUse.Elements(layouts, key).Count == 2, "a bare key in a text style counts");
    second.Enabled = false;
    Check(OverlayStorageUse.Elements(layouts, key).Count == 1, "a removed shape no longer uses the storage");
    entries[1].Rules.Add(new() { When = "changed({@text:combo|best})", Value = "1" });
    Check(OverlayStorageUse.Reads(entries[1], key), "references in a different storage rule count");
    LayoutHistory history = new();
    history.Reset(layouts, storages: entries);
    entries[0].Current.Number = 22;
    history.Commit(layouts);
    Check(!history.CanUndo, "live game progress does not produce editing steps");
    entries[0].Name = "Record";
    history.Commit(layouts);
    entries[0].Current.Number = 29;
    history.Undo(layouts);
    Check(entries[0].Name == "" && entries[0].Current.Number == 29, "undoing a rename preserves live progress");
    history.Redo(layouts);
    Check(entries[0].Name == "Record" && entries[0].Current.Number == 29, "redo preserves progress too");
    runtime.Configure(entries);
    Check(Bool("{@text:combo|best}=29", values), "rebuilding the overlay restores the saved value");
    runtime.Configure(
      new()
      {
        new()
        {
          Key = key,
          Initial = "3",
          Type = "number",
        },
      }
    );
    Check(Bool("{@text:combo|best}=3", values), "switching profiles with the same key uses the incoming first value");
    runtime.Configure(entries);
    Check(Bool("{@text:combo|best}=29", values), "switching back restores the previous profile");

    entries[0].Current.Number = 38;
    history.BeforeStorageEdit();
    entries.RemoveAt(0);
    history.Commit(layouts);
    history.Undo(layouts);
    Check(entries[0].Key == key && entries[0].Current.Number == 38, "undo deletion restores the latest live value");
    history.BeforeStorageEdit();
    entries[0].Rules.Add(new() { When = "true", Value = "0" });
    history.Commit(layouts);
    entries[0].Current.Number = 0;
    history.Undo(layouts);
    Check(entries[0].Rules.Count == 0 && entries[0].Current.Number == 38, "undoing an update rule reverts its writes");
    history.Redo(layouts);
    Check(entries[0].Rules.Count == 1 && entries[0].Current.Number == 0, "redo restores the rule and its result");
    OverlayValueCatalog.ForgetExtensions();
  }

  private static void ReusedSnapshotStrings()
  {
    var datum = new OverlayDatum();
    var saved = new OverlayStoredValue();
    var restored = new OverlayDatum();
    foreach (OverlayGrowth point in System.Enum.GetValues(typeof(OverlayGrowth)))
    {
      datum.SetPoint(point);
      OverlayStorageValue.Write(saved, datum);
      Check(
        saved.Text == point.ToString() && OverlayStorageValue.Read(saved, restored) && restored.Point == point,
        "each growth point keeps its settings spelling"
      );
    }

    // The same slot may hold very different colors over the course of a level.
    for (int i = 0; i <= 4095; i++)
    {
      int rgb = (i * 4097) & 0xFFFFFF;
      string hex = rgb.ToString("X6");
      OverlayRgba color = OverlayRgba.Parse(hex, .25f);
      datum.SetColor(color);
      OverlayStorageValue.Write(saved, datum);
      Check(
        saved.Text == "#" + hex && saved.Number == .25 && color.WithAlpha(1).ToHex() == saved.Text,
        "color keeps all RGB bits and a separate alpha"
      );
    }
    Check(new OverlayRgba(-1, .5f, 2, 0).ToHex() == "#0080FF", "channels keep their rounding and limits");
    Check(OverlayRgba.Parse("#aBCdEf").ToHex() == "#ABCDEF", "canonical color spelling");
    Check(OverlayRgba.Parse("##23456").ToHex() == "#FFFFFF", "unreadable colors fall back to white");

    var values = new OverlayValues();
    var selection = OverlayVariable.Parse("if(all({combo}=1);\"한글\";\"Other\")");
    var buffer = new StringBuilder("1");
    values.Set(OverlayValueId.Combo, buffer, 1);
    Check(OverlayVariableEvaluator.TryDatum(selection, values, datum), "conditional text");
    OverlayStorageValue.Write(saved, datum);
    var first = saved.Clone();
    values.Set(OverlayValueId.Combo, buffer.Clear().Append('2'), 2);
    Check(OverlayVariableEvaluator.TryDatum(selection, values, datum), "other text branch");
    OverlayStorageValue.Write(saved, datum);
    Check(first.Text == "한글" && saved.Text == "Other", "a live update leaves the old snapshot intact");
    restored.CopyFrom(datum);
    restored.Words[0] = 'A';
    Check(restored.Text == "Ather" && datum.Text == "Other", "a mutable copy cannot retain stale words");
    datum.SetWords(OverlayValueType.Key, "K");
    Check(datum.Text == "K", "a key may replace text");
    datum.SetWords(OverlayValueType.Text, buffer);
    Check(datum.Text == "2", "generated words may replace a literal");
  }

  private static void StoredTypesSurviveReload()
  {
    OverlayDatum list = new();
    list.SetList();
    list.AddItem().SetWords(OverlayValueType.Text, " \"label\" \n{combo} < & > ");
    list.AddItem().SetNumber(123456789.012345);
    list.AddItem().SetBool(true);
    list.AddItem().SetNumber(3723.125, true);
    list.AddItem().SetColor(OverlayRgba.Parse("#12AB34", .35f));
    list.AddItem().SetWords(OverlayValueType.Key, "K");
    OverlayDatum nested = list.AddItem();
    nested.SetList();
    nested.AddItem().SetWords(OverlayValueType.Text, "");
    OverlayStoredValue saved = new();
    OverlayStorageValue.Write(saved, list);
    OverlayStoredValue copy = saved.Clone();
    OverlayDatum restored = new();
    Check(
      OverlayStorageValue.Read(SettingsXml.Clone(copy), restored) && restored.SameAs(list),
      "the typed snapshot keeps each kind and nested lists"
    );
    list.SetList();
    OverlayStorageValue.Write(saved, list);
    Check(saved.Items.Count == 0 && copy.Items.Count == 7, "shortening a live list leaves its snapshot alone");
    Check(
      !OverlayStorageValue.Read(new() { Type = "number", Number = double.NaN }, restored),
      "invalid saved values are rejected"
    );
  }

  private static void ChangedOutsideStorage()
  {
    OverlayValues values = new();
    OverlayVariable direct = OverlayVariable.Parse("changed({combo})");
    OverlayVariable calculated = OverlayVariable.Parse("changed({combo}%3)");
    OverlayVariable conditional = OverlayVariable.Parse("if(all(changed({combo})=true);10;20)");
    void Read(bool raw, bool computed)
    {
      Check(direct.TryBool(values, out bool hit) && hit == raw, "direct change follows the current frame");
      Check(
        calculated.TryBool(values, out bool result) && result == computed,
        "calculated change compares the evaluated value"
      );
      Check(
        conditional.TryNumber(values, out double number, out _) && number == (raw ? 10 : 20),
        "a condition outside a storage accepts Just changed == true"
      );
    }
    values.Set(OverlayValueId.Combo, new StringBuilder("1"), 1);
    values.TakeChanges();
    Read(false, false);
    values.Set(OverlayValueId.Combo, new StringBuilder("4"), 4);
    values.TakeChanges();
    Read(true, false);
    Read(true, false);
    Check(
      values.TakeChanges().Overlaps(conditional.Mask),
      "the falling edge invalidates the cached condition even on a quiet frame"
    );
    Read(false, false);
    Check(values.TakeChanges().IsEmpty, "a settled pulse causes no extra redraws");
    values.Set(OverlayValueId.Combo, new StringBuilder("5"), 5);
    values.TakeChanges();
    Read(true, true);
    values.Settle();
    values.Set(OverlayValueId.Combo, new StringBuilder("0"), 0);
    values.TakeChanges();
    Read(false, false);
  }

  private static void PreviousValues()
  {
    OverlayValues values = new();
    OverlayVariable previous = OverlayVariable.Parse("prev({combo})");
    OverlayVariable fell = OverlayVariable.Parse("if(all({combo}<prev({combo}));1;0)");
    Check(previous.Serialize() == "prev({combo})", "이전 값 saves as read: " + previous.Serialize());
    Check(OverlayVariableTypes.TypeOf(previous) == OverlayValueType.Number, "이전 값 gives what its input gives");
    double Read()
    {
      Check(previous.TryNumber(values, out double number, out _), "이전 값 reads a number");
      // Each formula keeps its own: this one is read as often.
      fell.TryNumber(values, out _, out _);
      return number;
    }
    Check(!previous.TryNumber(values, out _, out _), "with no data yet it reads nothing");
    values.Set(OverlayValueId.Combo, new StringBuilder("10"), 10);
    values.TakeChanges();
    Check(Read() == 10, "until it first changes it is what it is now");
    values.Set(OverlayValueId.Combo, new StringBuilder("11"), 11);
    values.TakeChanges();
    Check(Read() == 10 && Read() == 10, "after a change it is what came before, read after read");
    values.Set(OverlayValueId.Combo, new StringBuilder("11"), 11);
    values.TakeChanges();
    Check(Read() == 10, "the same value again changes nothing");
    values.Set(OverlayValueId.Combo, new StringBuilder("0"), 0);
    values.TakeChanges();
    Check(
      Read() == 11 && fell.TryNumber(values, out double down, out _) && down == 1,
      "a fall reads below what it was"
    );
    values.Settle();
    values.Set(OverlayValueId.Combo, new StringBuilder("3"), 3);
    values.TakeChanges();
    Check(Read() == 3, "a fresh start begins from what it is");
    OverlayVariable words = OverlayVariable.Parse("prev({last-hit})");
    StringBuilder text = new();
    values.Set(OverlayValueId.LastHit, "Perfect");
    OverlayVariableEvaluator.TryAppendText(text, words, values);
    values.Set(OverlayValueId.LastHit, "Early");
    Check(
      OverlayVariableEvaluator.TryAppendText(text.Clear(), words, values) && text.ToString() == "Perfect",
      "words too: " + text
    );
    OverlayVariable keys = OverlayVariable.Parse("prev({pressed-keys})");
    OverlayVariable heldK = OverlayVariable.Parse("has(prev({pressed-keys});key(\"K\"))");
    OverlayVariable count = OverlayVariable.Parse("count(prev({pressed-keys}))");
    OverlayDatum held = new();
    void Hold(params string[] names)
    {
      OverlayDatum list = new();
      list.SetList();
      foreach (string name in names)
        list.AddItem().SetWords(OverlayValueType.Key, name);
      values.SetDatum(OverlayValueId.PressedKeys, list, new StringBuilder(string.Join(" ", names)), names.Length);
      OverlayVariableEvaluator.TryDatum(keys, values, held);
      heldK.TryBool(values, out _);
      count.TryNumber(values, out _, out _);
    }
    Hold("D", "K");
    Hold("D");
    Check(
      OverlayVariableEvaluator.TryDatum(keys, values, held) && held.Type == OverlayValueType.List && held.Count == 2,
      "a list too: what was held before, " + held.Count + " keys"
    );
    Check(heldK.TryBool(values, out bool hadK) && hadK, "포함 reads the list it was: K was held");
    Check(count.TryNumber(values, out double two, out _) && two == 2, "개수 counts the list it was: " + two);
  }

  private static void PreviousInStorage()
  {
    OverlayValues values = new();
    OverlayStorages storages = new(values);
    OverlayLayoutSettings layout = new() { Id = "trend" };
    layout.Storages.Add(
      new OverlayStorageSettings
      {
        Key = "before",
        Name = "Before",
        Initial = "0",
        Rules =
        {
          new OverlayStorageRule { When = "all(changed({combo}))", Value = "prev({combo})" },
        },
      }
    );
    List<OverlayStorageSettings> entries = new();
    OverlayElementMigration.CollectStorages(new() { layout }, entries);
    storages.Configure(entries);
    Check(OverlayValueCatalog.TryGet("@trend|before", out OverlayValueDefinition before), "the storage is a value");
    void Combo(int combo)
    {
      values.Set(OverlayValueId.Combo, new StringBuilder(combo.ToString()), combo);
      storages.Step();
      values.TakeChanges();
    }
    Combo(5);
    Combo(6);
    Check(values.TryGetNumber(before.Id, out double five) && five == 5, "a rule reads what the value was: " + five);
    Combo(9);
    Check(values.TryGetNumber(before.Id, out double six) && six == 6, "and again at the next change: " + six);
  }

  private static void RemainderOnTheKeypad()
  {
    OverlayValues values = new();
    foreach (
      (string formula, double expected) in new[]
      {
        ("2+13%5*2", 8d),
        ("17%2^3", 1d),
        ("(-5)%3", 1d),
        ("5.5%2", 1.5d),
        ("12%4", 0d),
      }
    )
    {
      OverlayVariable input = OverlayVariable.Parse(formula);
      Check(
        OverlayVariable.Parse(input.Serialize()).TryNumber(values, out double number, out _) && number == expected,
        formula
      );
    }
    Check(!OverlayVariable.Parse("3%0").TryNumber(values, out _, out _), "remainder by zero is undefined");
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
