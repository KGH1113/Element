using Element.Configuration.Effects;
using Element.Presentation.Settings.Effects;
using T = Element.Presentation.Localization.Strings.Settings;

namespace Element.Presentation.Settings;

/// <summary>Why a recorded shortcut can't be used: it opens settings or applies a preset already.</summary>
internal static class ShortcutTakenText
{
  /// <param name="owner">The preset that has the shortcut, or null when it opens settings.</param>
  public static string For(EffectPreset owner) =>
    owner == null ? T.Shortcut.TakenBySettings : T.Shortcut.TakenByPreset(name: EffectPresetNames.Of(owner));
}
