using Element.Application.Layout;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Images;
using Element.Domain.Overlay.Shape;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Shape;
using Element.Presentation.OverlayEditor.Canvas;
using Element.Presentation.OverlayEditor.Canvas.AddMenu;
using Element.Presentation.OverlayEditor.ShapeEditor;
using Element.Presentation.Ui.Graphics;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.Kinds;

/// <summary>
/// Images: a square shape filled with a picture of the Images folder, kept
/// in the picture's ratio. It is edited in the shape editor, which opens on
/// the picture list; a new image the player leaves without a picture goes.
/// </summary>
internal sealed class ImageKind : ContentElementKind<ShapeOverlayElement>
{
  public ImageKind(ICanvasContext context, ICanvasActions canvas)
    : base(context, canvas) { }

  public override bool Owns(IOverlayLayoutTarget target) => target is ShapeOverlayElement shape && shape.IsImage;

  public override string Label(IOverlayLayoutTarget target) => ((ShapeOverlayElement)target).Label;

  public override string KindName(IOverlayLayoutTarget target) => L("이미지", "Image");

  public override string EditCaption => L("이미지 편집", "Edit image");

  public override AddMenuRow Row() =>
    new(
      UiIconKind.Image,
      L("이미지", "Image"),
      L("PNG·JPG를 투명한 부분까지 그대로 띄워요", "A PNG or JPG, see-through parts and all"),
      true,
      Add,
      "Add image"
    );

  internal void Add()
  {
    Context.AddMenu.Close();
    ShapeOverlayElement image = (ShapeOverlayElement)Context.Session.Host.Add(NewSettings());
    image.SetPreview(true);
    Actions.PlaceNew(image, false);
    // History records the image when its editor is done; cancelling removes it.
    Open(image, true);
  }

  /// <summary>A new image's layout: a square in its picture's ratio, its fill an image yet to be picked.</summary>
  public static OverlayLayoutSettings NewSettings()
  {
    OverlayLayoutSettings settings = ShapeElementKind.NewSettings(OverlayShapeKind.Square);
    OverlayShapeSettings shape = settings.Shape;
    shape.KeepRatio = true;
    shape.Fill = OverlayColorSettings.Custom("#FFFFFF");
    shape.Fill.Formula = "img(\"\")";
    return settings;
  }

  protected override IContentEditor MakeEditor() =>
    new ShapeEditorScreen(
      Context.Session.Root.transform,
      Context.Session.Font,
      Context.Session.ReduceMotion,
      Context.Session.Host.Values,
      Context.Session.Host.Images
    );

  // Done on a new image without a picture leaves nothing behind, as an emptied text.
  protected override void Closed(ShapeOverlayElement image, bool isNew, bool committed) =>
    KeepOrDrop(image, image.Settings, isNew, committed && (!isNew || HasPicture(image.Shape?.Fill)));

  private static bool HasPicture(OverlayColorSettings fill)
  {
    System.Collections.Generic.HashSet<string> names = new();
    OverlayImageUse.Collect(fill, names);
    return names.Count > 0;
  }
}
