using Element.Configuration.KeyViewer;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal sealed class ViewerChooserView : View<ViewerChooserViewModel>
{
  private static readonly UiColor Selected = UiPalette.Wash(UiPalette.Bar, .12f);

  public ViewerChooserView(ViewerChooserViewModel vm)
    : base(vm) { }

  public override View Body =>
    HStack(
      spacing: 10,
      HStack(spacing: 2, Segment(KeyViewerLimb.Hand, L("손", "Hands")), Segment(KeyViewerLimb.Foot, L("발", "Feet")))
        .Padding(3)
        .Background(RoundedRectangle(10).Fill(UiPalette.EditorControl)),
      Button(
          HStack(
              spacing: 8,
              Text(() => VM.Name.Value).Font(Font.Body.Sized(14)).LineLimit(1),
              Image(ElementIcons.Of(UiIconKind.Down), 14).Foreground(UiPalette.Muted)
            )
            .Padding(0, 12)
            .Frame(height: 36),
          () => VM.Choose,
          ButtonStyle.Plain
        )
        .ButtonStyle(new ButtonSurfaceStyle(UiPalette.Bar, 9))
        .Named("Viewer chooser")
        .Frame(height: 36)
    );

  private View Segment(KeyViewerLimb limb, string label) =>
    Button(
        Text(label).Font(Font.Body.Sized(14)).LineLimit(1).Frame(width: 66, height: 30),
        () => limb == KeyViewerLimb.Hand ? VM.Hands : VM.Feet,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => VM.Limb.Value == limb ? Selected : UiPalette.EditorControl, 7))
      .Named("Viewer " + limb)
      .Frame(width: 66, height: 30);
}
