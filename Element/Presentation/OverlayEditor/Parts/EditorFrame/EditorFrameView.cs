using Element.Presentation.Ui.Declarative.Controls;
using ElementUI;
using static Element.Presentation.OverlayEditor.Parts.EditorControls;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.EditorFrame;

/// <summary>
/// An editor's header along the top: what is edited on the left (with a
/// notice after it when there is no dock to show it), Cancel and Done on the
/// right, its ends in line with the content below.
/// </summary>
internal sealed class EditorFrameView : View<EditorFrameViewModel>
{
  private static readonly UiColor Slate = new UnityEngine.Color(.2f, .216f, .24f);

  private readonly View _besideTitle;

  public EditorFrameView(EditorFrameViewModel vm, View besideTitle = null)
    : base(vm) => _besideTitle = besideTitle;

  private View Title()
  {
    View title = TitleText(VM);
    return _besideTitle == null ? title : HStack(spacing: 18, title, _besideTitle);
  }

  /// <summary>What is edited, as the header says it.</summary>
  public static View TitleText(EditorFrameViewModel vm) =>
    UI.Text(vm.Title).Font(Font.Callout.Bolded()).LineLimit(1).Named("Editor title");

  /// <summary>The header's Cancel.</summary>
  public static View CancelButton(EditorFrameViewModel vm) =>
    WideButton(L("취소", "Cancel"), vm.Name + " cancel", () => vm.Cancel, 92, 36);

  /// <summary>The header's Done, with the keys that also finish.</summary>
  public static View DoneButton(EditorFrameViewModel vm) =>
    Done(vm).Hint(L("⌘/Ctrl+Enter나 Esc로도 완료돼요", "⌘/Ctrl+Enter or Esc also finishes"));

  public override View Body =>
    HStack(
        spacing: 8,
        Title(),
        UI.Text(() => VM.HeaderNotice.Value)
          .Font(Font.Caption.Sized(13))
          .Foreground(() => VM.Ink.Value)
          .LineLimit(1)
          .Named("Header notice")
          .Padding(new Insets(0, 12, 0, 0))
          .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading),
        CancelButton(VM),
        DoneButton(VM)
      )
      .Frame(height: EditorFramePanel.TopBar);

  // An editor with an input dock keeps the highlight color for what is picked
  // in it: its Done is a slate lighter than Cancel. Elsewhere Done is the tinted main action.
  private static View Done(EditorFrameViewModel vm) =>
    vm.InDock
      ? Button(
          UI.Text(L("완료", "Done"))
            .LineLimit(1)
            .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity),
          () => vm.Done,
          ButtonStyle.Plain
        )
        .ButtonStyle(new ButtonSurfaceStyle(Slate, 8))
        .Named(vm.Name + " done")
        .Frame(width: 96, height: 36)
      : WideButton(L("완료", "Done"), vm.Name + " done", () => vm.Done, 96, 36, ButtonStyle.Prominent);
}
