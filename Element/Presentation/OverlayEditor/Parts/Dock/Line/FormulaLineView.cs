using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementUI;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Line;

/// <summary>
/// The dock's line: the open field's mark, whose it is and its name, then
/// its pieces laid out in place (a function's slots in a row after its name,
/// a size smaller, each a click away), and the result on the right. A long
/// line scrolls sideways, by the wheel too, its sides fading where more lies. A field picked from a fixed set
/// (a font) shows its one choice as a picked value. A long line scrolls
/// sideways. With nothing open it is clear. When what was asked can't be
/// done, it shakes.
/// </summary>
internal sealed class FormulaLineView : View<LineViewModel>
{
  public const float Height = 54;

  private readonly UiColor _ring = Ui.Theme.UiPalette.SoftAccent;

  public FormulaLineView(LineViewModel vm)
    : base(vm) { }

  public override View Body =>
    If(
        () => VM.Open,
        () =>
          HStack(
              spacing: 10,
              Who(),
              If(
                () => VM.Choosing,
                () => Choice().Frame(maxWidth: float.PositiveInfinity, height: Height, alignment: Alignment.Leading),
                // A line that starts with a function laid out shows from its start, so its name stays in view.
                () => If(() => VM.FunctionLeads, () => Pieces(Alignment.Leading), () => Pieces(Alignment.Trailing))
              ),
              HStack(
                spacing: 6,
                If(
                  () => VM.ResultHasSwatch,
                  () => Spacer().Frame(width: 16, height: 16).Background(() => VM.ResultSwatch, 8)
                ),
                Text(() => VM.Result)
                  .Font(Font.Body.Sized(20))
                  .Foreground(Ui.Theme.UiPalette.SoftAccent)
                  .LineLimit(1)
                  .Named("Result")
              )
            )
            // "No" is a shake, not a sentence; into a slot or out of one, the line comes from that side.
            .Offset(x: () => VM.Shake.X + VM.SlideX)
            .Opacity(() => VM.SlideOpacity)
      )
      .Frame(maxWidth: float.PositiveInfinity, height: Height);

  // The open field's pieces, scrolling sideways when long, kept in view from <paramref name="anchor"/>.
  // Its sides fade where more lies beyond, and the mouse wheel scrolls it sideways.
  private View Pieces(Alignment anchor) =>
    ScrollView(Axis.Horizontal, new LineSlotView(VM.Root, VM))
      .DefaultScrollAnchor(anchor)
      .Configure<UnityEngine.UI.ScrollRect>(scroll => UiScrollCues.AddSideways(scroll, UiPalette.EditorDim))
      .Frame(maxWidth: float.PositiveInfinity, height: Height)
      .Named("Formula line");

  // What is open: its mark, whose it is, its name and "=".
  private View Who() =>
    HStack(
      spacing: 6,
      If(
        () => VM.Choosing,
        () => Switch(() => VM.ChoiceGlyph, glyph => TypeMarks.Mark(glyph, 18)),
        () => TypeMarks.Mark(() => VM.Type, 18)
      ),
      If(
        () => VM.Whose.Length > 0,
        () => Text(() => VM.Whose).Font(Font.Body.Sized(16)).Foreground(Colors.Muted).LineLimit(1).Named("Whose")
      ),
      Text(() => VM.Name).Font(Font.Body.Sized(16).Bolded()).Foreground(Colors.Foreground).LineLimit(1).Named("Name"),
      Text("=").Font(Font.Body.Sized(16)).Foreground(Colors.Muted)
    );

  // The one thing a field picked from a fixed set holds: a picked value's pill, with the field's own mark.
  private View Choice() =>
    HStack(
        spacing: 6,
        Switch(() => VM.ChoiceGlyph, glyph => TypeMarks.Mark(glyph, 18)),
        Text(() => VM.ChoiceLabel).Font(Font.Body.Sized(17)).Foreground(Colors.Foreground).LineLimit(1).Named("Choice")
      )
      .Padding(new Insets(0, 7, 0, 12))
      .Frame(height: LinePieceView.ChipHeight)
      .Background(FieldLook.Chip, LinePieceView.ChipHeight / 2)
      .Overlay(Capsule().Stroke(() => _ring, FieldLook.Ring));
}
