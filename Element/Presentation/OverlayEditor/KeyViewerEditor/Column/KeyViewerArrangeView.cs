using Element.Domain.Layout;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static ElementUI.UI;
using T = Element.Presentation.Localization.Strings.KeyViewerKeys;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>Selection actions share the layout editor's icons and geometry.</summary>
internal static class KeyViewerArrangeView
{
  public static View Tools(KeyViewerColumnEdit edit)
  {
    View Item(UiIconKind icon, string hint, LayoutAlignment? alignment = null, bool horizontal = false) =>
      Button(
          Image(ElementIcons.Of(icon), 18).Frame(width: 39, height: 34),
          () => edit.Arrange(alignment, horizontal),
          ButtonStyle.Plain
        )
        .ButtonStyle(new ButtonSurfaceStyle(UiPalette.EditorControl, 7))
        .Named("Viewer " + icon)
        .Frame(width: 39, height: 34)
        .Disabled(() => !alignment.HasValue && edit.KeyCount + edit.StatCount < 3)
        .Hint(hint);

    return HStack(
      4,
      Item(UiIconKind.AlignLeft, T.Arrange.Left, LayoutAlignment.Left),
      Item(UiIconKind.AlignCenter, T.Arrange.Center, LayoutAlignment.Center),
      Item(UiIconKind.AlignRight, T.Arrange.Right, LayoutAlignment.Right),
      Item(UiIconKind.AlignTop, T.Arrange.Top, LayoutAlignment.Top),
      Item(UiIconKind.AlignMiddle, T.Arrange.Middle, LayoutAlignment.Middle),
      Item(UiIconKind.AlignBottom, T.Arrange.Bottom, LayoutAlignment.Bottom),
      Item(UiIconKind.DistributeHorizontal, T.Arrange.Across, null, true),
      Item(UiIconKind.DistributeVertical, T.Arrange.Down)
    );
  }
}
