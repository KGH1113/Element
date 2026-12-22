using System;
using Element.Presentation.Localization;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static ElementUI.UI;
using Font = ElementUI.Font;
using T = Element.Presentation.Localization.Strings.KeyViewerEditor;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal static class ViewerActionsMenuView
{
  public const float PaddingSize = 5;
  public const float RowHeight = 32;
  public static float Width => Locale.Korean ? 166 : 188;

  public static View Rows(Action rename, Action duplicate, Action clear, Action reset, Action delete, bool used) =>
    VStack(
        spacing: 1,
        Row("Rename viewer", UiIconKind.Edit, Strings.Common.Rename, rename),
        Row("Duplicate viewer", UiIconKind.Duplicate, Strings.Common.Duplicate, duplicate),
        Rule(),
        Row("Clear counts", UiIconKind.Stat, T.Actions.ResetCounts, clear),
        Row("Reset viewer", UiIconKind.Reset, T.Actions.ResetViewer, reset),
        Rule(),
        delete != null ? Row("Delete viewer", UiIconKind.Delete, Strings.Common.Delete, delete, true) : Status(used)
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
        Text(used ? T.Actions.InUse : T.Actions.OnlyViewer)
          .Font(Font.Body.Sized(12))
          .Foreground(UiPalette.Muted)
          .LineLimit(1)
          .Named("Viewer status")
      )
      .Padding(0, 9)
      .Frame(maxWidth: float.PositiveInfinity, height: 28, alignment: Alignment.Leading);
}
