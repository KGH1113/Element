using Element.Application.Layout;
using Element.Presentation.Localization;
using Element.Presentation.Overlay.Shape;
using Element.Presentation.OverlayEditor.Canvas;
using Element.Presentation.OverlayEditor.Canvas.AddMenu;
using Element.Presentation.OverlayEditor.ShapeEditor;
using T = Element.Presentation.Localization.Strings.Elements;

namespace Element.Presentation.OverlayEditor.Kinds;

/// <summary>
/// A shape whose fill is a picture is called an image: by its picture's file
/// name, "Image" under it, and **Edit image** on the toolbar. It is made by
/// giving any shape's fill a picture, so it has no row of its own in the add
/// menu; it opens the shape editor like any shape.
/// </summary>
internal sealed class ImageKind : ContentElementKind<ShapeOverlayElement>
{
  public ImageKind(ICanvasContext context, ICanvasActions canvas)
    : base(context, canvas) { }

  public override bool Owns(IOverlayLayoutTarget target) => target is ShapeOverlayElement shape && shape.IsImage;

  public override string Label(IOverlayLayoutTarget target) => ((ShapeOverlayElement)target).Label;

  public override string KindName(IOverlayLayoutTarget target) => Strings.Common.Image;

  public override string EditCaption => T.Image.Edit;

  // A picture is put in a shape's fill: one way to make an image.
  public override bool HasRow => false;

  public override AddMenuRow Row() => null;

  protected override IContentEditor MakeEditor() =>
    new ShapeEditorScreen(
      Context.Session.Root.transform,
      Context.Session.Font,
      Context.Session.ReduceMotion,
      Context.Session.Host.Values,
      Context.Session.Host.Images
    );

  protected override void Closed(ShapeOverlayElement image, bool isNew, bool committed) =>
    KeepOrDrop(image, image.Settings, isNew, committed);
}
