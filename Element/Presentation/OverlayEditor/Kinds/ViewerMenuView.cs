using System.Collections.Generic;
using Element.Presentation.Localization;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using ElementUI;
using static ElementUI.UI;
using T = Element.Presentation.Localization.Strings.Elements;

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
              ? T.KeyViewer.EmptyTab
              : Strings.Common.Elements(count)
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
                // A plain row keeps less room beside its words than the picked one: both start at the same place.
                .Padding(0, selected ? 0 : 4),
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
          Text(T.KeyViewer.SwitchTitle).Font(Font.Caption).Foreground(Colors.Muted).Padding(0, 10),
          list
        )
        .Padding(10);
    }
  }
}
