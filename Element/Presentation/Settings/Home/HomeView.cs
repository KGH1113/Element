using System;
using System.Linq.Expressions;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Graphics;
using ElementUI;
using static ElementUI.UI;
using T = Element.Presentation.Localization.Strings.Settings;

namespace Element.Presentation.Settings.Home;

internal sealed class HomeView : View<HomeViewModel>
{
  public HomeView(HomeViewModel vm)
    : base(vm) { }

  public override View Body =>
    // Two columns, one under the other below 480 wide, as the old page.
    Grid(
      minColumnWidth: 232,
      spacing: 16,
      maxColumns: 2,
      Category(UiIconKind.Overlay, T.Home.Overlay, T.Home.OverlayDetail, T.Home.OverlayOpen, () => VM.EditOverlay),
      Category(UiIconKind.Tweaks, T.Tweaks.Title, T.Home.TweaksDetail, T.Home.TweaksOpen, () => VM.OpenTweaks),
      Category(UiIconKind.Effects, T.Home.Effects, T.Home.EffectsDetail, T.Home.EffectsOpen, () => VM.OpenEffects),
      Category(
        UiIconKind.General,
        T.General.Title,
        VM.HasProfiles ? T.Home.GeneralDetailWithProfiles : T.Home.GeneralDetail,
        T.Home.GeneralOpen,
        () => VM.OpenGeneral
      )
    );

  /// <summary>A category card: icon and title, what it holds, and what opening it does.</summary>
  private static View Category(
    UiIconKind icon,
    string title,
    string description,
    string action,
    Expression<Func<Command>> open
  ) =>
    Button(
        VStack(
            spacing: 14,
            HStack(
              spacing: 16,
              Image(ElementIcons.Of(icon), 32).Foreground(Colors.Muted),
              Text(title).Font(Font.Title.Sized(25))
            ),
            Text(description).Foreground(Colors.Muted).Font(Font.Callout),
            Spacer(),
            Divider(),
            HStack(Text(action).Font(Font.Callout), Spacer(), Image(ElementIcons.Of(UiIconKind.PageForward), 20))
              .Foreground(Colors.Accent)
          )
          .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity, alignment: Alignment.TopLeading),
        open,
        ButtonStyle.Card
      )
      .Frame(height: 208);
}
