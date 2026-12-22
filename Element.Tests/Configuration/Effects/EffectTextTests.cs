using System;
using Element.Application.Effects;
using Element.Configuration.Effects;
using Element.Presentation.Settings.Effects;
using UnityEngine;
using static Element.Tests.Support.Assert;
using T = Element.Presentation.Localization.Strings.Effects;

namespace Element.Tests.Configuration.Effects;

/// <summary>The words of the effect catalog, and what the default presets are called.</summary>
internal static class EffectTextTests
{
  internal static void Run()
  {
    SystemLanguage before = RDString.language;
    try
    {
      foreach (SystemLanguage language in new[] { SystemLanguage.Korean, SystemLanguage.English })
      {
        RDString.language = language;
        CatalogTexts();
        DefaultNames();
      }
    }
    finally
    {
      RDString.language = before;
    }
  }

  private static void CatalogTexts()
  {
    foreach (EffectDefinition definition in EffectCatalog.Entries)
      Check(
        T.NameById(definition.Flag.ToString()) != null && T.DescriptionById(definition.Flag.ToString()) != null,
        "Every effect needs a name and a description in " + RDString.language + ": " + definition.Flag
      );
    foreach (EffectGroup group in Enum.GetValues(typeof(EffectGroup)))
      Check(T.GroupById(group.ToString()) != null, "Every group needs a name in " + RDString.language + ": " + group);
  }

  private static void DefaultNames()
  {
    var settings = new EffectSettings();
    var presets = new EffectPresetLibrary(settings, EffectPresetNames.Of);
    EffectPreset all = settings.Presets[0];
    string shown = EffectPresetNames.Of(all);
    Check(shown == T.DefaultPreset.RemoveAll, "An untouched default is named in Element's language.");
    Check(
      !presets.TryAdd(shown, out _, out PresetNameProblem problem) && problem == PresetNameProblem.Taken,
      "The name a default shows is taken."
    );
    Check(
      !presets.TryAdd(EffectSettings.RemoveAllName, out _, out problem) && problem == PresetNameProblem.Taken,
      "The name a default is saved with is taken."
    );
    Check(
      presets.TryRename(all.Id, shown, out _) && all.Name == EffectSettings.RemoveAllName,
      "Saving a default under the name it shows keeps it a default."
    );
    Check(
      presets.TryRename(all.Id, "Mine", out _) && EffectPresetNames.Of(all) == "Mine",
      "A renamed default shows its own name."
    );
    Check(
      presets.TryRename(all.Id, T.DefaultPreset.RemoveAll, out _) && all.Name == T.DefaultPreset.RemoveAll,
      "A renamed default keeps the name the player types."
    );
  }
}
