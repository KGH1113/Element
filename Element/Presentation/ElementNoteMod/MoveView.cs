using Element.Application.ElementNoteMod;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.ElementNoteMod;

/// <summary>
/// The move window's card: the badge, the title, one line, then the buttons on
/// the right; while installing, a bar and the bytes instead of the line and buttons.
/// </summary>
internal sealed class MoveView : View<MoveViewModel>
{
  public const float Width = 460;
  private const float Inset = 28;
  private const float ButtonRadius = 8;

  // The other button's fill: the mock-up's row color on the card.
  private static readonly Color OtherFill = new(.137f, .137f, .149f);

  // The failure badge, in the mock-up's red-brown and its pink "!".
  private static readonly Color FailureFill = new(.353f, .165f, .165f),
    FailureMark = new(1, .706f, .659f);

  public MoveView(MoveViewModel vm)
    : base(vm) { }

  public override View Body =>
    If(
        () => VM.Step == ElementNoteModStep.Installing,
        Installing,
        () =>
          If(
            () => VM.Step == ElementNoteModStep.Installed,
            Installed,
            () => If(() => VM.Step == ElementNoteModStep.Failed, Failed, Ask)
          )
      )
      .Padding(new Insets(24, Inset, 24, Inset))
      .Frame(width: Width, alignment: Alignment.Leading);

  private View Ask() =>
    Card(
      MoveBadge.Letter("N"),
      MoveWords.AskTitle,
      MoveWords.AskBody,
      Buttons(MoveWords.Later, "Later", MoveWords.Install, "Install", () => VM.Install)
    );

  private View Installing() =>
    VStack(
      spacing: 0,
      MoveBadge.Letter("N"),
      Title(MoveWords.InstallingTitle).Padding(new Insets(16, 0, 0, 0)),
      new MoveProgressBar(() => VM.Fraction).Padding(new Insets(18, 0, 0, 0)),
      Text(() => MoveWords.Bytes(VM.Received, VM.Total))
        .Font(Font.Callout)
        .Foreground(Colors.Muted)
        .Frame(height: 22, alignment: Alignment.Leading)
        .Padding(new Insets(8, 0, 0, 0))
    );

  private View Installed() =>
    Card(
      MoveBadge.Done(),
      MoveWords.InstalledTitle,
      MoveWords.InstalledBody,
      Buttons(MoveWords.Later, "Later", MoveWords.Quit, "Quit", () => VM.Quit)
    );

  private View Failed() =>
    Card(
      MoveBadge.Plain("!", FailureFill, FailureMark),
      MoveWords.FailedTitle,
      MoveWords.FailedBody,
      Buttons(MoveWords.Close, "Close", MoveWords.Retry, "Retry", () => VM.Install)
    );

  private static View Card(View badge, string title, string body, View buttons) =>
    VStack(
      spacing: 0,
      badge,
      Title(title).Padding(new Insets(16, 0, 0, 0)),
      Text(body).Font(Font.Callout).Foreground(Colors.Muted).Padding(new Insets(8, 0, 0, 0)),
      buttons.Padding(new Insets(24, 0, 0, 0))
    );

  private static View Title(string title) =>
    Text(title).Font(Font.Title.Sized(21)).Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading);

  // The step's other button on a dark fill, then its main one in the highlight
  // color with white words, both rounded squares as the mock-up draws them.
  private View Buttons(
    string other,
    string otherName,
    string main,
    string mainName,
    System.Linq.Expressions.Expression<System.Func<Command>> command
  ) =>
    HStack(
      spacing: 10,
      Spacer(),
      Button(Text(other).LineLimit(1).Padding(0, 18).Frame(height: 40), () => VM.Close, ButtonStyle.Plain)
        .ButtonStyle(Surface(OtherFill))
        .Named(otherName)
        .Frame(height: 40),
      Button(
          Text(main).Foreground(Color.white).LineLimit(1).Padding(0, 18).Frame(height: 40),
          command,
          ButtonStyle.Plain
        )
        .ButtonStyle(Surface(UiPalette.Accent))
        .Named(mainName)
        .Frame(height: 40)
    );

  private static ButtonSurfaceStyle Surface(Color fill) =>
    new(
      fill,
      ButtonRadius,
      hovered: Color.Lerp(fill, Color.white, .1f),
      pressed: Color.Lerp(fill, Color.black, .15f),
      disabled: fill
    );
}
