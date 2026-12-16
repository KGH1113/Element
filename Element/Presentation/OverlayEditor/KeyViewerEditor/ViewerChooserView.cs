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
  private readonly UiColor _active = UiPalette.AccentSurface;
  private readonly UiColor _rest = UiPalette.Bar;

  public ViewerChooserView(ViewerChooserViewModel vm)
    : base(vm) { }

  public override View Body =>
    HStack(
      spacing: 12,
      HStack(
          spacing: 4,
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
            .Hint(() =>
              VM.Placements.Value > 1
                ? L(
                  "같은 배치를 쓰는 요소가 함께 바뀌어요. 이곳만 바꾸려면 복제해서 편집하세요.",
                  "Edits apply to all uses of this layout. Edit a copy to change just this one."
                )
                : L("저장한 배치로 바꾸기", "Switch layout")
            ),
          Tool(UiIconKind.Plus, "Create layout", L("빈 배치 만들기", "Create a blank layout"), () => VM.New),
          Tool(UiIconKind.Duplicate, "Copy layout", L("복제해서 편집", "Edit a copy"), () => VM.Duplicate)
        )
        .Disabled(() => VM.Testing.Value),
      HStack(
        spacing: 2,
        Tool(UiIconKind.Undo, "Viewer undo", L("실행 취소", "Undo"), () => VM.Undo),
        Tool(UiIconKind.Redo, "Viewer redo", L("다시 실행", "Redo"), () => VM.Redo)
      ),
      Button(
          HStack(
              spacing: 6,
              If(
                () => VM.Testing.Value,
                () => Image(ElementIcons.Of(UiIconKind.Square), 15),
                () => Image(ElementIcons.Of(UiIconKind.PreviewPlay), 16)
              ),
              Text(() => VM.Testing.Value ? L("테스트 종료", "Stop testing") : L("키 테스트", "Test keys"))
                .Font(Font.Body.Sized(14).Bolded())
                .LineLimit(1)
            )
            .Frame(width: 132, height: 34),
          () => VM.Test,
          ButtonStyle.Plain
        )
        .ButtonStyle(new ButtonSurfaceStyle(() => VM.Testing.Value ? _active : _rest, 8))
        .Named("Test keys")
        .Hint(L("키 입력을 시험하고 Esc로 편집으로 돌아와요", "Try your keys. Esc returns to editing."))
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
