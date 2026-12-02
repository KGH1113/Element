using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.Ui.ColorPicker;

/// <summary>
/// A solid color picked in the place of a keypad: the square over its hue and
/// HEX, as wide and as tall as that place. Its opacity is a field of its own
/// elsewhere. Following the highlight there is no color to pick, so the
/// place shows that color instead. Under it, what else the color can be, as
/// the place allows: a color of its own (while following the highlight), a
/// gradient, a picture.
/// </summary>
internal sealed class ColorPickerCompactView : ColorPickerLayout
{
  private const float Gap = 8,
    OfferHeight = 32;

  private readonly float _width,
    _height;

  public ColorPickerCompactView(ColorPickerViewModel vm, ColorPickerParts parts, float width, float height)
    : base(vm, parts)
  {
    _width = width;
    _height = height;
  }

  public override View Body =>
    If(
        () => !VM.Custom.Value || VM.GradientOffered.Value || VM.ImageShown.Value,
        () => VStack(spacing: Gap, Picked(_height - OfferHeight - Gap), Offers()),
        () => Picked(_height)
      )
      .Frame(width: _width, height: _height, alignment: Alignment.Top);

  // The square and the hue beside it, over the HEX field; following the highlight, that color.
  private View Picked(float height)
  {
    float square = height - FieldHeight - Gap;
    return If(
      () => VM.Custom.Value,
      () =>
        VStack(
          spacing: 0,
          // The hue stands left of the square, so the picker is no wider than its place needs.
          HStack(spacing: Gap, UprightHue(square), Plane(square).Frame(maxWidth: float.PositiveInfinity)),
          HexField().Frame(maxWidth: float.PositiveInfinity, height: FieldHeight).Padding(new Insets(Gap, 0, 0, 0)),
          If(() => VM.Error.Value.Length > 0, () => Error(14).Padding(new Insets(4, 0, 0, 0)))
        ),
      // Following the highlight color there is nothing to pick: the place shows that color.
      () => Spacer().Frame(maxWidth: float.PositiveInfinity, height: height).Background(() => VM.Swatch.Value, 12)
    );
  }

  // What else the color can be, side by side.
  private View Offers() =>
    HStack(
        spacing: Gap,
        If(() => !VM.Custom.Value, () => Offer(L("색 고르기", "Pick a color"), () => VM.OwnColor, "Own color")),
        If(() => VM.GradientOffered.Value, () => Offer(L("그라디언트", "Gradient"), () => VM.IntoGradient, "Make gradient")),
        If(() => VM.ImageShown.Value, () => Offer(L("이미지", "Image"), () => VM.AddImage, "Fill with image"))
      )
      .Frame(maxWidth: float.PositiveInfinity, height: OfferHeight);

  private static View Offer(string words, System.Linq.Expressions.Expression<System.Func<Command>> command, string name) =>
    Button(
        UI.Text(words).Font(Font.Caption.Sized(13)).LineLimit(1).Frame(maxWidth: float.PositiveInfinity, height: OfferHeight),
        command,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(UiPalette.EditorControl, OfferHeight / 2))
      .Named(name);
}
