using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Font = ElementUI.Font;
using T = Element.Presentation.Localization.Strings.ElementNoteMod;

namespace Element.Presentation.ElementNoteMod;

/// <summary>
/// The move window's card: the badge, the title, the three rows of what the
/// install does, then the buttons on the right. Every step and every failure
/// is the same card; only what its parts say changes.
/// </summary>
internal sealed class MoveView : View<MoveViewModel>
{
  public const float Width = 460;
  private const float Inset = 28;
  private const float ButtonRadius = 8;

  // The other button's fill: the mock-up's row color on the card.
  private static readonly Color OtherFill = new(.137f, .137f, .149f);

  // The main button while GitHub's wait counts down, and its words.
  private static readonly Color WaitingFill = new(.357f, .235f, .125f),
    WaitingWords = new(.847f, .769f, .698f);

  public MoveView(MoveViewModel vm)
    : base(vm) { }

  public override View Body =>
    VStack(
        spacing: 0,
        If(() => VM.Installed, MoveBadge.Done, () => MoveBadge.Letter("N")),
        Text(() => VM.Title)
          .Font(Font.Title.Sized(21))
          .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
          .Padding(new Insets(16, 0, 0, 0)),
        VStack(
            spacing: 0,
            new MoveRowView(VM, MoveLook.Download),
            HairLine.Across(() => MovePalette.RowLine),
            new MoveRowView(VM, MoveLook.Viewers),
            HairLine.Across(() => MovePalette.RowLine),
            new MoveRowView(VM, MoveLook.Restart)
          )
          .Background((UiColor)MovePalette.Rows, 10, (UiColor)MovePalette.RowLine)
          .Padding(new Insets(18, 0, 0, 0)),
        Buttons().Padding(new Insets(22, 0, 0, 0))
      )
      .Padding(new Insets(24, Inset, 24, Inset))
      .Frame(width: Width, alignment: Alignment.Leading);

  // The copy button on the left when the error can only be copied; the other button, then the main one on the right.
  private View Buttons() =>
    HStack(
        spacing: 10,
        If(() => VM.Copies, Copy),
        Spacer(),
        If(
          () => VM.OtherAction != MoveAction.None,
          () =>
            Button(
                Text(() => VM.OtherLabel).LineLimit(1).Padding(0, 18).Frame(height: 40),
                () => VM.Other,
                ButtonStyle.Plain
              )
              .ButtonStyle(Surface(OtherFill))
              .Named("Other")
              .Frame(height: 40)
        ),
        If(
          () => VM.MainAction != MoveAction.None,
          () =>
            Button(
                Text(() => VM.MainLabel)
                  .Foreground(() => VM.MainEnabled ? (UiColor)Color.white : (UiColor)WaitingWords)
                  .LineLimit(1)
                  .Padding(0, 18)
                  .Frame(height: 40),
                () => VM.Main,
                ButtonStyle.Plain
              )
              .ButtonStyle(Surface(UiPalette.Accent, WaitingFill))
              .Named("Main")
              .Frame(height: 40)
        )
      )
      .Frame(height: 40);

  private View Copy() =>
    Button(
        If(
            () => VM.Copied,
            () => Image(ElementIcons.Of(UiIconKind.Check), 17),
            () => Image(ElementIcons.Of(UiIconKind.Duplicate), 17)
          )
          .Frame(width: 40, height: 40),
        () => VM.Copy,
        ButtonStyle.Plain
      )
      .ButtonStyle(Surface(OtherFill))
      .Hint(T.Buttons.CopyError)
      .Named("Copy")
      .Frame(width: 40, height: 40);

  private static ButtonSurfaceStyle Surface(Color fill, Color? disabled = null) =>
    new(
      fill,
      ButtonRadius,
      hovered: Color.Lerp(fill, Color.white, .1f),
      pressed: Color.Lerp(fill, Color.black, .15f),
      disabled: disabled ?? fill
    );
}
