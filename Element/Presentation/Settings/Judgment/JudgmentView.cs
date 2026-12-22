using Element.Domain.Judgement;
using Element.Presentation.Localization;
using ElementUI;
using static ElementUI.UI;
using T = Element.Presentation.Localization.Strings.Gameplay;

namespace Element.Presentation.Settings.Judgment;

internal sealed class JudgmentView : View<JudgmentViewModel>
{
  public JudgmentView(JudgmentViewModel vm)
    : base(vm) { }

  public override View Body =>
    VStack(
      spacing: 12,
      // The buttons sit beside the hint on a wide window and under it on a narrow one.
      ViewThatFits(
        HStack(spacing: 12, Hint().Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading), Actions())
          .Frame(minWidth: 600, maxWidth: float.PositiveInfinity),
        VStack(spacing: 8, Hint(), Actions())
      ),
      // Three columns where three fit; 226 keeps the widest window (936) at three.
      Grid(minColumnWidth: 212, spacing: 12, maxColumns: 3, Tiles())
    );

  private View Hint() =>
    Text(() => VM.TextLinked ? T.Judgment.HintLinked : T.Judgment.HintUnlinked)
      .Font(Font.Callout)
      .Foreground(Colors.Muted);

  private View Actions() =>
    HStack(
      spacing: 12,
      Button(Text(T.Judgment.ShowAll), () => VM.ShowAll),
      Button(Text(T.Judgment.HideAll), () => VM.HideAll)
    );

  private View[] Tiles()
  {
    View[] tiles = new View[VM.Choices.Length];
    for (int i = 0; i < tiles.Length; i++)
      tiles[i] = Tile(VM.Choices[i]);
    return tiles;
  }

  /// <summary>A tile: its color or picture, its name, and whether it shows. A click flips it.</summary>
  private static View Tile(JudgmentChoice choice) =>
    Button(
      HStack(
          spacing: 12,
          VAlignment.Top,
          Lead(choice).Padding(new Insets(7, 0, 0, 0)),
          VStack(
            spacing: 6,
            Text(choice.Name).Foreground(() => choice.Hidden.Value ? Colors.Muted : Colors.Foreground),
            Text(() => choice.Hidden.Value ? Strings.Common.Hidden : Strings.Common.Shown)
              .Font(Font.Caption)
              .Foreground(() => choice.Hidden.Value ? Colors.Muted : Colors.Accent)
          )
        )
        .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading),
      () => choice.Toggle,
      ButtonStyle.Card
    );

  /// <summary>A popup's color as a dot. A mark's picture is larger, around the same middle, so every name starts on one line.</summary>
  private static View Lead(JudgmentChoice choice)
  {
    View place = Spacer().Frame(width: 8, height: 8);
    return choice.Mark is JudgementMark mark
      ? place.Overlay(new JudgmentMarkView(mark, () => choice.Hidden.Value))
      : place.Background(choice.Tint, 4);
  }
}
