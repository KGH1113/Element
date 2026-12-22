using System.Collections.Generic;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;

namespace Element.Presentation.OverlayEditor.Kinds;

internal sealed class ViewerMenuView : View<ViewerMenuViewModel>
{
  public ViewerMenuView(ViewerMenuViewModel vm)
    : base(vm) { }

  public override View Body
  {
    get
    {
      List<View> rows = new();
      foreach (var tab in VM.Viewers.Tabs)
      {
        if (tab == null)
          continue;
        bool selected = VM.Selected == tab.Id;
        int count = tab.Stats.Count;
        string hint =
          tab.Keys.Count == 0
            ? count == 0
              ? L("빈 키뷰어", "Empty")
              : L($"요소 {count}개", count == 1 ? "1 element" : $"{count} elements")
            : string.Join(
              " · ",
              tab.Keys.GetRange(0, System.Math.Min(3, tab.Keys.Count))
                .ConvertAll(k => Element.Domain.KeyViewer.KeyViewerKeyNames.Display(k.Binding))
            );
        rows.Add(
          Button(
              HStack(
                  8,
                  Image(ElementIcons.Of(selected ? UiIconKind.Check : UiIconKind.KeyViewer), 16),
                  Text(Overlay.KeyViewer.ViewerOverlayElement.NameOf(tab))
                    .LineLimit(1)
                    .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading),
                  Text(hint).Font(Font.Caption).Foreground(Colors.Muted).LineLimit(1)
                )
                .Padding(0, 10)
                .Frame(width: 268, height: 38),
              () => VM.Pick(tab),
              selected ? ButtonStyle.Standard : ButtonStyle.Row
            )
            .Named("Choose " + tab.Id)
            .Frame(width: 268, height: 38)
        );
      }
      View list = VStack(3, rows.ToArray());
      if (rows.Count > 7)
        list = ScrollView(list).Frame(width: 268, height: 284);
      return VStack(
          8,
          HAlignment.Leading,
          Text(L("키뷰어 바꾸기", "Switch key viewer")).Font(Font.Caption).Foreground(Colors.Muted).Padding(0, 10),
          list
        )
        .Padding(10);
    }
  }
}
