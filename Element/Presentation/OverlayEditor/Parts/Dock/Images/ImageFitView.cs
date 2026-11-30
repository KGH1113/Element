using Element.Configuration.Overlay;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Images;

/// <summary>
/// An image's fit, in the keypad's place: three keys one under another, each
/// drawing the picture in the same wide frame as that fit would, its name
/// beside it. The one the image has is lit.
/// </summary>
internal sealed class ImageFitView : View<ImageFitViewModel>
{
  private const float Gap = KeypadView.Gap,
    FrameWidth = 132,
    Radius = 14;

  private readonly UiColor _rest = UiPalette.EditorControl;
  private readonly UiColor _lit = Color.Lerp(UiPalette.EditorControl, UiPalette.SoftAccent, .34f);
  private readonly UiColor _edge = UiPalette.SoftAccent;
  private readonly UiColor _noEdge = FieldLook.Clear;
  private readonly float _height;

  public ImageFitView(ImageFitViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => _height = height;

  private float KeyHeight => (_height - 2 * Gap) / 3;

  public override View Body =>
    VStack(
        spacing: Gap,
        Key(OverlayImageFit.Fit, L("맞추기", "Fit"), VM.PickFit),
        Key(OverlayImageFit.Fill, L("채우기", "Fill"), VM.PickFill),
        Key(OverlayImageFit.Stretch, L("늘리기", "Stretch"), VM.PickStretch)
      )
      .Frame(width: KeypadView.Width, height: _height, alignment: Alignment.Top);

  private View Key(OverlayImageFit fit, string label, Command pick)
  {
    float frameHeight = KeyHeight - 16;
    ContentMode mode = fit switch
    {
      OverlayImageFit.Fill => ContentMode.Fill,
      OverlayImageFit.Stretch => ContentMode.Stretch,
      _ => ContentMode.Fit,
    };
    return Button(
        HStack(
            spacing: 14,
            ZStack(
                Image(ImageChecker.Of(FrameWidth, frameHeight), ContentMode.Stretch),
                Image(() => VM.Picture.Value, mode)
              )
              .Frame(width: FrameWidth, height: frameHeight)
              .ClipShape(RoundedRectangle(8)),
            Text(label).Font(Font.Body.Sized(17)).LineLimit(1),
            Spacer()
          )
          .Padding(new Insets(0, 8, 0, 8))
          .Frame(maxWidth: float.PositiveInfinity, height: KeyHeight, alignment: Alignment.Leading),
        () => pick,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => VM.Picked.Value == fit ? _lit : _rest, Radius))
      .Overlay(
        RoundedRectangle(Radius)
          .Stroke(() => VM.Picked.Value == fit ? _edge : _noEdge, FieldLook.Edge)
          .AllowsHitTesting(false)
      )
      .Named("Fit " + fit);
  }
}
