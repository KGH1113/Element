using Element.Presentation.Localization;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static ElementUI.UI;
using Font = ElementUI.Font;
using T = Element.Presentation.Localization.Strings.Colors;

namespace Element.Presentation.Ui.ColorPicker;

/// <summary>
/// The picker laid out borderless for the panel beside it, such as the
/// keypad below it: no card, title or close; whoever places it names the
/// color and closes it. An overlay element's own color takes two columns: the
/// color on the left (the square, hue and opacity), and on the right
/// Highlight/Custom, the color bar once it is a gradient, and its numbers.
/// Following the highlight there is no color to pick, so only the right column
/// stays, with the opacity bar. A tall inspector keeps all of them in a
/// single stack. Other colors take one column.
/// </summary>
internal sealed class ColorPickerColumnsView : ColorPickerLayout
{
  public const float Gap = 20,
    TwoColumnWidth = Column * 2 + Gap,
    Height = 290;

  private const float BarsHeight = ColorSliderView.Height * 2 + 8,
    PlaneHeight = Height - BarsHeight,
    ButtonHeight = 36;

  internal enum Arrangement
  {
    Plain,
    SideBySide,
    SeparatePlane,
    Stacked,
  }

  private readonly Arrangement _layout;
  private readonly float _width;

  public ColorPickerColumnsView(ColorPickerViewModel vm, ColorPickerParts parts, Arrangement layout, float width)
    : base(vm, parts)
  {
    _layout = layout;
    _width = width;
  }

  public override View Body =>
    _layout == Arrangement.SideBySide
      ? HStack(
          spacing: 0,
          alignment: VAlignment.Top,
          If(
            () => VM.Custom.Value,
            () =>
              OwnColor()
                .Frame(width: Column, height: Height, alignment: Alignment.Top)
                .Padding(new Insets(0, 0, 0, Gap))
          ),
          // One column of controls in both cases: the color bar and the numbers live in it.
          Controls().Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Top)
        )
        .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading)
    : _layout == Arrangement.Plain
      ? OwnColumn().Frame(width: Column).Frame(width: _width, height: Height, alignment: Alignment.Top)
    : Controls().Frame(width: _width, alignment: Alignment.Top);

  // A color of its own: the square, large, over its hue and opacity.
  private View OwnColor() => VStack(spacing: 0, Plane(PlaneHeight), Hue().Padding(new Insets(8, 0, 0, 0)), Opacity());

  // One column from the top; each part brings its own gap, so one that isn't shown leaves none.
  private View Controls() =>
    VStack(
      spacing: 0,
      Source(),
      If(
        () => VM.GradientOn.Value,
        () =>
          new HostedRect(
            Parts.Gradient.Root,
            Parts.Park,
            float.NaN,
            () => VM.BarHeight.Value,
            Parts.Gradient.Layout
          ).Padding(new Insets(10, 0, 0, 0))
      ),
      // The marker extends ten units outside the plane at its corners.
      _layout == Arrangement.Stacked
        ? If(() => VM.Custom.Value, () => OwnColor().Padding(new Insets(12, 10, 0, 10)))
        : null,
      If(
        () => VM.Custom.Value,
        () =>
          VStack(
              spacing: 0,
              HexField().Frame(maxWidth: float.PositiveInfinity, height: FieldHeight),
              If(
                () => VM.Refused.Value != ColorPickerViewModel.Refusal.None,
                () => Error(14).Padding(new Insets(4, 0, 0, 0))
              )
            )
            .Padding(new Insets(12, 0, 0, 0)),
        () => Opacity().Padding(new Insets(10, 0, 0, 0))
      ),
      HStack(
          spacing: 8,
          WideOpacityBox(),
          If(
            () => VM.PositionShown.Value,
            () =>
              new HostedRect(Parts.Gradient.PositionSlot, Parts.Park, float.NaN, FieldHeight).Frame(
                maxWidth: float.PositiveInfinity,
                height: FieldHeight
              )
          )
        )
        .Frame(maxWidth: float.PositiveInfinity, height: FieldHeight)
        .Padding(new Insets(8, 0, 0, 0)),
      // Unlike the text and shape editors, a mod inspector has no formula dock
      // from which to turn its first color into a gradient.
      _layout == Arrangement.Stacked
        ? If(
          () => VM.CanMakeGradient.Value,
          () =>
            Button(
                HStack(
                    6,
                    VAlignment.Center,
                    Image(ElementIcons.Of(UiIconKind.Plus), 14),
                    UI.Text(T.Gradient.Create).Font(Font.Caption).LineLimit(1)
                  )
                  .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity),
                () => VM.MakeGradient,
                ButtonStyle.Plain
              )
              .ButtonStyle(new ButtonSurfaceStyle(UiPalette.Surface, 8))
              .Named("Make gradient")
              .Frame(maxWidth: float.PositiveInfinity, height: ButtonHeight)
              .Padding(new Insets(12, 0, 0, 0))
        )
        : null
    );
}
