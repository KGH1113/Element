using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using ElementUI;
using static Element.Presentation.Ui.Declarative.Controls.SwitchCards;
using static ElementUI.UI;
using T = Element.Presentation.Localization.Strings.Settings;

namespace Element.Presentation.Settings.General;

/// <summary>General: the profiles link first, the settings shortcut, then a switch per preference.</summary>
internal sealed class GeneralView : View<GeneralViewModel>
{
  public GeneralView(GeneralViewModel vm)
    : base(vm) { }

  public override View Body =>
    VStack(
      spacing: 10,
      // Rows left out of this install are left out of the stack too.
      VM.HasProfiles
        ? ProfilesLink()
        : null,
      VStack(
          spacing: 12,
          Text(T.General.SettingsShortcut).Font(Font.Heading.Sized(17)),
          new ShortcutField(VM.Shortcut, UiIconKind.Reset)
        )
        .Padding(16)
        .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
        .Background(Colors.Surface, 12),
      SwitchCard(
        T.General.ViewerKeysOnly,
        () => VM.ViewerInputStatus.Value,
        Bind(() => VM.Settings.KeyViewerOnlyInput)
      ),
      SwitchCard(T.General.ReduceMotion, T.General.ReduceMotionDetail, Bind(() => VM.Settings.ReduceUiMotion)),
      VM.HasUpdates
        ? SwitchCard(T.General.AutomaticUpdates, () => VM.UpdateStatus.Value, Bind(() => VM.Updates.AutomaticUpdates))
        : null
    );

  // Profiles, naming the one in use; it opens the Profiles page.
  private View ProfilesLink() =>
    Button(
        HStack(
            spacing: 16,
            VStack(
                spacing: 6,
                Text(T.General.Profiles).Font(Font.Heading.Sized(17)),
                Text(() => VM.Window.Profiles.InUse).Font(Font.Caption).Foreground(Colors.Muted).LineLimit(1)
              )
              .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading),
            Image(ElementIcons.Of(UiIconKind.PageForward), 22).Foreground(Colors.Accent)
          )
          .Padding(new Insets(10, 20, 10, 20))
          .Frame(maxWidth: float.PositiveInfinity, minHeight: 72),
        () => VM.OpenProfiles,
        ButtonStyle.Plain
      )
      // The whole card lights, corner for corner.
      .ButtonStyle(SurfaceHover.Of(12))
      .Background(Colors.Surface, 12);
}
