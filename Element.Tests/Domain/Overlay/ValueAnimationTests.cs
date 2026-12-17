using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Serialization;
using Element.Application.Settings;
using Element.Configuration;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Defaults;
using Element.Domain.Overlay.Text;
using Element.Domain.Overlay.Values;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.Overlay;

// A value's animation switch: the editing document, saving, the move from
// "every combo grows" and when a shown value counts as changed.
internal static class ValueAnimationTests
{
  [Suite("values animate by their own switch, and only when what they show changes")]
  public static void Run()
  {
    SwitchTouchesOnlyValues();
    RangeSaysWhetherItsValuesAnimate();
    NewValuesFollowTheNearestValue();
    AnimationSurvivesRunsAndSaving();
    ConditionsDecideGrowthAndAreKept();
    CombosKeepGrowingAfterTheUpdate();
    ShownChangesCountOnlyNewText();
  }

  private static OverlayTextDocument FpsAndCombo()
  {
    OverlayTextDocument document = new();
    OverlayColorSettings white = OverlayColorSettings.Custom("#FFFFFF");
    int caret = document.InsertText(0, 0, "FPS ", white);
    caret = document.InsertValue(caret, caret, "fps", white);
    caret = document.InsertText(caret, caret, " x", white);
    document.InsertValue(caret, caret, "combo", white);
    return document;
  }

  private static void SwitchTouchesOnlyValues()
  {
    OverlayTextDocument document = FpsAndCombo();
    Check(document.Count == 8 && document[4].IsValue && document[7].IsValue, "FPS {fps} x{combo}");
    List<OverlayTextRun> before = document.ToRuns();
    document.SetAnimate(0, document.Count, true);
    Check(document[4].Animate && document[7].Animate, "the whole text turns every value on");
    Check(
      Enumerable.Range(0, document.Count).All(i => document[i].IsValue || !document[i].Animate),
      "letters never animate"
    );
    List<OverlayTextRun> after = document.ToRuns();
    Check(after.Count == before.Count, "turning values on doesn't split the text between them: " + after.Count);
    document.SetAnimate(5, 8, false);
    Check(document[4].Animate && !document[7].Animate, "a selection turns only its own values off");
    Check(
      !document.SameAs(FpsAndCombo()) && document.Clone().SameAs(document),
      "the switch is part of the text's content"
    );
  }

  private static void RangeSaysWhetherItsValuesAnimate()
  {
    OverlayTextDocument document = FpsAndCombo();
    Check(document.AnimateState(0, 4) == OverlayAnimateState.NoValues, "letters alone have nothing to animate");
    Check(document.AnimateState(0, document.Count) == OverlayAnimateState.Off, "values start still");
    document.SetAnimate(7, 8, true);
    Check(document.AnimateState(0, document.Count) == OverlayAnimateState.Mixed, "one on and one off is mixed");
    Check(document.AnimateState(8, 5) == OverlayAnimateState.On, "a backwards selection reads the same range");
    Check(document.AnimateState(3, 3) == OverlayAnimateState.NoValues, "an empty range has no values");
  }

  private static void NewValuesFollowTheNearestValue()
  {
    OverlayTextDocument document = FpsAndCombo();
    document.SetAnimate(7, 8, true);
    Check(document.TypingAnimate(8), "after an animated value, a new one animates");
    Check(!document.TypingAnimate(5), "after a still value, a new one stays still");
    Check(!document.TypingAnimate(0), "before every value, the first one decides");
    OverlayTextDocument letters = new();
    letters.InsertText(0, 0, "Perfect", OverlayColorSettings.Custom("#FFFFFF"));
    Check(!letters.TypingAnimate(3), "a text without values adds still ones");
    int caret = document.InsertValue(8, 8, "miss", null, animate: document.TypingAnimate(8));
    Check(caret == 9 && document[8].Animate, "the editor passes it on");
  }

  // Growth worked out from values: a condition is kept on the values, saved and read back, and a plain switch
  // set later replaces it.
  private static void ConditionsDecideGrowthAndAreKept()
  {
    OverlayTextDocument document = FpsAndCombo();
    const string formula = "if(all({combo}>=100);true;false)";
    document.SetAnimateFormula(7, 8, formula);
    Check(document[7].AnimateFormula == formula && !document[7].Animate, "the combo grows by its condition");
    Check(document[4].AnimateFormula.Length == 0, "the FPS keeps its own switch");
    Check(document.AnimateFormula(7, 8) == formula, "the range says the condition it grows by");
    Check(document.AnimateFormula(0, document.Count) == "", "a range whose values differ has none to say");
    Check(document.AnimateState(7, 8) == OverlayAnimateState.On, "a value with a condition counts as growing");
    List<OverlayTextRun> runs = document.ToRuns();
    OverlayTextRun combo = runs.Single(run => run.Value == "combo");
    Check(
      combo.AnimateFormula == formula && combo.Clone().SameAs(combo),
      "the run keeps the condition, and a copy too"
    );
    Check(OverlayTextDocument.FromRuns(runs).SameAs(document), "reading the runs back gives the same text");
    OverlayTextRun plain = combo.Clone();
    plain.AnimateFormula = "";
    Check(!plain.SameAs(combo), "the condition counts as a change to the text");
    document.SetAnimate(7, 8, true);
    Check(document[7].Animate && document[7].AnimateFormula.Length == 0, "a plain switch replaces the condition");
  }

