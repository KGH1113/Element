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

internal sealed class ViewerChooserView : View<ViewerChooserViewModel>
{
  private readonly UiColor _active = UiPalette.AccentSurface;
  private readonly UiColor _rest = UiPalette.Bar;

  public ViewerChooserView(ViewerChooserViewModel vm)
    : base(vm) { }

  public override View Body =>
    HStack(
      spacing: 12,
      Button(
          HStack(
              spacing: 8,
              If(
                () => VM.Placements.Value > 1,
                () =>
                  HStack(
                      3,
                      Image(ElementIcons.Of(UiIconKind.Link), 15),
                      Text(() => VM.Placements.Value.ToString()).Font(Font.Caption)
                    )
                    .Foreground(UiPalette.SoftAccent),
                () => Image(ElementIcons.Of(UiIconKind.KeyViewer), 17).Foreground(UiPalette.SoftAccent)
              ),
              Text(() => VM.Name.Value).Font(Font.Body.Sized(14).Bolded()).LineLimit(1),
              Image(ElementIcons.Of(UiIconKind.Down), 13).Foreground(UiPalette.Muted)
            )
            .Padding(0, 12)
            .Frame(height: 34),
          () => VM.Choose,
          ButtonStyle.Plain
        )
        .ButtonStyle(new ButtonSurfaceStyle(UiPalette.Bar, 8))
        .Named("Viewer chooser")
        .Hint(() => VM.Placements.Value > 1 ? T.Chooser.SharedHint : T.Chooser.SwitchHint)
        .Disabled(() => VM.Testing.Value),
      HStack(
        spacing: 2,
        Tool(UiIconKind.Undo, "Viewer undo", Strings.Common.Undo, () => VM.Undo),
        Tool(UiIconKind.Redo, "Viewer redo", Strings.Common.Redo, () => VM.Redo)
      ),
      Button(
          HStack(
              spacing: 6,
              If(
                () => VM.Testing.Value,
                () => Image(ElementIcons.Of(UiIconKind.Square), 15),
                () => Image(ElementIcons.Of(UiIconKind.PreviewPlay), 16)
              ),
              Text(() => VM.Testing.Value ? T.Chooser.StopTesting : T.Chooser.TestKeys)
                .Font(Font.Body.Sized(14).Bolded())
                .LineLimit(1)
            )
            .Frame(width: 132, height: 34),
          () => VM.Test,
          ButtonStyle.Plain
        )
        .ButtonStyle(new ButtonSurfaceStyle(() => VM.Testing.Value ? _active : _rest, 8))
        .Named("Test keys")
        .Hint(T.Chooser.TestHint)
    );

  private static View Tool(
    UiIconKind kind,
    string name,
    string hint,
    System.Linq.Expressions.Expression<System.Func<Command>> command
  ) =>
    Button(Image(ElementIcons.Of(kind), 17).Frame(width: 32, height: 34), command, ButtonStyle.Plain)
      .Named(name)
      .Frame(width: 32, height: 34)
      .Hint(hint);
}
