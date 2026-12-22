using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Graphics;
using ElementUI;
using static Element.Presentation.OverlayEditor.Parts.EditorControls;
using static ElementUI.UI;
using T = Element.Presentation.Localization.Strings.Canvas;

namespace Element.Presentation.OverlayEditor.Canvas.ElementBar;

/// <summary>
/// The element toolbar for several: six ways to line them up, two to space
/// them evenly, then Group, or the group's name and Ungroup when the
/// selection is one group.
/// </summary>
internal sealed class ArrangeView : View<ArrangeViewModel>
{
  public ArrangeView(ArrangeViewModel vm)
    : base(vm) { }

  public override View Body =>
    HStack(
        spacing: 8,
        Grip("Drag element toolbar"),
        HStack(
          spacing: 4,
          IconButton(UiIconKind.AlignLeft, "Align left", T.Arrange.AlignLeft, () => VM.AlignLeft, 36),
          IconButton(UiIconKind.AlignCenter, "Align center", T.Arrange.AlignCenter, () => VM.AlignCenter, 36),
          IconButton(UiIconKind.AlignRight, "Align right", T.Arrange.AlignRight, () => VM.AlignRight, 36),
          IconButton(UiIconKind.AlignTop, "Align top", T.Arrange.AlignTop, () => VM.AlignTop, 36),
          IconButton(UiIconKind.AlignMiddle, "Align middle", T.Arrange.AlignMiddle, () => VM.AlignMiddle, 36),
          IconButton(UiIconKind.AlignBottom, "Align bottom", T.Arrange.AlignBottom, () => VM.AlignBottom, 36)
        ),
        Separator(),
        HStack(
          spacing: 4,
          IconButton(
            UiIconKind.DistributeHorizontal,
            "Space across",
            T.Arrange.DistributeHorizontal,
            () => VM.DistributeHorizontal,
            36
          ),
          IconButton(
            UiIconKind.DistributeVertical,
            "Space down",
            T.Arrange.DistributeVertical,
            () => VM.DistributeVertical,
            36
          )
        ),
        Separator(),
        If(
          () => VM.GroupName.Value.Length > 0,
          () =>
            HStack(
              spacing: 8,
              Text(() => VM.GroupName.Value).LineLimit(1).Foreground(Colors.Muted).Frame(maxWidth: 120),
              WideButton(Labelled(UiIconKind.Ungroup, T.Group.Ungroup), "Ungroup", () => VM.Ungroup, 124, 36)
                .Hint(T.Group.UngroupHint)
            ),
          () =>
            WideButton(
                Labelled(UiIconKind.Group, T.Group.Make),
                "Group",
                () => VM.Group,
                // Room for "Group" beside its icon, not only "묶기".
                100,
                36,
                ButtonStyle.Prominent
              )
              .Hint(T.Group.MakeHint)
        )
      )
      .Padding(new Insets(10, 10, 10, 8));

  private static View Labelled(UiIconKind icon, string label) =>
    HStack(spacing: 6, Image(ElementIcons.Of(icon), 18), Text(label).LineLimit(1));
}
