using System.Collections.Generic;
using System.Text;
using Element.Application.Profiles;
using Element.Application.Settings;
using Element.Configuration;
using Element.Configuration.Overlay;
using Element.Configuration.Profiles;
using Element.Domain.Layout;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Localization;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.Storage;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.Overlay;

// Element saves no storage name of its own: one without a typed name is called by what it does.
internal static class StorageNameTests
{
  // What settings before version 16 hold: saved data, whatever language is shown.
  private const string SavedName = "콤보 바뀐 때";

  [Suite("storages Element made are saved without a name and called by what they do, in the language shown")]
  public static void Run()
  {
    SystemLanguage language = RDString.language;
    try
    {
      NewInstallsSaveNoName(SystemLanguage.English);
      NewInstallsSaveNoName(SystemLanguage.Korean);
      TheMadeStorageWatchesItsValue();
      SavedNamesAreForgotten();
      ProfilesForgetThemToo();
      NamesSayWhatAStorageDoes();
      TypingTheAutomaticNameKeepsItAutomatic();
      WordsFollowTheLanguage();
    }
    finally
    {
      RDString.language = language;
      OverlayValueCatalog.ForgetExtensions();
    }
  }

  private static void NewInstallsSaveNoName(SystemLanguage language)
  {
    OverlayValueCatalog.ForgetExtensions();
    RDString.language = language;
    ElementSettings settings = new() { OverlayLayouts = new() };
    SettingsMigrator.Migrate(settings);
    OverlayStorageSettings storage = settings.OverlayStorages[0];
    Check(storage.Name == "", "a new install saves no name: " + storage.Name);

    new OverlayStorages(new OverlayValues()).Configure(settings.OverlayStorages);
    Check(OverlayValueCatalog.TryGet(storage.Key, out OverlayValueDefinition value), "the storage is a value");
    string combo = ValueSectionNames.ValueName(OverlayValueCatalog.Get(OverlayValueId.Combo));
    Check(
      StorageNames.Of(storage) == Strings.Storage.WhenChanged(combo)
        && ValueSectionNames.ValueName(value) == StorageNames.Of(storage),
      "the card and the value picker say what it does: " + ValueSectionNames.ValueName(value)
    );
  }

  // Versions 12 to 15 saved "changed(combo)", which reads as watching nothing.
  private static void TheMadeStorageWatchesItsValue()
  {
    OverlayValueCatalog.ForgetExtensions();
    ElementSettings fresh = new() { OverlayLayouts = new() };
    SettingsMigrator.Migrate(fresh);
    Check(Grows(fresh.OverlayStorages), "a new install's combo storage takes the clock when the combo changes");

    OverlayStorageSettings saved = Changed("@combo|grow0", SavedName);
    saved.Rules[0].When = "changed(combo)";
    ElementSettings old = new()
    {
      SettingsVersion = 15,
      OverlayStorages = new() { saved },
    };
    SettingsMigrator.Migrate(old);
    Check(saved.Name == "" && Grows(old.OverlayStorages), "a saved one is mended: " + saved.Rules[0].When);

    static bool Grows(List<OverlayStorageSettings> entries)
    {
      OverlayValues values = new();
      OverlayStorages runtime = new(values);
      values.Set(OverlayValueId.Clock, new StringBuilder("now"), 5);
      values.Set(OverlayValueId.Combo, new StringBuilder("1"), 1);
      runtime.Configure(entries);
      runtime.Step();
      values.Set(OverlayValueId.Clock, new StringBuilder("now"), 61);
      values.Set(OverlayValueId.Combo, new StringBuilder("2"), 2);
      runtime.Step();
      return entries[0].Current?.Number == 61;
    }
  }

  private static void SavedNamesAreForgotten()
  {
    OverlayValueCatalog.ForgetExtensions();
    OverlayStorageSettings made = Changed("@text:combo|grow0", SavedName);
    OverlayStorageSettings second = Changed("@text:combo|grow1-2", "값 바뀐 때");
    OverlayStorageSettings renamed = Changed("@text:title|grow0", "최고 기록");
    OverlayStorageSettings edited = Changed("@text:score|grow0", SavedName);
    edited.Rules.Add(new() { When = "true", Value = "{clock}" });
    OverlayStorageSettings own = Changed("@global|abc", SavedName);
    ElementSettings settings = new()
    {
      SettingsVersion = 15,
      OverlayStorages = new() { made, second, renamed, edited, own },
    };
    made.Current = new() { Type = "time", Number = 12 };
    SettingsMigrator.Migrate(settings);

    Check(made.Name == "" && second.Name == "", "storages as the migration made them lose its name");
    Check(renamed.Name == "최고 기록", "a renamed storage keeps its name");
    Check(edited.Name == SavedName && own.Name == SavedName, "an edited or a player's own storage keeps its name");
    OverlayValues values = new();
    new OverlayStorages(values).Configure(settings.OverlayStorages);
    Check(
      OverlayVariable.Parse("{@text:combo|grow0}+1").TryNumber(values, out double next, out _) && next == 13,
      "formulas still read it"
    );

    settings.SettingsVersion = ElementSettings.CurrentSettingsVersion;
    made.Name = SavedName;
    SettingsMigrator.Migrate(settings);
    Check(made.Name == SavedName, "the step runs once: a name typed later stays");
  }

