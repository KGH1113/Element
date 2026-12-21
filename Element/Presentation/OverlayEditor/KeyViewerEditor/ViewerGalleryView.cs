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

/// <summary>
/// The layout picker: a compact dark list under the chooser. Each row is one
/// button over its whole width (a miniature of the layout, its name, a check on
/// the one being edited) with a separate ellipsis at its end; a fixed footer
/// creates or imports layouts. The list scrolls; nothing is paged.
/// </summary>
internal sealed class ViewerGalleryView : View<ViewerGalleryViewModel>
{
  public ViewerGalleryView(ViewerGalleryViewModel vm)
    : base(vm) { }

  private const float DotsSize = 32,
    DotsGap = 4,
    CheckSize = 16,
    RowInset = 8,
    RowGap = 10,
    FooterIcon = 15,
    FooterGap = 6,
    FooterInset = 8,
    BetweenActions = 6;

  private static readonly Font NameFont = Font.Body.Sized(14);
  private static readonly Font ActionFont = Font.Body.Sized(13);
  internal static string NewTitle => L("새 키뷰어", "New viewer");
  private static string ImportTitle => L("JSON 가져오기", "Import JSON");

  /// <summary>The miniature's size, and the room kept clear inside it.</summary>
  private const float ThumbWidth = 74,
    ThumbHeight = 32,
    ThumbInset = 4;

  // Measure the entire list in the same font used for the rows. Scrolling, hovering
  // and moving the check mark must never resize a menu under the pointer.
  public static float WidthFor(IReadOnlyList<KeyViewerTab> tabs, ITextMeasurer measure, float available)
  {
    float TextWidth(string text, Font font)
    {
      var style = new TextStyle(font, UiPalette.Foreground, wrap: false, maxLines: 1);
      return measure.Measure(text ?? "", in style, float.PositiveInfinity).Width;
    }
    float longest = 0;
    foreach (var tab in tabs)
      longest = Math.Max(longest, TextWidth(tab.Name, NameFont));
    float row = RowInset * 2 + ThumbWidth + RowGap * 2 + longest + CheckSize + DotsGap + DotsSize;
    float footer =
      (FooterIcon + FooterGap + FooterInset * 2) * 2
      + BetweenActions
      + TextWidth(NewTitle, ActionFont)
      + TextWidth(ImportTitle, ActionFont);
    return Math.Min(available, (float)Math.Ceiling(Math.Max(row, footer)) + ViewerGalleryViewModel.ListPadding * 2 + 2);
  }

  private static readonly UiColor Divider = new UnityEngine.Color(42 / 255f, 42 / 255f, 45 / 255f);
  private static readonly UiColor Tile = UiPalette.Wash(UiPalette.Popover, .05f);

