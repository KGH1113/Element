using ElementUI;
using static Element.Presentation.Ui.Declarative.Controls.SwitchCards;
using static ElementUI.UI;
using T = Element.Presentation.Localization.Strings.Gameplay;

namespace Element.Presentation.Settings.JudgmentLimit;

/// <summary>
/// The limit's switch, the judgments on a meter like the game's own, and what a limited one
/// does. Both wait while the limit is off.
/// </summary>
internal sealed class JudgmentLimitView : View<JudgmentLimitViewModel>
{
  private const float Gap = 2,
    BandHeight = 76,
    Radius = 12,
    // The middle band gives way first, down to its name.
    MiddleMinWidth = 84,
    PickerWidth = 372;

  // Shared out like the game's meter, with room for each name in either language. The middle one takes the rest.
  private static readonly float[] Widths = { 85, 92, 118, 102, float.NaN, 102, 118, 92, 85 };
  private const float RowMinWidth = 2 * (85 + 92 + 118 + 102) + MiddleMinWidth + 8 * Gap;

  public JudgmentLimitView(JudgmentLimitViewModel vm)
    : base(vm) { }

  public override View Body =>
    VStack(
      spacing: 12,
      SwitchCard(
        T.JudgmentLimit.Title,
        T.JudgmentLimit.Detail,
        Bind(() => VM.Settings.Gameplay.JudgementLimit.Enabled)
      ),
      // One row, or early, perfect and late under each other on a window too narrow for the names.
      ViewThatFits(
          Meter().Frame(minWidth: RowMinWidth, maxWidth: float.PositiveInfinity),
          VStack(spacing: Gap, Third(0), Third(3), Third(6))
        )
        .Opacity(() => VM.Settings.Gameplay.JudgementLimit.Enabled ? 1f : .42f)
        .Disabled(() => !VM.Settings.Gameplay.JudgementLimit.Enabled),
      WhenLimited().Disabled(() => !VM.Settings.Gameplay.JudgementLimit.Enabled)
    );

  private View Meter()
  {
    View[] bands = new View[VM.Bands.Length];
    for (int i = 0; i < bands.Length; i++)
      bands[i] = float.IsNaN(Widths[i])
        ? Band(i, 0, 0).Frame(minWidth: MiddleMinWidth, maxWidth: float.PositiveInfinity)
        : Band(i, i == 0 ? Radius : 0, i == bands.Length - 1 ? Radius : 0).Frame(width: Widths[i]);
    return HStack(spacing: Gap, bands);
  }

  private View Third(int first) =>
    HStack(
      spacing: Gap,
      Band(first, Radius, 0).Frame(maxWidth: float.PositiveInfinity),
      Band(first + 1, 0, 0).Frame(maxWidth: float.PositiveInfinity),
      Band(first + 2, 0, Radius).Frame(maxWidth: float.PositiveInfinity)
    );

  /// <summary>A judgment's band: its name and whether it is allowed, on its color.</summary>
  private View Band(int index, float left, float right)
  {
    JudgmentBandViewModel band = VM.Bands[index];
    return VStack(
        spacing: 6,
        HAlignment.Center,
        // The longest English names take two lines on the narrowest window.
        Text(band.Name)
          .LineLimit(2)
          .TextAlignment(TextAlign.Center)
          .Foreground(() => JudgmentBandLook.Name(band.Tint, band.Limited.Value)),
        Text(() => band.Limited.Value ? T.JudgmentLimit.Limited : T.JudgmentLimit.Allowed)
          .Font(Font.Caption)
          .LineLimit(1)
          .Foreground(() => JudgmentBandLook.State(band.Tint, band.Limited.Value))
      )
      .Animation(JudgmentBandSurfaceView.Turning, () => band.Limited.Value)
      .Frame(maxWidth: float.PositiveInfinity, height: BandHeight, alignment: Alignment.Center)
      .Background(new JudgmentBandSurfaceView(VM, index, left, right))
      .Offset(x: () => band.Shake.X);
  }

  /// <summary>What a limited judgment does: its choices beside what the picked one means, or under it on a narrow window.</summary>
  private View WhenLimited() =>
    ViewThatFits(
        HStack(
            spacing: 16,
            Meaning().Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading),
            Choices().Frame(width: PickerWidth)
          )
          .Frame(minWidth: 700, maxWidth: float.PositiveInfinity),
        VStack(spacing: 12, Meaning(), Choices())
      )
      .Padding(16)
      .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
      .Background(Colors.Surface, 12);

  private View Meaning() =>
    EnvironmentReader(environment =>
      VStack(
        spacing: 4,
        Text(T.JudgmentLimit.WhenLimited)
          .Font(Font.Heading.Sized(17))
          .Foreground(() => environment.IsEnabled ? Colors.Foreground : Colors.Muted),
        Text(() => VM.ActionDetail.Value).Font(Font.Caption).Foreground(Colors.Muted)
      )
    );

  private View Choices() =>
    Picker("", new[] { T.JudgmentLimit.Fail, T.JudgmentLimit.Restart, T.JudgmentLimit.Ignore }, Bind(() => VM.Action));
}