  private static void ProfilesForgetThemToo()
  {
    OverlayValueCatalog.ForgetExtensions();
    ElementSettings settings = new() { SettingsVersion = 15 };
    ProfileContent stored = new()
    {
      SettingsVersion = 15,
      OverlayStorages = new() { Changed("@text:combo|grow0", SavedName) },
    };
    settings.Profiles = new()
    {
      new ElementProfile { Name = "Old", Content = stored },
    };
    SettingsMigrator.Migrate(settings);
    Check(stored.OverlayStorages[0].Name == "", "a stored profile loses the saved name");

    ProfileLibrary library = new(settings, "Default");
    library.Import(
      new ProfileFile
      {
        Name = "Imported",
        Content = new ProfileContent
        {
          SettingsVersion = 15,
          OverlayStorages = new() { Changed("@text:combo|grow0", SavedName) },
        },
      }
    );
    Check(
      settings.OverlayStorages.Count > 0
        && settings.OverlayStorages.Find(item => item.Key == "@text:combo|grow0")?.Name == "",
      "an imported profile file does too"
    );
  }

  private static void NamesSayWhatAStorageDoes()
  {
    OverlayValueCatalog.ForgetExtensions();
    OverlayStorageSettings sum = Changed("@global|sum", "");
    sum.Rules[0].When = "changed({combo}+1)";
    Check(StorageNames.Of(sum) == Strings.Storage.WhenValueChanged, "a calculation is just a value");
    OverlayStorageSettings plain = new() { Key = "@global|plain", Type = "number" };
    Check(StorageNames.Of(plain) == Strings.Storage.Unnamed, "any other storage is unnamed");

    // Two that watch each other: neither name asks for the other's again.
    OverlayStorageSettings first = Changed("@global|first", "");
    OverlayStorageSettings other = Changed("@global|other", "");
    first.Rules[0].When = "changed({@global|other})";
    other.Rules[0].When = "changed({@global|first})";
    new OverlayStorages(new OverlayValues()).Configure(new() { first, other });
    Check(StorageNames.Of(first) == Strings.Storage.WhenValueChanged, "an unnamed storage watched is a value");
  }

  private static void TypingTheAutomaticNameKeepsItAutomatic()
  {
    OverlayValueCatalog.ForgetExtensions();
    List<OverlayStorageSettings> entries = new() { Changed("@global|time", "") };
    List<OverlayLayoutSettings> layouts = new();
    OverlayStorages runtime = new(new OverlayValues());
    runtime.Configure(entries);
    LayoutHistory history = new();
    history.Reset(layouts, storages: entries);
    StorageEntries storages = new(runtime, () => layouts, null, _ => { }, _ => { }, history.BeforeStorageEdit);

    storages.Rename("@global|time", " " + StorageNames.Of(entries[0]) + " ");
    history.Commit(layouts);
    Check(entries[0].Name == "" && !history.CanUndo, "the automatic name typed is no name");
    storages.Rename("@global|time", "Record");
    history.Commit(layouts);
    Check(entries[0].Name == "Record", "a typed name is kept");
    history.Undo(layouts);
    Check(entries[0].Name == "", "undo makes it automatic again");
  }

  private static void WordsFollowTheLanguage()
  {
    OverlayValueCatalog.ForgetExtensions();
    RDString.language = SystemLanguage.English;
    OverlayValues values = new();
    OverlayStorages runtime = new(values);
    runtime.Configure(
      new()
      {
        new()
        {
          Key = "@global|flag",
          Type = "bool",
          Initial = "true",
        },
      }
    );
    runtime.Step();
    OverlayValueCatalog.TryGet("@global|flag", out OverlayValueDefinition flag);
    Check(Shown() == Strings.Common.TrueValue, "true shows in English");
    RDString.language = SystemLanguage.Korean;
    runtime.Step();
    Check(Shown() == Strings.Common.TrueValue, "and in Korean once the game is: " + Shown());
    RDString.language = SystemLanguage.English;
    runtime.Configure(runtime.Settings);
    Check(Shown() == Strings.Common.TrueValue, "a rebuilt overlay writes them in the language of the moment");

    string Shown()
    {
      StringBuilder words = new();
      values.TryAppendText(flag.Id, words);
      return words.ToString();
    }
  }

  private static OverlayStorageSettings Changed(string key, string name) =>
    new()
    {
      Key = key,
      Name = name,
      Type = "time",
      Initial = "time(\"0:00\")",
      Rules =
      {
        new OverlayStorageRule { When = "changed({combo})", Value = "{clock}" },
      },
    };
}