  public override View Body =>
    VStack(spacing: 0, List(), Foot())
      .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading)
      .Overlay(RoundedRectangle(12).Stroke(new UnityEngine.Color(1, 1, 1, .13f), 1).AllowsHitTesting(false));

  private View List()
  {
    var rows = new View[VM.Tabs.Count];
    for (int i = 0; i < rows.Length; i++)
      rows[i] = Row(VM.Tabs[i], VM.Names[i]);
    return ScrollView(
        VStack(spacing: ViewerGalleryViewModel.RowGap, rows)
          .Padding(ViewerGalleryViewModel.ListPadding)
          .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading)
      )
      .Configure<UnityEngine.UI.ScrollRect>(scroll =>
      {
        scroll.scrollSensitivity = 34;
        UiScrollCues.Add(scroll, UiPalette.Popover, 0);
      })
      .Frame(maxWidth: float.PositiveInfinity, height: VM.ListHeight, alignment: Alignment.TopLeading)
      .Named("Viewer list");
  }

  // One row: the main button over everything but the ellipsis, which is its own 32x32 control.
  private View Row(KeyViewerTab tab, State<string> name)
  {
    string id = tab.Id;
    bool chosen = tab == VM.Current;
    UiColor marked = UiPalette.AccentSurface;
    return HStack(
        spacing: DotsGap,
        VAlignment.Center,
        If(
          () => VM.Editing.Value == id,
          () =>
            HStack(
                spacing: RowGap,
                VAlignment.Center,
                Thumb(tab),
                KeyViewerField.Make(
                  TextField(Bind(() => VM.Name))
                    .CharacterLimit(KeyViewerTab.MaxNameLength)
                    .OnEditEnded((_, cancelled) => VM.End(cancelled))
                    .FocusOn(() => VM.Editing.Value == id ? 1 : 0),
                  "Viewer name",
                  width: null,
                  selectAll: true,
                  // The gallery already reveals this row. A new field has no final position when it gets focus.
                  revealOnFocus: false
                )
              )
              .Padding(0, RowInset)
              .Frame(maxWidth: float.PositiveInfinity, height: ViewerGalleryViewModel.RowHeight),
          () =>
            Button(
                HStack(
                    spacing: RowGap,
                    VAlignment.Center,
                    Thumb(tab),
                    Text(() => name.Value)
                      .Font(NameFont)
                      .Foreground(UiPalette.Foreground)
                      .LineLimit(1)
                      .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading),
                    chosen
                      ? Image(ElementIcons.Of(UiIconKind.Check), CheckSize).Foreground(UiPalette.SoftAccent)
                      : Spacer().Frame(width: CheckSize, height: CheckSize)
                  )
                  .Padding(0, RowInset)
                  .Frame(maxWidth: float.PositiveInfinity, height: ViewerGalleryViewModel.RowHeight),
                () => VM.Choose(tab),
                ButtonStyle.Plain
              )
              .ButtonStyle(SurfaceHover.Of(8))
              .Named("Choose " + id)
              .Frame(maxWidth: float.PositiveInfinity, height: ViewerGalleryViewModel.RowHeight)
        ),
        Button(Dots().Frame(width: DotsSize, height: DotsSize), () => VM.More(tab), ButtonStyle.Plain)
          .ButtonStyle(SurfaceHover.Of(8))
          .Named("More " + id)
          .Background(() => VM.Actions.Value == id ? marked : UnityEngine.Color.clear, 8)
          .Frame(width: DotsSize, height: DotsSize)
      )
      .Frame(maxWidth: float.PositiveInfinity, height: ViewerGalleryViewModel.RowHeight);
  }

  private View Foot() =>
    VStack(
        spacing: 0,
        Spacer().Frame(maxWidth: float.PositiveInfinity, height: 1).Background(Divider),
        HStack(
            spacing: BetweenActions / 2,
            FooterButton(UiIconKind.Plus, NewTitle, "New viewer", VM.Add),
            Spacer(),
            FooterButton(UiIconKind.Folder, ImportTitle, "Import viewer", VM.Import)
              .Hint(
                L(
                  "DM Note 또는 ElementNote에서 저장한 키뷰어를 가져와요",
                  "Import key viewers saved by DM Note or ElementNote"
                )
              )
          )
          .Padding(0, ViewerGalleryViewModel.ListPadding)
          .Frame(
            maxWidth: float.PositiveInfinity,
            height: ViewerGalleryViewModel.FootHeight - 1,
            alignment: Alignment.Center
          )
      )
      .Frame(maxWidth: float.PositiveInfinity, height: ViewerGalleryViewModel.FootHeight);

  private static View FooterButton(UiIconKind icon, string title, string name, Action action) =>
    Button(
        HStack(
            spacing: FooterGap,
            VAlignment.Center,
            Image(ElementIcons.Of(icon), FooterIcon).Foreground(UiPalette.Foreground),
            Text(title).Font(ActionFont).Foreground(UiPalette.Foreground).LineLimit(1)
          )
          .Padding(0, FooterInset)
          .Frame(height: 36),
        action,
        ButtonStyle.Plain
      )
      .ButtonStyle(SurfaceHover.Of(8))
      .Named(name)
      .Frame(height: 36);

  private static View Dots()
  {
    View Dot() => RoundedRectangle(2).Fill(UiPalette.Foreground).Frame(width: 4, height: 4);
    return HStack(spacing: 3, Dot(), Dot(), Dot());
  }

  // The layout's real miniature in a quiet tile.
  internal static View Thumb(KeyViewerTab tab) =>
    Preview(tab).Frame(width: ThumbWidth, height: ThumbHeight, alignment: Alignment.Center).Background(Tile, 6);

  private static View Preview(KeyViewerTab tab)
  {
    var bounds = KeyViewerBounds.Of(tab, null, 0);
    if (bounds.Size.x <= 0 || bounds.Size.y <= 0)
      return Image(ElementIcons.Of(UiIconKind.KeyViewer), 20).Foreground(UiPalette.Muted);

    float scale = Math.Min(
      (ThumbWidth - ThumbInset * 2) / bounds.Size.x,
      (ThumbHeight - ThumbInset * 2) / bounds.Size.y
    );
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
        Box(key.X, key.Y, key.Width, key.Height, key.Style.IdleBackground.Resolve(UiTheme.Accent));
    foreach (var item in tab.Stats)
      if (item != null && !item.Hidden)
        Box(
          item.X,
          item.Y,
          item.Width,
          item.Height,
          (item.Visual?.Kind == KeyViewerVisualKind.Graph ? item.Graph.Color : item.Style.IdleBackground).Resolve(
            UiTheme.Accent
          ),
          item.Visual?.Kind == KeyViewerVisualKind.Knob
        );
    return ZStack(Alignment.TopLeading, boxes.ToArray())
      .Frame(width: bounds.Size.x * scale, height: bounds.Size.y * scale, alignment: Alignment.TopLeading);
  }
}
