using ElementUI;
using static Element.Presentation.Ui.Declarative.Controls.SwitchCards;
using static ElementUI.UI;
using T = Element.Presentation.Localization.Strings.Gameplay;

namespace Element.Presentation.Settings.EditorTweaks;

internal sealed class EditorTweaksView : View<EditorTweaksViewModel>
{
  public EditorTweaksView(EditorTweaksViewModel vm)
    : base(vm) { }

  public override View Body =>
    Tabs(Tab("selection", T.Editor.SelectionTab, Selection), Tab("editing", T.Editor.EditingTab, Editing));

  /// <summary>What the selection info shows.</summary>
  private View Selection() =>
    VStack(
      spacing: 12,
      // Two columns where two fit; 305 keeps the widest window (936) at two.
      Grid(minColumnWidth: 305, spacing: 12, Shown()),
      SwitchCard(
        T.Editor.ExcludeLast,
        T.Editor.ExcludeLastDetail,
        Bind(() => VM.Settings.Gameplay.Editor.ExcludeLastInterval),
        () => VM.CanExcludeLastInterval.Value
      )
    );

  private View[] Shown() =>
    new[]
    {
      SwitchCard(T.Editor.TileAngle, T.Editor.TileAngleDetail, Bind(() => VM.Settings.Gameplay.Editor.ShowAngle)),
      SwitchCard(T.Editor.BeatCount, T.Editor.BeatCountDetail, Bind(() => VM.Settings.Gameplay.Editor.ShowBeats)),
      SwitchCard(T.Editor.TileCount, T.Editor.TileCountDetail, Bind(() => VM.Settings.Gameplay.Editor.ShowCount)),
      SwitchCard(T.Editor.Duration, T.Editor.DurationDetail, Bind(() => VM.Settings.Gameplay.Editor.ShowDuration)),
    };

  /// <summary>Fine rotation with its step, and moving event positions with the tiles.</summary>
  private View Editing() =>
    VStack(
      spacing: 12,
      SwitchCard(T.Editor.FineRotation, VM.FineRotationDetail, Bind(() => VM.Settings.Gameplay.Editor.FineRotation)),
      RotationStep(),
      SwitchCard(
        T.Editor.MoveEvents,
        T.Editor.MoveEventsDetail,
        Bind(() => VM.Settings.Gameplay.Editor.SyncEventPositions)
      )
    );

  /// <summary>The step angle: a few common ones, or one typed. It waits while fine rotation is off.</summary>
  private View RotationStep() =>
    VStack(
      spacing: 8,
      VStack(
          spacing: 8,
          Text(T.Editor.StepAngle).Font(Font.Caption).Foreground(Colors.Muted),
          Flow(
            8,
            ForEach(
              VM.Presets,
              preset => preset.Label,
              preset =>
                Button(
                  Text(preset.Value.Label),
                  () => preset.Value.Use,
                  ButtonStyle.Standard,
                  () => preset.Value.Picked.Value
                )
            ),
            TextField(Bind(() => VM.RotationText))
              .CharacterLimit(6)
              // Enter or leaving the field keeps the angle; typing alone doesn't.
              .OnEditEnded((_, _) => VM.CommitRotation.TryExecute())
              .Frame(width: 92)
          )
        )
        .Padding(16)
        .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
        .Background(Colors.Surface, 12)
        .Disabled(() => !VM.Settings.Gameplay.Editor.FineRotation),
      // Only an error takes room: the cards keep their even gaps.
      If(
        () => VM.RotationError.Value.Length > 0,
        () =>
          Text(() => VM.RotationError.Value)
            .Font(Font.Caption)
            .Foreground(Colors.Danger)
            .Padding(new Insets(0, 16, 0, 16))
      )
    );
}
