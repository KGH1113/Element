using System;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal static class ViewerActionsMenuView
{
  public const float PaddingSize = 5;
  public const float RowHeight = 32;
  public static float Width => Korean ? 166 : 188;

  public static View Rows(Action rename, Action duplicate, Action clear, Action reset, Action delete, bool used) =>
    VStack(
        spacing: 1,
        Row("Rename viewer", UiIconKind.Edit, L("이름 바꾸기", "Rename"), rename),
        Row("Duplicate viewer", UiIconKind.Duplicate, L("복제", "Duplicate"), duplicate),
        Rule(),
        Row("Clear counts", UiIconKind.Stat, L("누른 횟수 초기화", "Reset press counts"), clear),
        Row("Reset viewer", UiIconKind.Reset, L("키뷰어 초기화", "Reset viewer"), reset),
        Rule(),
        delete != null ? Row("Delete viewer", UiIconKind.Delete, L("지우기", "Delete"), delete, true) : Status(used)
      )
      .Padding(PaddingSize)
      .Overlay(RoundedRectangle(8).Stroke(new UnityEngine.Color(1, 1, 1, .14f), 1).AllowsHitTesting(false));

  private static View Rule() =>
    Spacer()
      .Frame(maxWidth: float.PositiveInfinity, height: 1)
      .Background(UiPalette.Wash(UiPalette.Popover, .1f))
      .Padding(3, 6);

  private static View Row(string name, UiIconKind icon, string label, Action action, bool danger = false) =>
    Button(
        HStack(
            spacing: 9,
            VAlignment.Center,
            Image(ElementIcons.Of(icon), 16).Foreground(danger ? UiPalette.Destructive : UiPalette.Muted),
            Text(label)
              .Font(Font.Body.Sized(13))
              .Foreground(danger ? UiPalette.Destructive : UiPalette.Foreground)
              .LineLimit(1)
          )
          .Padding(0, 9)
          .Frame(maxWidth: float.PositiveInfinity, height: RowHeight, alignment: Alignment.Leading),
        action,
        ButtonStyle.Plain
      )
      .ButtonStyle(SurfaceHover.Of(5))
      .Named(name)
      .Frame(maxWidth: float.PositiveInfinity, height: RowHeight);

  private static View Status(bool used) =>
    HStack(
        spacing: 9,
        VAlignment.Center,
        Image(ElementIcons.Of(used ? UiIconKind.Link : UiIconKind.KeyViewer), 16).Foreground(UiPalette.Muted),
        Text(used ? L("오버레이에서 사용 중", "In use on overlay") : L("마지막 키뷰어", "Only viewer"))
          .Font(Font.Body.Sized(12))
          .Foreground(UiPalette.Muted)
          .LineLimit(1)
          .Named("Viewer status")
      )
      .Padding(0, 9)
      .Frame(maxWidth: float.PositiveInfinity, height: 28, alignment: Alignment.Leading);
}
