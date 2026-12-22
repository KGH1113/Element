using Element.Configuration.Effects;
using Element.Presentation.Settings.Effects;
using T = Element.Presentation.Localization.Strings.Effects;

namespace Element.Presentation.Notices;

/// <summary>What the notice says after an effect preset's shortcut switched it.</summary>
internal static class EffectPresetShortcutNotice
{
  /// <param name="enabled">Effect removal is on after the switch.</param>
  /// <param name="saved">The settings were written.</param>
  public static (string Title, string Detail) For(EffectPreset preset, bool enabled, bool saved)
  {
    string detail = saved ? T.AppliesAtStart : T.Notice.NotSaved;
    string title = enabled ? T.Notice.Preset(name: EffectPresetNames.Of(preset)) : T.Notice.RemovalOff;
    return (title, detail);
  }
}
