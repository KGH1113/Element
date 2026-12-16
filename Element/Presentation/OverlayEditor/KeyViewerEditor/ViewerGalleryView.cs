using System;
using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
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

internal sealed class ViewerGalleryView : View<ViewerGalleryViewModel>
{
  public ViewerGalleryView(ViewerGalleryViewModel vm)
    : base(vm) { }

  private static readonly UiColor Raised = UiPalette.Wash(UiPalette.Popover, .06f);
  public override View Body
  {
    get
    {
      int pages = VM.Tabs.Count / ViewerGalleryViewModel.PageSize + 1;
      int start = VM.Page * ViewerGalleryViewModel.PageSize;
      int count = Math.Min(VM.Tabs.Count + 1 - start, ViewerGalleryViewModel.PageSize);
      int rows = (count + 1) / 2;
      View[] content = new View[rows + (pages > 1 ? 1 : 0)];
      for (int i = 0; i < rows; i++)
      {
        int index = start + i * 2;
        content[i] = HStack(spacing: 8, Card(index), index < start + count - 1 ? Card(index + 1) : Spacer());
      }
      if (pages > 1)
        content[rows] = HStack(
          spacing: 8,
          Button(Image(ElementIcons.Of(UiIconKind.Back), 16).Frame(width: 36, height: 30), () => VM.Turn(VM.Page - 1))
            .Disabled(() => VM.Page == 0)
            .Frame(width: 36, height: 30),
          Text((VM.Page + 1) + " / " + pages).Font(Font.Caption),
          Button(
              Image(ElementIcons.Of(UiIconKind.Forward), 16).Frame(width: 36, height: 30),
              () => VM.Turn(VM.Page + 1)
            )
            .Named("Next layouts")
            .Disabled(() => VM.Page + 1 == pages)
            .Frame(width: 36, height: 30)
        );
      return VStack(spacing: 8, content).Padding(10);
    }
  }

  private View Card(int index)
  {
    if (index == VM.Tabs.Count)
      return Button(
          HStack(
              spacing: 6,
              Image(ElementIcons.Of(UiIconKind.Plus), 20),
              Text(L("새 키뷰어", "New viewer")).Font(Font.Body.Sized(14))
            )
            .Frame(width: 188, height: 92),
          VM.Add,
          ButtonStyle.Plain
        )
        .ButtonStyle(new ButtonSurfaceStyle(Raised, 9))
        .Named("New viewer")
        .Frame(width: 188, height: 92);
    KeyViewerTab tab = VM.Tabs[index];
    string id = tab.Id;
    bool chosen = tab == VM.Current;
    UiColor fill = chosen ? UiPalette.AccentSurface : Raised;
    return VStack(
        spacing: 4,
        Button(Preview(tab).Frame(width: 176, height: 44), () => VM.Choose(tab), ButtonStyle.Plain)
          .ButtonStyle(new ButtonSurfaceStyle(fill, 6))
          .Named("View " + tab.Id)
          .Frame(width: 176, height: 44),
        If(
          () => VM.Editing.Value == id,
          () =>
            TextField(Bind(() => VM.Name))
              .Configure<TMPro.TMP_InputField>(UiCaret.Show)
              .CharacterLimit(KeyViewerTab.MaxNameLength)
              .OnEditEnded((_, cancelled) => VM.End(cancelled))
              .FocusOn(() => VM.Editing.Value == id ? 1 : 0)
              .Named("Viewer name")
              .Frame(width: 176, height: 32),
          () =>
            HStack(
              spacing: 2,
              Button(
                  Text(tab.Name)
                    .Font(Font.Body.Sized(14).Bolded())
                    .Foreground(chosen ? UiPalette.SoftAccent : UiPalette.Foreground)
                    .LineLimit(1)
                    .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
                    .Padding(0, 6)
                    .Frame(width: 142, height: 32),
                  () => VM.Choose(tab),
                  ButtonStyle.Plain
                )
                .Named("Choose " + tab.Id)
                .Frame(width: 142, height: 32),
              Button(Dots().Frame(width: 32, height: 32), () => VM.More(tab), ButtonStyle.Plain)
                .ButtonStyle(new ButtonSurfaceStyle(fill, 7))
                .Named("More " + tab.Id)
                .Frame(width: 32, height: 32)
            )
        )
      )
      .Frame(width: 188, height: 92)
      .Background(RoundedRectangle(9).Fill(fill));
  }

  private static View Dots()
  {
    View Dot() => RoundedRectangle(2).Fill(UiPalette.Foreground).Frame(width: 4, height: 4);
    return HStack(spacing: 3, Dot(), Dot(), Dot());
  }

  private static View Preview(KeyViewerTab tab)
  {
    var bounds = KeyViewerBounds.Of(tab, null, 0);
    if (bounds.Size.x <= 0 || bounds.Size.y <= 0)
      return Image(ElementIcons.Of(UiIconKind.KeyViewer), 24).Foreground(UiPalette.Muted);

    float scale = Math.Min(146 / bounds.Size.x, 36 / bounds.Size.y);
    var boxes = new List<View>(tab.Keys.Count + tab.Stats.Count);
    void Box(float x, float y, float width, float height, UnityEngine.Color tint, bool round = false)
    {
      var at = bounds.Place(x, y) * scale;
      float w = Math.Max(1, width * scale - 1);
      float h = Math.Max(1, height * scale - 1);
      boxes.Add(
        RoundedRectangle(round ? Math.Min(w, h) * .5f : 2)
          .Fill(UnityEngine.Color.Lerp(tint, UiPalette.Foreground, .24f))
          .Frame(width: w, height: h)
          .Offset(at.x, at.y)
      );
    }

    foreach (var key in tab.Keys)
      if (key != null && !key.Hidden)
        Box(key.X, key.Y, key.Width, key.Height, key.Style.IdleBackground);
    foreach (var item in tab.Stats)
      if (item != null && !item.Hidden)
        Box(
          item.X,
          item.Y,
          item.Width,
          item.Height,
          item.Graph?.Enabled == true ? item.Graph.Color : item.Style.IdleBackground,
          item.Visual?.Kind == KeyViewerVisualKind.Knob
        );
    return ZStack(Alignment.TopLeading, boxes.ToArray())
      .Frame(width: bounds.Size.x * scale, height: bounds.Size.y * scale, alignment: Alignment.TopLeading);
  }
}
