using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Images;

/// <summary>
/// An image's input method, in the keypad's place: a tile that adds files,
/// then every picture of the Images folder, then one that opens the folder.
/// A picked image the folder doesn't have comes first, hollow.
/// </summary>
internal sealed class ImageLibraryView : View<ImageLibraryViewModel>
{
  private const float Gap = KeypadView.Gap;

  private readonly float _height;

  public ImageLibraryView(ImageLibraryViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => _height = height;

  public override View Body =>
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
      .Frame(width: KeypadView.Width, height: _height, alignment: Alignment.TopLeading)
      .Named("Image list");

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

  private readonly UiColor _ring = UiPalette.SoftAccent;
}
