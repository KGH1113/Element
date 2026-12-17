using System;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal static class ViewerActionsMenuView
{
  public static View Rows(Action rename, Action duplicate, Action clear, Action reset, Action delete, bool used) =>
    VStack(
        spacing: 2,
        Row("Rename viewer", L("이름 바꾸기", "Rename"), rename),
        Row("Duplicate viewer", L("복제해서 편집", "Edit a copy"), duplicate),
        Row("Clear counts", L("누른 횟수 0으로", "Reset press counts"), clear),
        Row("Reset viewer", L("처음 모양으로", "Restore key viewer"), reset),
        Row(
            "Delete viewer",
            used ? L("오버레이에서 사용 중", "In use on overlay") : L("지우기", "Delete"),
            delete,
            delete != null
          )
          .Disabled(() => delete == null)
      )
      .Padding(6);

  private static View Row(string name, string label, Action action, bool danger = false) =>
    Button(
        Text(label)
          .Font(Font.Body.Sized(14))
          .Foreground(danger ? UiPalette.Destructive : UiPalette.Foreground)
          .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
          .Padding(0, 10)
          .Frame(height: 36),
        () => action?.Invoke(),
        ButtonStyle.Row
      )
      .Named(name)
      .Frame(height: 36);
}
