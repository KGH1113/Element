using System.Collections.Generic;
using Element.Configuration.KeyViewer;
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

  public override View Body =>
    HStack(12, VAlignment.Top, Column(KeyViewerLimb.Hand, L("손", "Hand")), Column(KeyViewerLimb.Foot, L("발", "Foot")))
      .Padding(12);

  private View Column(KeyViewerLimb limb, string heading)
  {
    List<View> cards = new();
    foreach (var tab in VM.Viewers.Tabs)
    {
      if (tab == null || tab.Limb != limb)
        continue;
      bool selected = VM.Selected == tab.Id;
      View label = Text(tab.Name).LineLimit(1);
      cards.Add(
        Button(
            (selected ? HStack(6, Image(ElementIcons.Of(UiIconKind.Check), 16), label) : label).Frame(
              maxWidth: float.PositiveInfinity
            ),
            () => VM.Pick(tab),
            selected ? ButtonStyle.Prominent : ButtonStyle.Standard
          )
          .Named("Choose " + tab.Id)
          .Frame(width: 164, height: 40)
      );
    }
    View list = VStack(6, cards.ToArray());
    if (cards.Count > 6)
      list = ScrollView(list).Frame(width: 164, height: 270);
    return VStack(8, HAlignment.Leading, Text(heading).Font(Font.Callout).Foreground(Colors.Muted), list)
      .Frame(width: 164);
  }
}
