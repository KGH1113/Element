using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Graphics;
using ElementUI;
using static Element.Presentation.OverlayEditor.Parts.EditorControls;
using static ElementUI.UI;
using T = Element.Presentation.Localization.Strings.Elements;

namespace Element.Presentation.OverlayEditor.Kinds;

internal sealed class ViewerBarView : View<ViewerBarViewModel>
{
  public ViewerBarView(ViewerBarViewModel vm)
    : base(vm) { }

  public override View Body =>
    HStack(
        8,
        Grip("Drag element toolbar"),
        WideButton(
          HStack(8, Text(() => VM.Label.Value).LineLimit(1), Image(ElementIcons.Of(UiIconKind.Down), 18)),
          "Choose viewer",
          () => VM.Choose,
          172,
          40
        ),
        Separator(),
        WideButton(T.KeyViewer.Edit, "Edit viewer", () => VM.Edit, 172, 40, ButtonStyle.Prominent)
          .Hint(T.KeyViewer.EditHint)
      )
      .Padding(new Insets(8, 10, 8, 8));
}
