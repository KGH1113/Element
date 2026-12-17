using System;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Layers;

/// <summary>
/// One row of the Elements list, 42 tall: the grip it is carried by, a small
/// swatch of the box (a key as it looks at rest, its letters in it; any other
/// box as the icon of its kind), its layer name or binding, and the eye that
/// hides it. A picked row is lit; a hidden one is quiet, its eye struck
/// through. A line above (or under) it shows where a carried row would land.
/// </summary>
internal sealed class KeyViewerLayerRowView : View<KeyViewerLayerRowViewModel>
{
  public const float Height = KeyViewerLayersViewModel.RowHeight;
  private const float Radius = 10,
    Swatch = 30;

  private static readonly UiColor Muted = Colors.Muted;
  private static readonly UiColor Ink = Colors.Foreground;
  private static readonly UiColor Clear = Color.clear;
  private static readonly UiColor HiddenFill = new Color(0, 0, 0, .22f);
  private static readonly UiColor SwatchFill = new Color(.055f, .055f, .06f);
  private static readonly UiColor SwatchLine = new Color(1, 1, 1, .06f);
  private static readonly UiColor EyeInk = new Color(.81f, .81f, .83f);

  // The highlight color it is drawn in; the list is drawn again when that changes.
  private readonly UiColor _accent = UiPalette.Accent;
  private readonly UiColor _picked = UiPalette.AccentSurface;
  private readonly KeyViewerLayersViewModel _list;
  private readonly Func<string, RectTransform, IDisposable> _track;

  /// <param name="track">Keeps the row's frame known while it shows, for pointing a carried row.</param>
  public KeyViewerLayerRowView(
    ItemSlot<KeyViewerLayerRowViewModel> slot,
    KeyViewerLayersViewModel list,
    Func<string, RectTransform, IDisposable> track
  )
    : base(slot)
  {
    _list = list;
    _track = track;
  }

  /// <summary>The name of a row's button, for finding it: "Layer row k:" or "s:" and the box's id.</summary>
  public static string RowName(bool stat, string id) => "Layer row " + (stat ? "s:" : "k:") + id;

  /// <summary>The name of a row's eye button: "Layer eye k:" or "s:" and the box's id.</summary>
  public static string EyeName(bool stat, string id) => "Layer eye " + (stat ? "s:" : "k:") + id;

  public override View Body =>
    Button(
        HStack(
            spacing: 8,
            Image(ElementIcons.Of(UiIconKind.Grip), 16)
              .Foreground(Muted)
              .Frame(width: 12, height: Height)
              .Named("Layer grip"),
            Tile().Opacity(() => VM.Hidden ? .4f : 1f),
            Text(() => VM.Name)
              .Font(Font.Body.Sized(14))
              .Foreground(() => VM.Hidden ? Muted : Ink)
              .LineLimit(1)
              .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
              .Named("Layer name"),
            Eye()
          )
          .Padding(new Insets(0, 4, 0, 4))
          .Frame(maxWidth: float.PositiveInfinity, height: Height, alignment: Alignment.Leading),
        () => _list.Pick(VM, EditorKeys.ShiftHeld || EditorKeys.CommandHeld),
        ButtonStyle.Plain
      )
      // The row lights as itself, corner for corner.
      .ButtonStyle(SurfaceHover.Of(Radius))
      .Configure<RectTransform>(rect => _track(VM.Key, rect))
      .Named("Layer row " + VM.Key)
      .Draggable(() => _list.DragOf(VM), Ghost)
      .Background(
        () =>
          VM.Selected ? _picked
          : VM.Hidden ? HiddenFill
          : Clear,
        Radius
      )
      .Overlay(Line(false), Alignment.Top)
      .Overlay(Line(true), Alignment.Bottom)
      .Frame(height: Height);

  // A dark swatch: a key as it looks at rest, any other box as the icon of its kind.
  private View Tile() =>
    Switch(() => VM.Kind, KindTile)
      .Frame(width: Swatch, height: Swatch, alignment: Alignment.Center)
      .Background(SwatchFill, 8, SwatchLine);

  private View KindTile(KeyViewerLayerKind kind) =>
    kind == KeyViewerLayerKind.Key
      ? Switch(
          () => VM.Tile.Length,
          length =>
            Text(() => VM.Tile)
              .Font(
                Font.Caption.Sized(
                  length <= 3 ? 9
                  : length == 4 ? 8
                  : 6
                )
              )
              .Foreground(() => VM.TileInk)
              .LineLimit(1)
              .TextAlignment(TextAlign.Center)
        )
        .Frame(width: 24, height: 20, alignment: Alignment.Center)
        .Background(() => VM.TileFill, 5)
      : Image(ElementIcons.Of(KeyViewerLayerKinds.IconOf(kind)), 16).Foreground(Muted);

  // Hides the box, or shows it again: an eye while it shows, the struck eye while it is hidden.
  private View Eye() =>
    Button(
        If(
            () => VM.Hidden,
            () => Image(ElementIcons.Of(UiIconKind.Hidden), 20).Foreground(Muted),
            () => Image(ElementIcons.Of(UiIconKind.Eye), 20).Foreground(EyeInk)
          )
          .Frame(width: 28, height: 28, alignment: Alignment.Center),
        () => _list.ToggleHidden(VM),
        ButtonStyle.Plain
      )
      .ButtonStyle(SurfaceHover.Of(14))
      .Hint(() => VM.Hidden ? L("보이기", "Show") : L("숨기기", "Hide"))
      .Named("Layer eye " + VM.Key)
      .Frame(width: 28, height: 28);

  // The line a carried row would land on, above this row or (at the end of a kind) under it.
  private View Line(bool below) =>
    Spacer()
      .Frame(maxWidth: float.PositiveInfinity, height: 2)
      .Background(_accent, 1)
      .Padding(new Insets(0, 2, 0, 2))
      .Hidden(() => !(below ? VM.InsertBelow : VM.InsertAbove));

  // The carried row beside the pointer: its name on an opaque pill.
  private static View Ghost(KeyViewerLayerDrag drag) =>
    Text(drag.Name)
      .Font(Font.Body.Sized(14))
      .Foreground(Ink)
      .LineLimit(1)
      .Padding(new Insets(0, 14, 0, 14))
      .Frame(height: 34)
      .Background(UiPalette.Wash(UiPalette.EditorDim, .16f), Radius, UiPalette.Accent);
}
