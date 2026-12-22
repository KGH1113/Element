using Element.Configuration.Overlay;
using Element.Presentation.Localization;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Inspector;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Font = ElementUI.Font;
using T = Element.Presentation.Localization.Strings.EditorParts;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Images;

/// <summary>
/// An image's input method, in the keypad's place, in two tabs. Image: the
/// Images folder's line (which opens it), then an upload tile and the
/// folder's pictures. Style: the fit (three keys drawing the picture each
/// way, named), then the style fields (the two flips, keeping the picture's
/// ratio, the tint), rows like the column's that open in the dock.
/// </summary>
internal sealed class ImageLibraryView : View<ImageLibraryViewModel>
{
  private const float Gap = KeypadView.Gap,
    TabHeight = 34,
    FolderHeight = 24,
    FitHeight = 66,
    FrameWidth = 56,
    FrameHeight = 32,
    Radius = 10;

  // What the folder's line says: where uploads are copied to, inside the mod.
  private const string FolderPath = "Mods/Element/Images";

  private readonly UiColor _rest = UiPalette.EditorControl;
  private readonly UiColor _lit = Color.Lerp(UiPalette.EditorControl, UiPalette.SoftAccent, .34f);
  private readonly UiColor _ring = UiPalette.SoftAccent;
  private readonly UiColor _noRing = FieldLook.Clear;
  private readonly float _height;

  public ImageLibraryView(ImageLibraryViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => _height = height;

  private float Room => _height - TabHeight - Gap;

  public override View Body =>
    VStack(
        spacing: Gap,
        HStack(
          spacing: Gap,
          Tab(ImageTab.Image, Strings.Common.Image, VM.ShowImage),
          Tab(ImageTab.Style, Strings.Common.Style, VM.ShowStyle)
        ),
        Switch(() => VM.Tab.Value, tab => tab == ImageTab.Style ? Style() : Pictures())
          .Frame(width: KeypadView.Width, height: Room, alignment: Alignment.TopLeading)
      )
      .Frame(width: KeypadView.Width, height: _height, alignment: Alignment.TopLeading);

  private View Tab(ImageTab tab, string label, Command show) =>
    Button(
        Text(label)
          .Font(Font.Body.Sized(14))
          .LineLimit(1)
          .TextAlignment(TextAlign.Center)
          .Frame(maxWidth: float.PositiveInfinity, height: TabHeight, alignment: Alignment.Center),
        () => show,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => VM.Tab.Value == tab ? _lit : _rest, Radius))
      .Overlay(
        RoundedRectangle(Radius)
          .Stroke(() => VM.Tab.Value == tab ? _ring : _noRing, FieldLook.Edge)
          .AllowsHitTesting(false)
      )
      .Frame(maxWidth: float.PositiveInfinity, height: TabHeight)
      .Named("Image tab " + tab);

  // ---- Image ----

  private View Pictures() =>
    VStack(
      spacing: 6,
      Button(
          HStack(
              spacing: 6,
              Image(ElementIcons.Of(UiIconKind.Folder), 15).Foreground(Colors.Muted),
              Text(FolderPath).Font(Font.Caption.Sized(12)).Foreground(Colors.Muted).LineLimit(1),
              Spacer()
            )
            .Padding(new Insets(0, 8, 0, 8))
            .Frame(maxWidth: float.PositiveInfinity, height: FolderHeight),
          () => VM.Folder,
          ButtonStyle.Plain
        )
        .ButtonStyle(SurfaceHover.Of(8))
        .Named("Open images folder"),
      ScrollView(
          Grid(
            ImageTileView.Width,
            Gap,
            4,
            ImageTileView.Action(
              VM.CanPickFiles ? UiIconKind.Upload : UiIconKind.Folder,
              VM.CanPickFiles ? Strings.Common.Upload : Strings.Common.OpenFolder,
              VM.Upload,
              "Upload images"
            ),
            If(() => VM.Missing.Value.Length > 0, Missing),
            ForEach(() => VM.Tiles, tile => tile.Name, slot => new ImageTileView(slot))
          )
        )
        .Frame(width: KeypadView.Width, height: Room - FolderHeight - 6, alignment: Alignment.TopLeading)
        .Named("Image list")
    );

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

  // ---- Style ----

  // The fit on top, then the style fields, each a field like the column's.
  private View Style() =>
    VStack(
      spacing: Gap,
      HStack(
        spacing: Gap,
        FitKey(OverlayImageFit.Fit, T.Images.Fit, VM.PickFit),
        FitKey(OverlayImageFit.Fill, T.Images.Fill, VM.PickFill),
        FitKey(OverlayImageFit.Stretch, T.Images.Stretch, VM.PickStretch)
      ),
      VStack(
        spacing: InspectorRowStyle.Gap,
        ForEach(VM.Fields, field => field.Name, slot => new InspectorRowView(slot))
      )
    );

  // A fit as the picture shows it, in the same wide frame each, named under it.
  private View FitKey(OverlayImageFit fit, string label, Command pick)
  {
    ContentMode mode = fit switch
    {
      OverlayImageFit.Fill => ContentMode.Fill,
      OverlayImageFit.Stretch => ContentMode.Stretch,
      _ => ContentMode.Fit,
    };
    return Button(
        VStack(
            spacing: 4,
            HAlignment.Center,
            ZStack(
                Image(ImageChecker.Of(FrameWidth, FrameHeight), ContentMode.Stretch),
                Image(() => VM.Picture.Value, mode)
              )
              .Frame(width: FrameWidth, height: FrameHeight)
              .ClipShape(RoundedRectangle(5)),
            Text(label)
              .Font(Font.Caption.Sized(12))
              .LineLimit(1)
              .TextAlignment(TextAlign.Center)
              .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Center)
          )
          .Frame(maxWidth: float.PositiveInfinity, height: FitHeight, alignment: Alignment.Center),
        () => pick,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => VM.Fit.Value == fit ? _lit : _rest, Radius))
      .Overlay(
        RoundedRectangle(Radius)
          .Stroke(() => VM.Fit.Value == fit ? _ring : _noRing, FieldLook.Edge)
          .AllowsHitTesting(false)
      )
      .Frame(maxWidth: float.PositiveInfinity, height: FitHeight)
      .Named("Fit " + fit);
  }
}
