using Element.Application.Updates;
using Element.Configuration;
using Element.Configuration.Effects;
using Element.Presentation.Notices;
using Element.Presentation.Settings.Window;
using Element.Presentation.Ui.Declarative.Controls;
using ElementUI;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.Settings.General;

/// <summary>General: profiles, settings shortcut, viewer input, reduced motion and automatic updates.</summary>
internal sealed class GeneralViewModel : SettingsPageViewModel
{
  /// <summary>Automatic updates, at the end; null leaves the row out.</summary>
  public readonly IModUpdates Updates;
  public readonly bool HasUpdates;

  /// <summary>Profiles are linked at the top.</summary>
  public readonly bool HasProfiles;

  // Goes up each time General shows, so the update status is read again.
  public int UpdateChecks;

  /// <summary>Under the update switch: what happened to updates, and what to do about it.</summary>
  public Computed<string> UpdateStatus { get; }
  public Computed<string> ViewerInputStatus { get; }

  /// <summary>The key that opens and closes settings.</summary>
  public readonly ShortcutFieldViewModel Shortcut;

  public Command OpenProfiles { get; }

  public GeneralViewModel(SettingsWindowViewModel window, SettingsPageViewModel parent)
    : base(window, parent, L("일반", "General"))
  {
    Updates = window.Features.Updates;
    HasUpdates = Updates != null;
    HasProfiles = window.Features.Profiles != null;
    UpdateStatus = Computed(() => StatusOf(Updates, Updates.AutomaticUpdates, UpdateChecks));
    ViewerInputStatus = Computed(() => InputStatusOf(window.Features, Settings.KeyViewerOnlyInput, UpdateChecks));
    // Profiles is made after General; it is looked up when the link is pressed.
    OpenProfiles = Command(() => Window.Profiles?.Open());
    Shortcut = Own(
      new ShortcutFieldViewModel(
        () => Settings.SettingsShortcutKey,
        () => Settings.SettingsShortcutModifier,
        AssignShortcut,
        ResetShortcut,
        L("왼쪽 Ctrl + F9", "Left Ctrl + F9")
      )
    );
  }

  public override void Shown() => UpdateChecks++;

  public override bool TickCapture() => Shortcut.TickCapture();

  public override void CancelCapture() => Shortcut.Cancel();

  private string AssignShortcut(KeyCode key, KeyCode modifier)
  {
    if (Settings.ShortcutTaken(key, modifier, null, out EffectPreset owner))
      return ShortcutTakenText.For(owner);
    Settings.SettingsShortcutKey = key;
    Settings.SettingsShortcutModifier = modifier;
    // Recorded outside a control, so the window isn't told by one.
    Window.Changed();
    return null;
  }

  private void ResetShortcut()
  {
    Settings.SettingsShortcutKey = ElementSettings.DefaultSettingsShortcutKey;
    Settings.SettingsShortcutModifier = ElementSettings.DefaultSettingsShortcutModifier;
  }

  [ElementUI.Pure]
  private static string InputStatusOf(SettingsFeatures features, bool enabled, int checks) =>
    enabled && features.HasViewerKeys?.Invoke() == false
      ? L(
        "허용할 키가 없어 얼불춤 설정을 사용합니다. ElementNote의 키 리미터는 일시 중지됩니다.",
        "No viewer keys. Using ADOFAI settings. ElementNote’s limiter is paused."
      )
      : L(
        "화면에 놓은 키뷰어의 일반 키만 허용합니다. ElementNote의 키 리미터는 일시 중지됩니다.",
        "Uses regular keys on your overlay. Pauses ElementNote’s key limiter."
      );

  [ElementUI.Pure]
  private static string StatusOf(IModUpdates updates, bool automatic, int checks) => UpdateStatusText.For(updates);
}
