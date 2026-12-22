using System;
using Element.Configuration.Effects;
using Element.Presentation.Ui.Input;
using ElementUI;
using T = Element.Presentation.Localization.Strings.Effects;

namespace Element.Presentation.Settings.Effects;

/// <summary>One preset's card in Effects: its name, how much it removes, its shortcut, whether it is on, and what clicking does.</summary>
internal sealed class PresetCardViewModel : ViewModel
{
  public readonly EffectSettings Effects;

  public readonly string Id;
  public string Name = "";

  /// <summary>"22 effects removed".</summary>
  public string Removes = "";

  /// <summary>The shortcut that applies it, spelled out, or empty.</summary>
  public string Shortcut = "";

  public Computed<bool> Selected { get; }

  /// <summary>Active, Selected · Off, or what a click does.</summary>
  public Computed<string> State { get; }

  /// <summary>Selects the preset and turns effect removal on.</summary>
  public Command Apply { get; }

  /// <summary>Opens the preset editor on it.</summary>
  public Command Edit { get; }

  public PresetCardViewModel(EffectSettings effects, EffectPreset preset, Action<string> edit)
  {
    Effects = effects;
    Id = preset.Id;
    Show(preset);
    Selected = Computed(() => Effects.ActivePresetId == Id);
    State = Computed(() => StateOf(Selected.Value, Effects.Enabled));
    Apply = Command(() => Effects.Activate(Id));
    Edit = Command(() => edit(Id));
  }

  /// <summary>Takes the preset's name, effects and shortcut as they are now.</summary>
  public void Show(EffectPreset preset)
  {
    Name = EffectPresetNames.Of(preset);
    Removes = T.Card.Removes(EffectCatalog.Count(preset.Effects));
    Shortcut = preset.HasShortcut ? ShortcutKeys.TextLabel(preset.ShortcutKey, preset.ShortcutModifier) : "";
  }

  [ElementUI.Pure]
  private static string StateOf(bool selected, bool enabled) =>
    !selected ? T.Card.ApplyHint
    : enabled ? T.Card.Active
    : T.Card.SelectedOff;
}
