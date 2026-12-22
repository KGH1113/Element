using Element.Application.Input;
using Element.Presentation.Localization;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static Element.Presentation.OverlayEditor.Parts.EditorControls;
using static ElementUI.UI;
using Font = ElementUI.Font;
using T = Element.Presentation.Localization.Strings.Canvas;

namespace Element.Presentation.OverlayEditor.Canvas.Toolbar;

/// <summary>
/// The main toolbar: what is selected and the whole layout's actions on top;
/// the selection's scale or Edit button, its actions, Add Element, the
/// highlight color and the default font below; the status line under them.
/// </summary>
internal sealed class ToolbarView : View<ToolbarViewModel>
{
  // The highlight color it is drawn in; the toolbar is drawn again when that changes.
  private readonly UiColor _lit = UiPalette.SoftAccent;

  public ToolbarView(ToolbarViewModel vm)
    : base(vm) { }

  public override View Body =>
    VStack(
        spacing: 0,
        HStack(
            spacing: 8,
            Grip("Drag panel"),
            Text(() => VM.Selection.Value)
              .LineLimit(1)
              .Named("Selection")
              .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading),
            WideButton(
                Text(Strings.Common.Storage)
                  .LineLimit(1)
                  .Foreground(() => VM.StorageOpen.Value ? _lit : Colors.Foreground),
                "Storage toggle",
                () => VM.Storage,
                104,
                36
              )
              .Disabled(() => VM.Floating.Value)
              .Hint(T.Toolbar.StorageHint),
            WideButton(T.Toolbar.ResetAll, "Reset all", () => VM.ResetAll, 104, 36).Disabled(() => VM.Floating.Value),
            HStack(
              spacing: 4,
              IconButton(UiIconKind.Undo, "Undo", Strings.Common.Undo, () => VM.Undo, 36),
              IconButton(UiIconKind.Redo, "Redo", Strings.Common.Redo, () => VM.Redo, 36)
            ),
            WideButton(Strings.Common.Cancel, "Cancel", () => VM.Cancel, 88, 36),
            WideButton(Strings.Common.Save, "Save", () => VM.Save, 104, 36, ButtonStyle.Prominent)
          )
          .Frame(height: 36),
        HairLine.Across().Padding(new Insets(5, 0, 6, 0)),
        If(
          () => VM.Floating.Value,
          () =>
            HStack(
              spacing: 8,
              Text(VM.NativeOrbit ? T.FloatView.TrackpadControls : T.FloatView.MouseControls)
                .Font(Font.Caption)
                .Foreground(Colors.Muted)
                .Frame(maxWidth: float.PositiveInfinity, height: 40),
              // The order panel, which turned it on, steps aside meanwhile: this turns it off, as Esc does.
              WideButton(
                  HStack(spacing: 6, Image(ElementIcons.Of(UiIconKind.Float), 20), Text(T.FloatView.End).LineLimit(1)),
                  "End float view",
                  () => VM.EndFloatView,
                  172,
                  40,
                  ButtonStyle.Prominent
                )
                .Overlay(RoundedRectangle(8).Stroke(_lit, 2).AllowsHitTesting(false))
            ),
          () =>
            HStack(
              spacing: 8,
              // Elements sized in their editor show its Edit button in the scale's place.
              If(
                  () => VM.SizedInEditor.Value,
                  () =>
                    WideButton(
                      Text(() => VM.EditCaption.Value).LineLimit(1),
                      "Edit element",
                      () => VM.Edit,
                      172,
                      40,
                      ButtonStyle.Prominent
                    ),
                  () =>
                    HStack(
                      spacing: 8,
                      IconButton(UiIconKind.Plus, "Increase size", T.Toolbar.Larger, () => VM.Grow, 40),
                      ScaleField(),
                      IconButton(UiIconKind.Minus, "Decrease size", T.Toolbar.Smaller, () => VM.Shrink, 40)
                    )
                )
                .Frame(width: 172, height: 40, alignment: Alignment.Leading),
              Separator(),
              HStack(
                spacing: 4,
                IconButton(UiIconKind.Reset, "Reset element", T.Toolbar.ResetSelected, () => VM.ResetElement, 40),
                SnapButton(),
                DeleteOrHide()
              ),
              Separator(),
              WideButton(T.Toolbar.AddElement, "Add element", () => VM.Add, 132, 40, ButtonStyle.Prominent),
              // What is in front and what is grouped; lit while its panel is open.
              WideButton(
                  HStack(
                      spacing: 6,
                      Image(ElementIcons.Of(UiIconKind.Layers), 20),
                      Text(T.Toolbar.Order).LineLimit(1).Frame(maxWidth: float.PositiveInfinity)
                    )
                    .Foreground(() => VM.LayersOpen.Value ? _lit : Colors.Foreground),
                  "Layers",
                  () => VM.Layers,
                  108,
                  40
                )
                .Hint(T.Toolbar.OrderHint),
              WideButton(
                HStack(
                  spacing: 8,
                  Spacer().Frame(width: 16, height: 16).Background(() => VM.Highlight.Value, 8),
                  Text(T.Toolbar.Highlight).LineLimit(1).Frame(maxWidth: float.PositiveInfinity)
                ),
                "Highlight color",
                () => VM.Color,
                140,
                40
              ),
              // The texts' default font sits beside their highlight color.
              WideButton(
                HStack(
                    spacing: 6,
                    Image(ElementIcons.Of(UiIconKind.Font), 20),
                    Text(Strings.Common.DefaultFont).LineLimit(1).Frame(maxWidth: float.PositiveInfinity)
                  )
                  .Foreground(Ink(() => VM.Font)),
                "Default font",
                () => VM.Font,
                112,
                40
              )
            )
        ),
        Text(() => VM.Status.Text.Value)
          .Font(Font.Caption.Sized(11))
          .Foreground(() => VM.Status.Ink.Value)
          .LineLimit(1)
          .TextAlignment(TextAlign.Center)
          .Named("Status")
          .Frame(maxWidth: float.PositiveInfinity, height: 14)
          .Padding(new Insets(2, 0, 0, 0))
      )
      .Padding(new Insets(12, 12, 4, 12));

  /// <summary>
  /// The selection's scale in percent, typed: applied when typing ends,
  /// refused with the range while it isn't a number in range. A dash for several.
  /// </summary>
  // The game's own pieces can't be deleted: in Delete's place, their eye hides them or shows them again.
  private View DeleteOrHide() =>
    If(
      () => VM.Hides.Value,
      () =>
        If(
          () => VM.PiecesHidden.Value,
          () => IconButton(UiIconKind.Hidden, "Show piece", T.Toolbar.ShowPiece, () => VM.Hide, 40),
          () => IconButton(UiIconKind.Eye, "Hide piece", T.Toolbar.HidePiece, () => VM.Hide, 40)
        ),
      () => IconButton(UiIconKind.Delete, "Delete element", T.Toolbar.DeleteElement, () => VM.Delete, 40)
    );

  private View ScaleField() =>
    EnvironmentReader(environment =>
        HStack(
            spacing: 2,
            TextField(Bind(() => VM.Scale.Value))
              .TextFieldStyle(TextFieldStyle.Plain)
              .InputKind(TextInputKind.Decimal)
              .CharacterLimit(5)
              .TextAlignment(TextAlign.Trailing)
              .OnFocusChanged(InputGate.SetTextEditing)
              .OnEditEnded((_, _) => VM.FinishTyping.TryExecute())
              .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity)
              .Named("Scale percent"),
            Text("%").Font(Font.Caption).Foreground(Colors.Muted).Hidden(() => VM.Several.Value)
          )
          .Padding(new Insets(4, 10, 4, 10))
          .Background(Colors.SurfaceRaised, environment.Theme.CornerRadius, Colors.Line)
      )
      .Disabled(() => !VM.Scalable.Value)
      .Frame(width: 84, height: 40);

  /// <summary>Snapping: the icon takes the highlight while it is on.</summary>
  private View SnapButton()
  {
    UiColor on = UiPalette.SoftAccent;
    return IconButton(
      UiIconKind.Snap,
      "Snapping",
      T.Toolbar.Snapping,
      () => VM.Snap,
      40,
      () => VM.Snapping.Value ? on : Colors.Muted
    );
  }
}
