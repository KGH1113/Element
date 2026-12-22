using System;
using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Domain.Layout;
using Element.Presentation.Localization;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using T = Element.Presentation.Localization.Strings.EditorParts;

namespace Element.Presentation.OverlayEditor.Parts.Grow;

/// <summary>
/// Nine points of a box, one of which stays put when the element changes size.
/// Like a canvas-size anchor picker: the chosen point is filled, and arrows
/// on the points around it show which way the element grows. Auto follows the
/// point picked from where the element sits on screen, and the caption says
/// what the choice does. <see cref="GrowPointsView"/> draws the points.
/// </summary>
internal sealed class GrowPickerViewModel : ViewModel
{
  private static readonly UiColor Faint = new Color(1, 1, 1, .32f);

  // Auto sits on the popover's panel: a little lighter than it, opaque.
  private static readonly Color Rest = UiPalette.Wash(UiPalette.Popover, .07f);
  private readonly UiColor _chosen,
    _followed,
    _autoOn;

  /// <param name="picked">A point or Auto was clicked; the owner shows the choice with <see cref="Show"/>.</param>
  public GrowPickerViewModel(Action<OverlayGrowth> picked)
  {
    Color accent = UiPalette.SoftAccent;
    _chosen = accent;
    _followed = Color.Lerp(UiPalette.Muted, accent, .6f);
    _autoOn = Color.Lerp(Rest, accent, .3f);
    GrowPointViewModel[] points = new GrowPointViewModel[9];
    for (int i = 0; i < points.Length; i++)
      points[i] = Own(new GrowPointViewModel((OverlayGrowth)i, picked));
    Points = points;
    Auto = Command(() => picked(OverlayGrowth.Auto));
  }

  /// <summary>The nine points, row by row from the top left.</summary>
  public readonly IReadOnlyList<GrowPointViewModel> Points;

  /// <summary>Auto's fill: lit while it is the choice.</summary>
  public readonly State<UiColor> AutoFill = new(Rest);

  /// <summary>Auto's words: white while it is the choice, muted otherwise.</summary>
  public readonly State<UiColor> AutoInk = new(Colors.Muted);

  /// <summary>What the choice does.</summary>
  public readonly State<string> Caption = new("");

  /// <summary>Auto is the choice.</summary>
  public readonly State<bool> IsAuto = new(true);

  public Command Auto { get; }

  /// <summary>
  /// Shows <paramref name="growth"/>; with Auto, <paramref name="point"/> is
  /// the point picked for the element right now.
  /// </summary>
  public void Show(OverlayGrowth growth, Anchor9 point)
  {
    bool auto = growth == OverlayGrowth.Auto;
    int chosen = auto ? (int)point : (int)growth;
    int row = chosen / 3,
      column = chosen % 3;
    for (int i = 0; i < Points.Count; i++)
    {
      GrowPointViewModel cell = Points[i];
      int dx = i % 3 - column,
        dy = i / 3 - row;
      bool selected = i == chosen;
      bool next = !selected && Mathf.Abs(dx) <= 1 && Mathf.Abs(dy) <= 1;
      cell.Look.Value =
        selected ? GrowLook.Chosen
        : next ? GrowLook.Arrow
        : GrowLook.Dot;
      if (next)
        cell.Direction.Value = new Vector2(dx, dy);
      cell.DotColor.Value =
        !selected ? Faint
        : auto ? _followed
        : _chosen;
    }
    IsAuto.Value = auto;
    AutoFill.Value = auto ? _autoOn : Rest;
    AutoInk.Value = auto ? Colors.Foreground : Colors.Muted;
    string name = PointName((Anchor9)chosen);
    Caption.Value = auto ? T.Grow.AutomaticCaption(name) : T.Grow.FixedCaption(name);
  }

  /// <summary>What a grow button says: Automatic, or the point's name.</summary>
  public static string ShortName(OverlayGrowth growth) =>
    OverlayLayoutPosition.ValidGrowth(growth) ? PointName((Anchor9)(int)growth) : Strings.Common.Automatic;

  private static string PointName(Anchor9 point) =>
    point switch
    {
      Anchor9.TopLeft => T.Grow.Point.TopLeft,
      Anchor9.Top => T.Grow.Point.Top,
      Anchor9.TopRight => T.Grow.Point.TopRight,
      Anchor9.Left => T.Grow.Point.Left,
      Anchor9.Right => T.Grow.Point.Right,
      Anchor9.BottomLeft => T.Grow.Point.BottomLeft,
      Anchor9.Bottom => T.Grow.Point.Bottom,
      Anchor9.BottomRight => T.Grow.Point.BottomRight,
      _ => T.Grow.Point.Center,
    };
}
