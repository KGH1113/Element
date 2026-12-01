using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Images
{

/// <summary>
/// One picture of the image list: a card holding the picture on a
/// checkerboard and its name under it, lit and ringed while it is picked.
/// </summary>
internal sealed class ImageTileView : View<ImageTileViewModel>
{
  public const float Width = 80,
    Height = 84,
    Radius = 12,
    Inset = 4,
    PictureWidth = Width - 2 * Inset,
    PictureHeight = Height - 2 * Inset - 3 - NameHeight;

  private const float NameHeight = 14;

  private readonly UiColor _rest = UiPalette.EditorControl;
  private readonly UiColor _lit = Color.Lerp(UiPalette.EditorControl, UiPalette.SoftAccent, .34f);
  private readonly UiColor _ring = UiPalette.SoftAccent;
  private readonly UiColor _noRing = FieldLook.Clear;

  public ImageTileView(ItemSlot<ImageTileViewModel> slot)
    : base(slot) { }

  public override View Body =>
    Button(
        Card(
          ZStack(
              Image(ImageChecker.Of(PictureWidth, PictureHeight), ContentMode.Stretch),
              Image(() => VM.Thumbnail.Value, ContentMode.Fit).Padding(3)
            )
            .Frame(width: PictureWidth, height: PictureHeight)
            .ClipShape(RoundedRectangle(Radius - Inset)),
          Text(VM.Label)
            .Font(Font.Caption.Sized(11))
            .Foreground(() => VM.Picked.Value ? Colors.Foreground : Colors.Muted)
        ),
        () => VM.Pick,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => VM.Picked.Value ? _lit : _rest, Radius))
      .Overlay(
        RoundedRectangle(Radius).Stroke(() => VM.Picked.Value ? _ring : _noRing, FieldLook.Ring).AllowsHitTesting(false)
      )
      .Named("Image " + VM.Name);

  /// <summary>A tile that does something rather than show a picture: an icon over a few words, on the same card.</summary>
  public static View Action(UiIconKind icon, string label, Command command, string name) =>
    Button(
        Card(
          Image(ElementIcons.Of(icon), 24)
            .Foreground(UiPalette.SoftAccent)
            .Frame(width: PictureWidth, height: PictureHeight),
          Text(label).Font(Font.Caption.Sized(11)).Foreground(Colors.Muted)
        ),
        () => command,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(UiPalette.EditorControl, Radius))
      .Named(name);

  // The picture's place over its name, inside the card.
  private static View Card(View picture, View name) =>
    VStack(
        spacing: 3,
        picture,
        name.LineLimit(1).TextAlignment(TextAlign.Center).Frame(width: PictureWidth, height: NameHeight)
      )
      .Padding(Inset)
      .Frame(width: Width, height: Height);
}

}
