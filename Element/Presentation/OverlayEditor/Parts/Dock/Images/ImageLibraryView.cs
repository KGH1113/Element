using Element.Configuration.Overlay;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Images;

/// <summary>
/// An image's input method, in the keypad's place. On top, the image's own
/// look: three keys drawing the picture as it fits, fills or stretches in a
/// wide frame, and the tint's key, which opens the tint's color in this
/// place. Under them, the pictures: a tile that adds files, every picture of
/// the Images folder, and one that opens the folder (a picked image the
/// folder doesn't have comes first, hollow).
/// </summary>
internal sealed class ImageLibraryView : View<ImageLibraryViewModel>
{
  private const float Gap = KeypadView.Gap,
    BarHeight = 56,
    FitWidth = 64,
    FrameWidth = 52,
    FrameHeight = 30,
    KeyRadius = 12;

  private readonly UiColor _rest = UiPalette.EditorControl;
  private readonly UiColor _lit = Color.Lerp(UiPalette.EditorControl, UiPalette.SoftAccent, .34f);
  private readonly UiColor _ring = UiPalette.SoftAccent;
  private readonly UiColor _noRing = FieldLook.Clear;
  private readonly float _height;

  public ImageLibraryView(ImageLibraryViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => _height = height;

  // The image's look on top, always in the same place; the pictures fill the rest below it.
  public override View Body =>
    VStack(
        spacing: Gap,
        HStack(
          spacing: Gap,
          FitKey(OverlayImageFit.Fit, VM.PickFit),
          FitKey(OverlayImageFit.Fill, VM.PickFill),
          FitKey(OverlayImageFit.Stretch, VM.PickStretch),
          TintKey()
        ),
        ScrollView(
            Grid(
              ImageTileView.Width,
              Gap,
              4,
              ImageTileView.Action(
                VM.CanPickFiles ? UiIconKind.Plus : UiIconKind.Folder,
                VM.CanPickFiles ? L("파일 추가", "Add files") : L("폴더 열기", "Open folder"),
                VM.Add,
                "Add image files"
              ),
              If(() => VM.Missing.Value.Length > 0, Missing),
              ForEach(() => VM.Tiles, tile => tile.Name, slot => new ImageTileView(slot)),
              If(
                () => VM.CanPickFiles,
                () => ImageTileView.Action(UiIconKind.Folder, L("폴더", "Folder"), VM.Folder, "Open images folder")
              )
            )
          )
          .Frame(width: KeypadView.Width, height: _height - BarHeight - Gap, alignment: Alignment.TopLeading)
          .Named("Image list")
      )
      .Frame(width: KeypadView.Width, height: _height, alignment: Alignment.TopLeading);

  // A fit as the picture shows it, in the same wide frame each.
  private View FitKey(OverlayImageFit fit, Command pick)
  {
    ContentMode mode = fit switch
    {
      OverlayImageFit.Fill => ContentMode.Fill,
      OverlayImageFit.Stretch => ContentMode.Stretch,
      _ => ContentMode.Fit,
    };
    return Button(
        ZStack(
            Image(ImageChecker.Of(FrameWidth, FrameHeight), ContentMode.Stretch),
            Image(() => VM.Picture.Value, mode)
          )
          .Frame(width: FrameWidth, height: FrameHeight)
          .ClipShape(RoundedRectangle(5))
          .Frame(width: FitWidth, height: BarHeight),
        () => pick,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => VM.Fit.Value == fit ? _lit : _rest, KeyRadius))
      .Overlay(
        RoundedRectangle(KeyRadius)
          .Stroke(() => VM.Fit.Value == fit ? _ring : _noRing, FieldLook.Edge)
          .AllowsHitTesting(false)
      )
      .Named("Fit " + fit);
  }

  // The tint: its color as a dot, and its name.
  private View TintKey() =>
    Button(
        HStack(
            spacing: 8,
            Spacer().Frame(width: 16, height: 16).Background(() => VM.Tint.Value, 8),
            Text(L("색 입히기", "Tint")).Font(Font.Body.Sized(14)).LineLimit(1)
          )
          .Frame(maxWidth: float.PositiveInfinity, height: BarHeight),
        () => VM.OpenTint,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(_rest, KeyRadius))
      .Frame(maxWidth: float.PositiveInfinity, height: BarHeight)
      .Named("Image tint");

  // The picked image, gone from the folder: a hollow card under its name, ringed as picked.
  private View Missing() =>
    VStack(
        spacing: 3,
        Image(ElementIcons.Of(UiIconKind.Image), 24)
          .Foreground(Colors.Muted)
          .Frame(width: ImageTileView.PictureWidth, height: ImageTileView.PictureHeight),
        Text(() => VM.Missing.Value)
          .Font(Font.Caption.Sized(11))
          .Foreground(Colors.Danger)
          .LineLimit(1)
          .TextAlignment(TextAlign.Center)
          .Frame(width: ImageTileView.PictureWidth, height: 14)
      )
      .Padding(ImageTileView.Inset)
      .Frame(width: ImageTileView.Width, height: ImageTileView.Height)
      .Overlay(RoundedRectangle(ImageTileView.Radius).Stroke(_ring, FieldLook.Ring))
      .Named("Missing image");
}
