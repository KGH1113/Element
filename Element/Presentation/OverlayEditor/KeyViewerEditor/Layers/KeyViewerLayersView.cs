using System;
using Element.Presentation.Localization;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Font = ElementUI.Font;
using T = Element.Presentation.Localization.Strings.KeyViewerEditor;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Layers;

/// <summary>
/// The Elements list's screen: a heading with how many boxes the viewer has,
/// the rows (scrolling, with a quiet "N more below" button below the
/// list when some are out of sight), and at the bottom duplicate and delete for
/// what is picked.
/// </summary>
internal sealed class KeyViewerLayersView : View<KeyViewerLayersViewModel>
{
  /// <summary>The heading's height and the foot's, with the room around the rows.</summary>
  public const float HeadHeight = 56,
    FootHeight = 56,
    Inset = 16;

  private const float PillHeight = 26;

  private static readonly UiColor Muted = Colors.Muted;
  private static readonly UiColor Ink = Colors.Foreground;
  private static readonly UiColor Off = UiPalette.Disabled;
  private static readonly UiColor Divider = new Color(42 / 255f, 42 / 255f, 45 / 255f);
  private static readonly UiColor PillFill = new Color(.11f, .11f, .12f);
  private static readonly UiColor PillLine = new Color(1, 1, 1, .1f);

  private readonly float _width,
    _height;
  private readonly Func<string, RectTransform, IDisposable> _track;
  private readonly IDropDestination<KeyViewerLayerDrag> _drop;

  /// <param name="width">How wide the panel is; <paramref name="height"/> how tall.</param>
  /// <param name="track">Keeps each shown row's frame known, for carrying and pointing.</param>
  public KeyViewerLayersView(
    KeyViewerLayersViewModel vm,
    float width,
    float height,
    Func<string, RectTransform, IDisposable> track,
    IDropDestination<KeyViewerLayerDrag> drop
  )
    : base(vm)
  {
    _width = width;
    _height = height;
    _track = track;
    _drop = drop;
  }

  /// <summary>How tall the rows may stand in a panel of <paramref name="height"/>.</summary>
  [ElementUI.Pure]
  public static float ListHeight(float height) => Mathf.Max(0, height - HeadHeight - FootHeight - 1);

  public override View Body =>
    VStack(
        spacing: 0,
        Head(),
        List(),
        Spacer().Frame(maxWidth: float.PositiveInfinity, height: 1).Background(Divider),
        Foot()
      )
      .Frame(width: _width, height: _height, alignment: Alignment.TopLeading)
      .Overlay(Spacer().Frame(width: 1, height: _height).Background(Divider), Alignment.TopTrailing);

  // "Elements", and how many boxes there are, quietly.
  private View Head() =>
    HStack(
        spacing: 6,
        VAlignment.Center,
        Text(T.Layers.Title).Font(Font.Heading.Sized(16)).Foreground(Ink).LineLimit(1).Named("Layers heading"),
        Text(() => VM.CountText).Font(Font.Body.Sized(13)).Foreground(Muted).LineLimit(1).Named("Layers count")
      )
      .Padding(new Insets(0, Inset, 0, Inset))
      .Frame(width: _width, height: HeadHeight, alignment: Alignment.Leading);

  // The jump button must not resize the viewport as it appears or disappears.
  // Reserve its space only for lists that overflow, independent of the offset.
  private View List() =>
    VStack(
        spacing: 0,
        ScrollView(
            VStack(
                spacing: KeyViewerLayersViewModel.RowGap,
                ForEach(() => VM.Rows, row => row.Key, slot => new KeyViewerLayerRowView(slot, VM, _track))
              )
              .Padding(new Insets(0, Inset - 4, 4, Inset - 4))
              .Frame(width: _width, alignment: Alignment.TopLeading)
          )
          .Frame(width: _width, minHeight: 0, maxHeight: float.PositiveInfinity, alignment: Alignment.TopLeading)
          .DropDestination(_drop)
          .Named("Layers list"),
        If(
          () =>
            VM.Rows.Length * (KeyViewerLayersViewModel.RowHeight + KeyViewerLayersViewModel.RowGap)
              - KeyViewerLayersViewModel.RowGap
            > ListHeight(_height),
          () => If(() => VM.Below > 0, MoreBelow).Frame(width: _width, height: 40)
        )
      )
      .Frame(width: _width, height: ListHeight(_height), alignment: Alignment.TopLeading);

  private View MoreBelow() =>
    Button(
        HStack(
            spacing: 6,
            VAlignment.Center,
            Text(() => VM.BelowText).Font(Font.Body.Sized(12)).Foreground(Muted).LineLimit(1),
            Image(ElementIcons.Of(UiIconKind.Down), 12).Foreground(Muted)
          )
          .Padding(new Insets(0, 12, 0, 10))
          .Frame(height: PillHeight)
          .Background(PillFill, PillHeight * .5f, PillLine),
        () => VM.ScrollEnd?.Invoke(),
        ButtonStyle.Plain
      )
      .ButtonStyle(SurfaceHover.Of(PillHeight * .5f + 2))
      .Named("Layers more below");

  // How many are picked, and duplicate and delete for them.
  private View Foot() =>
    HStack(
        spacing: 4,
        VAlignment.Center,
        Text(() => VM.SelectionText)
          .Font(Font.Caption.Sized(13))
          .Foreground(Muted)
          .LineLimit(1)
          .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
          .Named("Layers selection"),
        IconAction(UiIconKind.Duplicate, "Layers duplicate", Strings.Common.Duplicate, () => VM.Duplicate()),
        IconAction(UiIconKind.Delete, "Layers delete", Strings.Common.Delete, () => VM.Delete())
      )
      .Padding(new Insets(0, Inset, 0, Inset - 4))
      .Frame(width: _width, height: FootHeight, alignment: Alignment.Leading);

  // An icon button for what is picked, grey while nothing is.
  private View IconAction(UiIconKind icon, string name, string hint, Action act) =>
    Button(
        Image(ElementIcons.Of(icon), 18)
          .Foreground(() => VM.HasSelection && !VM.Testing ? Ink : Off)
          .Frame(width: 34, height: 34, alignment: Alignment.Center),
        act,
        ButtonStyle.Plain
      )
      .ButtonStyle(SurfaceHover.Of(10))
      .Disabled(() => !VM.HasSelection || VM.Testing)
      .Hint(hint)
      .Named(name)
      .Frame(width: 34, height: 34);
}
