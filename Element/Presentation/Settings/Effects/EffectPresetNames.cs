using Element.Configuration.Effects;
using T = Element.Presentation.Localization.Strings.Effects;

namespace Element.Presentation.Settings.Effects;

/// <summary>What an effect preset is called on screen.</summary>
internal static class EffectPresetNames
{
  /// <summary>An untouched default is named in Element's language; any other preset by its own name.</summary>
  public static string Of(EffectPreset preset) =>
    (preset.Id, preset.Name) switch
    {
      (EffectSettings.RemoveAllId, EffectSettings.RemoveAllName) => T.DefaultPreset.RemoveAll,
      (EffectSettings.NoFiltersId, EffectSettings.NoFiltersName) => T.DefaultPreset.NoFilters,
      (EffectSettings.OnlyTilesId, EffectSettings.OnlyTilesName) => T.DefaultPreset.OnlyTiles,
      _ => preset.Name,
    };
}
