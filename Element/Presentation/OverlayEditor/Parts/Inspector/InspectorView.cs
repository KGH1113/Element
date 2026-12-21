using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementUI;
using UnityEngine.UI;
using static ElementUI.UI;

namespace Element.Presentation.OverlayEditor.Parts.Inspector;

/// <summary>
/// An editor's property column: a heading over a row per property, each
/// naming what it is and showing what it holds; or, while a row's tool is
/// open below, one back row naming that tool. Rows that don't fit above the
/// dock scroll, a slim bar and a fading edge saying more lies beyond.
/// </summary>
internal sealed class InspectorView : View<InspectorViewModel>
{
  public const float RowHeight = InspectorRowStyle.Height,
    BackRowHeight = InspectorRowStyle.BackHeight,
    RowGap = InspectorRowStyle.Gap,
    HeadingHeight = InspectorRowStyle.HeadingHeight;

  private readonly float _most;

  /// <param name="most">How tall the column may be: rows past it scroll.</param>
  public InspectorView(InspectorViewModel vm, float most = float.PositiveInfinity)
    : base(vm) => _most = most;

  public override View Body =>
    If(
        () => VM.ToolOpen.Value,
        () => InspectorRowStyle.Back(() => VM.Open.Value, () => VM.Back, "Inspector back"),
        () =>
          ScrollView(
              // Rows that start a group carry its heading; a column without groups has one heading.
              string.IsNullOrEmpty(VM.Heading)
                ? VStack(
                  spacing: RowGap,
                  ForEach(() => VM.ShownRows.Value, row => row.Name, slot => new InspectorRowView(slot))
                )
                : VStack(
                  spacing: RowGap,
                  InspectorRowStyle.Heading(VM.Heading),
                  ForEach(() => VM.ShownRows.Value, row => row.Name, slot => new InspectorRowView(slot))
                )
            )
            .Configure<ScrollRect>(scroll =>
            {
              scroll.scrollSensitivity = 34;
              scroll.inertia = !EnvironmentValue(EditorEnvironment.ReduceMotion);
            })
            // A slim bar and a fading edge say more rows lie beyond what shows.
            .Configure<ScrollRect>(scroll => UiScrollCues.Add(scroll, UiPalette.EditorDim, 0))
            .Named("Inspector rows")
            .Frame(maxWidth: float.PositiveInfinity, maxHeight: _most, alignment: Alignment.TopLeading)
      )
      // As wide as the panel: the column, or with a tool open as wide as the tool.
      .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading);
}
