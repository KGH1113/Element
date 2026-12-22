using Element.Application.Layout;
using Element.Configuration.Overlay;
using Element.Presentation.Localization;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Shape;
using Element.Presentation.OverlayEditor.Canvas;
using Element.Presentation.OverlayEditor.Canvas.AddMenu;
using Element.Presentation.OverlayEditor.ShapeEditor;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Popovers;
using Element.Presentation.Ui.Theme;
using T = Element.Presentation.Localization.Strings.Elements;

namespace Element.Presentation.OverlayEditor.Kinds;

/// <summary>Shapes: a square, triangle or circle picked beside the add menu, edited in the shape editor.</summary>
internal sealed class ShapeKind : ContentElementKind<ShapeOverlayElement>
{
  private const float MenuWidth = 220;
  private readonly ListMenu _menu;

  public ShapeKind(ICanvasContext context, ICanvasActions canvas)
    : base(context, canvas)
  {
    _menu = new ListMenu("Shape kind menu", MenuWidth, UiPalette.Menu);
    context.AddMenu.AddSubmenu(_menu);
  }

  // A shape filled with an image is an image (ImageKind).
  public override bool Owns(IOverlayLayoutTarget target) => target is ShapeOverlayElement shape && !shape.IsImage;

  public override string Label(IOverlayLayoutTarget target) => ((ShapeOverlayElement)target).Label;

  public override string KindName(IOverlayLayoutTarget target) => Strings.Common.Shape;

  public override string EditCaption => T.Shape.Edit;

  public override AddMenuRow Row() => new(UiIconKind.Shape, Strings.Common.Shape, T.Shape.AddHint, true, ToggleMenu);

  // Square, triangle or circle, beside the add menu's Shape row.
  private void ToggleMenu()
  {
    if (_menu.Visible)
    {
      _menu.Hide();
      return;
    }
    Context.AddMenu.OpenSubmenu(
      _menu,
      new[]
      {
        Row(OverlayShapeKind.Square, UiIconKind.Square, T.Shape.Square),
        Row(OverlayShapeKind.Triangle, UiIconKind.Triangle, T.Shape.Triangle),
        Row(OverlayShapeKind.Circle, UiIconKind.Circle, T.Shape.Circle),
      }
    );
  }

  private AddMenuRow Row(OverlayShapeKind kind, UiIconKind icon, string name) =>
    new(icon, name, null, true, () => Add(kind), "Add " + kind);

  internal void Add(OverlayShapeKind kind)
  {
    Context.AddMenu.Close();
    ShapeOverlayElement shape = (ShapeOverlayElement)Context.Session.Host.Add(ShapeElementKind.NewSettings(kind));
    shape.SetPreview(true);
    Actions.PlaceNew(shape, false);
    // History records the shape when its editor is done; cancelling removes it.
    Open(shape, true);
  }

  protected override IContentEditor MakeEditor() =>
    new ShapeEditorScreen(
      Context.Session.Root.transform,
      Context.Session.Font,
      Context.Session.ReduceMotion,
      Context.Session.Host.Values,
      Context.Session.Host.Images
    );

  protected override void Closed(ShapeOverlayElement shape, bool isNew, bool committed) =>
    KeepOrDrop(shape, shape.Settings, isNew, committed);
}
