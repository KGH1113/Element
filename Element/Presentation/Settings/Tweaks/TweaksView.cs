using System;
using System.Linq.Expressions;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Graphics;
using ElementUI;
using static Element.Presentation.Ui.Declarative.Controls.SwitchCards;
using static ElementUI.UI;
using T = Element.Presentation.Localization.Strings.Settings;

namespace Element.Presentation.Settings.Tweaks;

internal sealed class TweaksView : View<TweaksViewModel>
{
  public TweaksView(TweaksViewModel vm)
    : base(vm) { }

  public override View Body =>
    VStack(
      spacing: 12,
      Link(T.Tweaks.Editor, T.Tweaks.EditorDetail, () => VM.OpenEditor),
      // Two by two on a wide window, so the page fits without scrolling.
      Grid(
        minColumnWidth: 374,
        spacing: 12,
        Link(T.Tweaks.Judgment, T.Tweaks.JudgmentDetail, () => VM.OpenJudgment),
        Link(T.Tweaks.JudgmentLimit, T.Tweaks.JudgmentLimitDetail, () => VM.OpenJudgmentLimit),
        Link(T.Tweaks.Planets, T.Tweaks.PlanetsDetail, () => VM.OpenPlanets),
        Link(T.Tweaks.Chatter, T.Tweaks.ChatterDetail, () => VM.OpenChatter)
      ),
      Grid(minColumnWidth: 374, spacing: 12, Switches())
    );

  private View[] Switches()
  {
    View record = SwitchCard(T.Tweaks.RecordMode, T.Tweaks.RecordModeDetail, Bind(() => VM.Settings.RecordMode));
    if (!VM.HasTrackpad)
      return new[] { record };
    return new[]
    {
      record,
      SwitchCard(T.Tweaks.Trackpad, T.Tweaks.TrackpadDetail, Bind(() => VM.Settings.NativeEditorTrackpad)),
    };
  }

  /// <summary>A card that opens a page: its name, what it holds, and an arrow.</summary>
  private static View Link(string title, string detail, Expression<Func<Command>> open) =>
    Button(
      HStack(
          spacing: 16,
          VStack(spacing: 4, Text(title).Font(Font.Heading), Text(detail).Font(Font.Caption).Foreground(Colors.Muted))
            .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading),
          Image(ElementIcons.Of(UiIconKind.PageForward), 20).Foreground(Colors.Accent)
        )
        .Frame(maxWidth: float.PositiveInfinity, minHeight: 40, alignment: Alignment.Leading),
      open,
      ButtonStyle.Card
    );
}