  private static void AnimationSurvivesRunsAndSaving()
  {
    OverlayTextDocument document = FpsAndCombo();
    document.SetAnimate(7, 8, true);
    List<OverlayTextRun> runs = document.ToRuns();
    Check(runs.Single(run => run.Value == "combo").Animate, "the run keeps the switch");
    Check(
      !runs.Single(run => run.Value == "fps").Animate && runs.Where(run => !run.IsValue).All(run => !run.Animate),
      "others stay still"
    );
    Check(OverlayTextDocument.FromRuns(runs).SameAs(document), "reading the runs back gives the same text");
    OverlayTextRun combo = runs.Single(run => run.Value == "combo");
    Check(combo.Clone().SameAs(combo) && combo.Clone().Animate, "a copy keeps it");
    OverlayTextRun still = combo.Clone();
    still.Animate = false;
    Check(!still.SameAs(combo), "the switch counts as a change to the text");

    List<OverlayLayoutSettings> layouts = new()
    {
      new OverlayLayoutSettings
      {
        Id = "text:a",
        TemplateId = OverlayElementKinds.Text,
        Text = new OverlayTextSettings { Runs = runs },
      },
    };
    using MemoryStream file = new();
    using (StreamWriter writer = new(file, new UTF8Encoding(false), 1024, true))
      new XmlSerializer(typeof(List<OverlayLayoutSettings>)).Serialize(writer, layouts);
    file.Position = 0;
    List<OverlayLayoutSettings> loaded = SettingsXml.Read<List<OverlayLayoutSettings>>(file);
    Check(loaded[0].SameAs(layouts[0]), "the switch is saved and read back");
  }

  private static void CombosKeepGrowingAfterTheUpdate()
  {
    OverlayLayoutSettings builtIn = OverlayElementDefaults.Create(
      OverlayElementDefaults.All.Single(other => other.Id == OverlayElementDefaults.ComboId)
    );
    Check(
      builtIn.Storages.Count == 1
        && builtIn.Text.Runs.Single().SizeFormula.Contains("if(all(")
        && !builtIn.Text.Runs.Single().Animate,
      "the built-in combo grows on every hit: a storage of when it changed, and its size from that"
    );
    Check(
      OverlayElementDefaults
        .All.Where(other => other.Id != OverlayElementDefaults.ComboId && !other.IsShape)
        .Select(OverlayElementDefaults.Create)
        .All(layout => layout.Storages.Count == 0),
      "no other built-in moves"
    );

    ElementSettings settings = new() { SettingsVersion = 8, OverlayLayouts = new() };
    OverlayLayoutSettings text = new()
    {
      Id = "text:combo",
      TemplateId = OverlayElementKinds.Text,
      Text = new OverlayTextSettings
      {
        Runs =
        {
          OverlayTextRun.Literal("x", OverlayColorSettings.Custom("#FFFFFF")),
          OverlayTextRun.ValueRun("{combo}*2", OverlayColorSettings.HighlightColor()),
          OverlayTextRun.ValueRun("miss", OverlayColorSettings.HighlightColor()),
        },
      },
    };
    settings.OverlayLayouts.Add(text);
    SettingsMigrator.Migrate(settings);
    OverlayLayoutSettings migrated = settings.OverlayLayouts.Single(layout => layout.Id == "text:combo");
    List<OverlayTextRun> runs = migrated.Text.Runs;
    Check(
      migrated.Storages.Count == 0
        && settings.OverlayStorages.Count == 1
        && settings.OverlayStorages[0].Rules.Single().When == "changed({combo}*2)"
        && settings.OverlayStorages[0].Rules.Single().Value == "{clock}",
      "a combo, even calculated, keeps growing after the update: its storage takes the clock when it changes"
    );
    Check(
      runs[1]
        .SizeFormula.StartsWith("25*(1+if(all(({clock}-{@text:combo|grow1})>=0);", System.StringComparison.Ordinal),
      "its size grows from when it changed: " + runs[1].SizeFormula
    );
    Check(
      runs.All(run => !run.Animate) && runs[0].SizeFormula.Length == 0 && runs[2].SizeFormula.Length == 0,
      "nothing else starts moving, and no switch is left"
    );
    Check(settings.SettingsVersion == ElementSettings.CurrentSettingsVersion, "the settings are current");
    SettingsMigrator.Migrate(settings);
    Check(migrated.Storages.Count == 0 && settings.OverlayStorages.Count == 1, "the next load leaves it as it is");

    // A grow that held under a condition grows only while it holds.
    OverlayLayoutSettings held = new()
    {
      Id = "held",
      TemplateId = OverlayElementKinds.Text,
      Text = new OverlayTextSettings
      {
        Runs =
        {
          new OverlayTextRun { Value = "miss", AnimateFormula = "all({miss}>0)" },
        },
      },
    };
    OverlayElementMigration.ConvertAnimation(held);
    Check(
      held.Text.Runs[0].SizeFormula.StartsWith("if(all({miss}>0);", System.StringComparison.Ordinal),
      "a condition still decides"
    );
  }

  private static void ShownChangesCountOnlyNewText()
  {
    OverlayShownValues shown = new();
    StringBuilder text = new("ab120cd");
    Check(!shown.Update(0, text, 2, 3), "the first text only records");
    Check(!shown.Update(0, text, 2, 3), "the same text is no change");
    text.Clear().Append("ab121cd");
    Check(shown.Update(0, text, 2, 3), "new text is a change");
    Check(!shown.Update(0, text, 2, 0), "going away is no change");
    Check(!shown.Update(0, text, 2, 3), "appearing again is no change");
    text.Clear().Append("ab1210");
    Check(shown.Update(0, text, 2, 4), "a longer text is a change");
    Check(!shown.Update(1, text, 0, 2), "each slot counts on its own");
    shown.Clear();
    text.Clear().Append("ab999");
    Check(!shown.Update(0, text, 2, 3), "after clearing, the first text only records");
    Check(!shown.Update(-1, text, 0, 1), "no slot, no change");
  }
}
