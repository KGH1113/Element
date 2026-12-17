using System.Collections.Generic;
using Element.Application.KeyViewer;
using Element.Configuration.KeyViewer;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal sealed class ViewerImportView : View<ViewerImportViewModel>
{
  public const float Width = 352;
  private const float RowWidth = Width - 16,
    Content = Width - 32;
  private static readonly UiColor Divider = UiPalette.Wash(UiPalette.Popover, .10f);

  public ViewerImportView(ViewerImportViewModel vm)
    : base(vm) { }

  public override View Body =>
    ContentView()
      .Frame(width: Width, alignment: Alignment.TopLeading)
      .Overlay(RoundedRectangle(12).Stroke(new UnityEngine.Color(1, 1, 1, .13f), 1).AllowsHitTesting(false));

  private View ContentView()
  {
    if (VM.Preset == null)
      return Text(L("키뷰어를 읽고 있어요…", "Reading key viewers…"))
        .Font(Font.Body.Sized(14))
        .Foreground(UiPalette.Muted)
        .Frame(width: Width, height: 62);
    if (VM.Preset.Problem != KeyViewerPresetProblem.None)
      return VStack(
        spacing: 0,
        VStack(
            spacing: 0,
            Title(L("키뷰어를 가져오지 못했어요", "Couldn’t import key viewers"))
              .Frame(width: Content, height: 48, alignment: Alignment.Leading),
            Text(ViewerImportViewModel.Message(VM.Preset.Problem))
              .Font(Font.Body.Sized(14))
              .Foreground(UiPalette.Muted)
              .LineLimit(3)
              .Frame(width: Content, alignment: Alignment.TopLeading)
              .Named("Viewer import error")
          )
          .Padding(new Insets(0, 16, 16, 16)),
        Foot(true)
      );
    var views = new List<View> { Header(), List() };
    if (VM.Notes.Length > 0)
    {
      var lines = new List<View>();
      foreach (string note in VM.Notes)
        lines.Add(
          Text(note)
            .Font(Font.Body.Sized(12))
            .Foreground(UiPalette.Muted)
            .LineLimit(1)
            .Frame(width: Content, height: ViewerImportViewModel.NoteHeight, alignment: Alignment.Leading)
        );
      views.Add(VStack(spacing: 0, lines.ToArray()).Frame(width: Width, height: VM.NotesHeight));
    }
    views.Add(Foot(false));
    return VStack(spacing: 0, views.ToArray());
  }

  private static View Title(string text) =>
    Text(text).Font(Font.Heading.Sized(16)).Foreground(UiPalette.Foreground).LineLimit(1);

  private View Header() =>
    HStack(
        spacing: 4,
        VAlignment.Center,
        Title(L("키뷰어 가져오기", "Import key viewers"))
          .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading),
        Button(
            Text(() =>
                VM.Count.Value == VM.Selected.Length ? L("모두 해제", "Deselect all") : L("모두 선택", "Select all")
              )
              .Font(Font.Body.Sized(13))
              .Foreground(UiPalette.SoftAccent)
              .LineLimit(1)
              .Frame(width: 96, height: 32),
            VM.ToggleAll,
            ButtonStyle.Plain
          )
          .ButtonStyle(SurfaceHover.Of(8))
          .Named("Viewer import all")
          .Frame(width: 96, height: 32)
      )
      .Padding(new Insets(0, 16, 0, 8))
      .Frame(width: Width, height: ViewerImportViewModel.Header)
      .Overlay(Line(), Alignment.Bottom);

  private View List()
  {
    var rows = new View[VM.Selected.Length];
    for (int i = 0; i < rows.Length; i++)
      rows[i] = Row(VM.Preset.Tabs[i], i);
    return ScrollView(
        VStack(spacing: ViewerGalleryViewModel.RowGap, rows)
          .Padding(ViewerGalleryViewModel.ListPadding)
          .Frame(width: Width, alignment: Alignment.TopLeading)
      )
      .Configure<UnityEngine.UI.ScrollRect>(scroll =>
      {
        scroll.scrollSensitivity = 34;
        UiScrollCues.Add(scroll, UiPalette.Popover, 0);
      })
      .Frame(width: Width, height: VM.ListHeight, alignment: Alignment.TopLeading)
      .Named("Viewer import list");
  }

  private View Row(KeyViewerTab tab, int index)
  {
    string limb = tab.Limb == KeyViewerLimb.Foot ? L("발", "Feet") : L("손", "Hands");
    int count = tab.Keys.Count + tab.Stats.Count;
    string detail = limb + " · " + L("요소 " + count + "개", count == 1 ? "1 element" : count + " elements");
    return Button(
        HStack(
            spacing: 12,
            VAlignment.Center,
            ViewerGalleryView.Thumb(tab),
            VStack(
              spacing: 2,
              Text(tab.Name)
                .Font(Font.Body.Sized(14))
                .Foreground(UiPalette.Foreground)
                .LineLimit(1)
                .Frame(width: 196, alignment: Alignment.Leading),
              Text(detail)
                .Font(Font.Body.Sized(12))
                .Foreground(UiPalette.Muted)
                .LineLimit(1)
                .Frame(width: 196, alignment: Alignment.Leading)
            ),
            If(
              () => VM.Selected[index].Value,
              () =>
                Image(ElementIcons.Of(UiIconKind.Check), 13)
                  .Foreground(UiPalette.OnAction)
                  .Frame(width: 18, height: 18)
                  .Background(UiPalette.Action, 5),
              () => RoundedRectangle(5).Stroke(UiPalette.Muted, 1).Frame(width: 18, height: 18)
            )
          )
          .Frame(width: RowWidth, height: ViewerGalleryViewModel.RowHeight),
        () => VM.Toggle(index),
        ButtonStyle.Plain
      )
      .ButtonStyle(SurfaceHover.Of(8))
      .Named("Viewer import row " + index)
      .Frame(width: RowWidth, height: ViewerGalleryViewModel.RowHeight);
  }

  private static View Line() => Spacer().Frame(width: Width, height: 1).Background(Divider);

  private View Foot(bool retry) =>
    VStack(
      spacing: 0,
      Line(),
      HStack(
          spacing: 8,
          VAlignment.Center,
          Button(
              Text(L("취소", "Cancel"))
                .Font(Font.Body.Sized(14))
                .Foreground(UiPalette.Foreground)
                .Frame(width: 112, height: 36),
              VM.Cancel,
              ButtonStyle.Plain
            )
            .ButtonStyle(SurfaceHover.Of(8))
            .Named("Viewer import cancel")
            .Frame(width: 112, height: 36),
          Button(
              Text(() =>
                  retry
                    ? L("다른 파일 선택", "Choose another file")
                    : L(VM.Count.Value + "개 가져오기", "Import " + VM.Count.Value)
                )
                .Font(Font.Body.Sized(14).Bolded())
                .LineLimit(1)
                .Foreground(UiPalette.OnAction)
                .Frame(width: 200, height: 36),
              VM.Confirm,
              ButtonStyle.Plain
            )
            .ButtonStyle(new ButtonSurfaceStyle(UiPalette.Action, 8))
            .Named(retry ? "Viewer import retry" : "Viewer import confirm")
            .Frame(width: 200, height: 36)
            .Disabled(() => !retry && VM.Count.Value == 0)
        )
        .Frame(width: Width, height: ViewerImportViewModel.Footer - 1)
    );
}
