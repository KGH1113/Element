using Element.Domain.Layout;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;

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
      Item(UiIconKind.AlignLeft, L("왼쪽 정렬", "Align left"), LayoutAlignment.Left),
      Item(UiIconKind.AlignCenter, L("가로 가운데 정렬", "Center horizontally"), LayoutAlignment.Center),
      Item(UiIconKind.AlignRight, L("오른쪽 정렬", "Align right"), LayoutAlignment.Right),
      Item(UiIconKind.AlignTop, L("위쪽 정렬", "Align top"), LayoutAlignment.Top),
      Item(UiIconKind.AlignMiddle, L("세로 가운데 정렬", "Center vertically"), LayoutAlignment.Middle),
      Item(UiIconKind.AlignBottom, L("아래쪽 정렬", "Align bottom"), LayoutAlignment.Bottom),
      Item(UiIconKind.DistributeHorizontal, L("가로 간격 맞추기", "Space horizontally"), null, true),
      Item(UiIconKind.DistributeVertical, L("세로 간격 맞추기", "Space vertically"))
    );
  }
}
