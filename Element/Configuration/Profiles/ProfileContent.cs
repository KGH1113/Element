using System.Collections.Generic;
using Element.Configuration.Effects;
using Element.Configuration.Gameplay;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;

namespace Element.Configuration.Profiles;

/// <summary>
/// A profile carries the overlay, Element's key viewers and limiter, effect presets,
/// gameplay tweaks, the highlight color and the overlay's default font. The chatter filter suits
/// one keyboard, and general preferences such as shortcuts suit one PC, so
/// every profile shares those.
/// </summary>
[CopiedInPlace]
public sealed class ProfileContent
{
  /// <summary>The settings version the values were saved in; applying them migrates from it.</summary>
  public int SettingsVersion;

  [System.ComponentModel.DefaultValue(false)]
  public bool KeyViewerOnlyInput;
  public string HighlightColor = ElementSettings.DefaultHighlightColor;

  // An OverlayFontKey; the font itself stays on each PC, found by its name.
  public string OverlayFont = "";
  public GameplayTweaksSettings Gameplay = new();
  public EffectSettings Effects = new();
  public List<OverlayLayoutSettings> OverlayLayouts = new();
  public List<OverlayStorageSettings> OverlayStorages = new();

  public bool ShouldSerializeOverlayStorages() => OverlayStorages?.Count > 0;

  public KeyViewerSettings KeyViewers = new();

  /// <summary>A copy of the profile values in <paramref name="settings"/>.</summary>
  public static ProfileContent Capture(ElementSettings settings)
  {
    ProfileContent copy = SettingsXml.Clone(
      new ProfileContent
      {
        SettingsVersion = settings.SettingsVersion,
        KeyViewerOnlyInput = settings.KeyViewerOnlyInput,
        HighlightColor = settings.HighlightColor,
        OverlayFont = settings.OverlayFont ?? "",
        Gameplay = settings.Gameplay,
        Effects = settings.Effects,
        OverlayLayouts = settings.OverlayLayouts,
        OverlayStorages = settings.OverlayStorages,
        KeyViewers = settings.KeyViewers,
      }
    );
    copy.Gameplay.Chatter = null;
    return copy;
  }

  /// <summary>
  /// A copy of these values as settings, still in the version they were saved
  /// in. Throws when the values cannot be read back.
  /// </summary>
  public ElementSettings ToSettings()
  {
    ProfileContent copy = SettingsXml.Clone(this);
    ElementSettings settings = new()
    {
      SettingsVersion = copy.SettingsVersion,
      KeyViewerOnlyInput = copy.KeyViewerOnlyInput,
      HighlightColor = string.IsNullOrWhiteSpace(copy.HighlightColor)
        ? ElementSettings.DefaultHighlightColor
        : copy.HighlightColor,
      OverlayFont = copy.OverlayFont ?? "",
      Gameplay = copy.Gameplay ?? new(),
      Effects = copy.Effects ?? new(),
      OverlayLayouts = copy.OverlayLayouts ?? new(),
      OverlayStorages = copy.OverlayStorages ?? new(),
      KeyViewers = copy.KeyViewers ?? new(),
    };
    settings.OverlayLayouts.RemoveAll(layout => layout == null);
    return settings;
  }

  /// <summary>
  /// Puts prepared values into <paramref name="live"/> in place: the settings
  /// window, the canvas and the tweaks keep the objects they already hold.
  /// </summary>
  public static void Apply(ElementSettings prepared, ElementSettings live)
  {
    live.KeyViewerOnlyInput = prepared.KeyViewerOnlyInput;
    live.HighlightColor = prepared.HighlightColor;
    live.OverlayFont = prepared.OverlayFont;
    // The incoming values take this PC's chatter filter.
    SettingsCopy.Into(prepared.Gameplay.Chatter, live.Gameplay.Chatter);
    SettingsCopy.Into(live.Gameplay, prepared.Gameplay);
    SettingsCopy.Into(live.Effects, prepared.Effects);
    // The settings shortcut is this PC's; a preset from another PC may use it.
    foreach (EffectPreset preset in live.Effects.Presets)
      if (preset.UsesShortcut(live.SettingsShortcutKey, live.SettingsShortcutModifier))
        preset.ClearShortcut();
    live.OverlayStorages.Clear();
    live.OverlayStorages.AddRange(prepared.OverlayStorages);
    live.OverlayLayouts.Clear();
    live.OverlayLayouts.AddRange(prepared.OverlayLayouts);
    SettingsCopy.Into(live.KeyViewers, prepared.KeyViewers);
  }
}
