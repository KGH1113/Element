using Element.Domain.Tweaks;
using Element.Presentation.Localization;
using ElementUI;
using static Element.Presentation.Ui.Declarative.Controls.SwitchCards;
using static ElementUI.UI;
using T = Element.Presentation.Localization.Strings.Gameplay;

namespace Element.Presentation.Settings.Chatter;

internal sealed class ChatterView : View<ChatterViewModel>
{
  public ChatterView(ChatterViewModel vm)
    : base(vm) { }

  public override View Body =>
    VStack(
      spacing: 12,
      SwitchCard(T.Chatter.Title, T.Chatter.Detail, Bind(() => VM.Settings.Gameplay.Chatter.Enabled)),
      Threshold(),
      Text(T.Chatter.ThresholdDetail).Font(Font.Caption).Foreground(Colors.Muted),
      IgnoredKeys(),
      Text(() => T.Chatter.Blocked(VM.Blocked.Value)).Font(Font.Caption).Foreground(Colors.Muted),
      If(() => VM.OtherBlockerRunning, () => Text(T.Chatter.OtherBlocker).Font(Font.Caption).Foreground(Colors.Danger))
    );

  /// <summary>The threshold: dragged, or typed as a whole number of milliseconds. It waits while blocking is off.</summary>
  private View Threshold() =>
    VStack(
        spacing: 8,
        Text(T.Chatter.Threshold).Font(Font.Caption).Foreground(Colors.Muted),
        // The typed field sits beside the slider, or under it where the slider would be too short.
        ViewThatFits(
          HStack(spacing: 12, ThresholdSlider(), ThresholdField())
            .Frame(minWidth: 440, maxWidth: float.PositiveInfinity),
          VStack(spacing: 8, ThresholdSlider(), ThresholdField())
        )
      )
      .Padding(16)
      .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
      .Background(Colors.Surface, 12)
      .Disabled(() => !VM.Settings.Gameplay.Chatter.Enabled);

  private View ThresholdSlider() =>
    Slider(
      null,
      Bind(() => VM.Threshold),
      ChatterFilter.MinimumWindowMs,
      ChatterFilter.MaximumWindowMs,
      step: 1,
      showsValue: false
    );

  private View ThresholdField() =>
    HStack(
      spacing: 12,
      NumberField(null, Bind(() => VM.Threshold), ChatterFilter.MinimumWindowMs, ChatterFilter.MaximumWindowMs)
        .Frame(width: 72),
      Text("ms").Font(Font.Caption).Foreground(Colors.Muted)
    );

  /// <summary>Keys the blocker leaves alone, such as one used for fast jacks: Change keys listens, each key goes on or comes off.</summary>
  private View IgnoredKeys() =>
    VStack(
        spacing: 8,
        Text(T.Chatter.IgnoredKeys).Font(Font.Heading),
        Text(() => VM.Capturing ? T.Chatter.CapturingDetail : T.Chatter.IgnoredKeysDetail)
          .Font(Font.Caption)
          .Foreground(Colors.Muted),
        Text(() => VM.HasIgnoredKeys ? VM.IgnoredKeysLabel : Strings.Common.None)
          .Font(Font.Callout)
          .Foreground(() => VM.HasIgnoredKeys ? Colors.Foreground : Colors.Muted),
        HStack(
            spacing: 8,
            Button(
              Text(() => VM.Capturing ? Strings.Common.Done : T.Chatter.ChangeKeys),
              () => VM.ChangeKeys,
              ButtonStyle.Prominent
            ),
            Button(Text(Strings.Common.Clear), () => VM.ClearKeys)
          )
          .Padding(new Insets(4, 0, 0, 0))
      )
      .Padding(16)
      .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
      .Background(Colors.Surface, 12);
}
