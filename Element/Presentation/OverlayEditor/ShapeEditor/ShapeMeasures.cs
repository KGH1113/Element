using System;
using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Shape;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Popovers;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using UnityEngine;
using UnityEngine.UI;
using static Element.Presentation.Ui.Theme.UiLocale;
using NVector2 = System.Numerics.Vector2;

namespace Element.Presentation.OverlayEditor.ShapeEditor;

/// <summary>
/// What shapes the box, around it: W under it, H beside it, a link between
/// them at the corner that keeps the height in ratio, an arc outside each
/// corner that opens the corner's rounding next to it, and over it the
/// rotation with the two flips beside it.
/// </summary>
internal sealed class ShapeMeasures
{
  /// <summary>Between the shape and W or H, in frame units.</summary>
  public const float Gap = 22;

  /// <summary>Room the rotation takes over the shape.</summary>
  public const float TurnRoom = FormulaFieldView.Height + Gap;

  public const string WidthKey = "width",
    HeightKey = "height";

  private const float RadiusOffset = 48,
    RadiusStep = 10,
    MeasureClearance = 6;

  private readonly List<FormulaFieldView> _radiusFields = new();
  private readonly List<string> _radiusKeys = new();
  private readonly List<Button> _arcs = new();
  private readonly List<NVector2> _corners = new(4);
  private FormulaFieldView _widthField,
    _heightField;
  private FormulaFieldView _rotationField;
  private Button _link,
    _flipAcross,
    _flipDown;
  private UiIcon _linkIcon;
  private bool? _flipAcrossLit,
    _flipDownLit;

  private const float LinkSize = 32;

  public FormulaFieldView RotationField => _rotationField;

  public FormulaFieldView WidthField => _widthField;

  public FormulaFieldView HeightField => _heightField;

  public IReadOnlyList<FormulaFieldView> RadiusFields => _radiusFields;

  public IReadOnlyList<Button> Arcs => _arcs;

  /// <summary>The key of corner <paramref name="index"/>'s rounding.</summary>
  public string RadiusKey(int index) => _radiusKeys[index];

  /// <param name="link">The link between W and H pressed: the height keeps the ratio, or lets go of it.</param>
  /// <param name="flipAcross">The left-to-right flip pressed.</param>
  /// <param name="flipDown">The upside-down flip pressed.</param>
  public void Build(
    EditorFramePanel screen,
    OverlayShapeKind kind,
    Action<string> activate,
    Action link,
    Action flipAcross,
    Action flipDown,
    bool reduceMotion
  )
  {
    _radiusFields.Clear();
    _radiusKeys.Clear();
    _arcs.Clear();
    _widthField = Field(screen, "Width", WidthKey, L("너비", "Width"), activate, reduceMotion);
    _heightField = Field(screen, "Height", HeightKey, L("높이", "Height"), activate, reduceMotion);
    _link = screen.Ui.IconButton("Keep ratio", screen.Frame, 0, 0, LinkSize, link, UiIconKind.Unlink);
    _linkIcon = _link.GetComponentInChildren<UiIcon>(true);
    _rotationField = new FormulaFieldView(
      screen.Ui,
      screen.Frame,
      "Rotation",
      "°",
      () => activate(ShapeTurn.RotationKey),
      reduceMotion,
      L("회전", "Rotation")
    );
    _flipAcrossLit = _flipDownLit = null;
    _flipAcross = screen.Ui.IconButton("Flip across", screen.Frame, 0, 0, LinkSize, flipAcross, UiIconKind.Flip);
    _flipDown = screen.Ui.IconButton("Flip down", screen.Frame, 0, 0, LinkSize, flipDown, UiIconKind.FlipDown);
    int corners = OverlayShapeGeometry.DefaultPoints(kind).Count;
    for (int i = 0; i < corners; i++)
    {
      string key = "radius:" + i;
      _radiusKeys.Add(key);
      _arcs.Add(
        ShapeCornerArcGraphic.Create(
          screen.Ui,
          screen.Frame,
          L("꼭짓점 둥글기 ", "Corner rounding ") + (i + 1),
          () => activate(key),
          reduceMotion
        )
      );
      _radiusFields.Add(
        Field(
          screen,
          L("꼭짓점 둥글기 값 ", "Corner radius ") + (i + 1),
          key,
          L("둥글기", "Radius"),
          activate,
          reduceMotion
        )
      );
    }
  }

  private static FormulaFieldView Field(
    EditorFramePanel screen,
    string name,
    string key,
    string prefix,
    Action<string> activate,
    bool reduceMotion
  ) => new(screen.Ui, screen.Frame, name, "px", () => activate(key), reduceMotion, prefix);

  /// <summary>
  /// W under the shape and H beside it; an arc outside each corner, with the
  /// corner's rounding shown while it is edited. Gradient handles may sit on
  /// a corner, so the arcs step aside while they show.
  /// </summary>
  public void LayOut(ShapePreview preview, ShapeNumbers numbers, bool corners, bool handles, bool reduceMotion)
  {
    OverlayShapeSettings resolved = preview.Resolved;
    float left = preview.TopLeft.x,
      top = preview.TopLeft.y;
    float boxWidth = resolved.Width * preview.UnitsToFrame,
      boxHeight = resolved.Height * preview.UnitsToFrame;
    numbers.Show(_widthField, WidthKey);
    Rect width = new(
      left + boxWidth * .5f - _widthField.Width * .5f,
      top + boxHeight + Gap,
      _widthField.Width,
      FormulaFieldView.Height
    );
    _widthField.Place(width.x, width.y);
    numbers.Show(_heightField, HeightKey);
    Rect height = new(
      left + boxWidth + Gap,
      top + boxHeight * .5f - FormulaFieldView.Height * .5f,
      _heightField.Width,
      FormulaFieldView.Height
    );
    _heightField.Place(height.x, height.y);
    // At the corner between them, joined while the height keeps the ratio.
    UiFactory.Place(
      (RectTransform)_link.transform,
      left + boxWidth + Gap * .5f - LinkSize * .5f + 6,
      top + boxHeight + Gap * .5f - LinkSize * .5f + 6,
      LinkSize,
      LinkSize
    );
    UiIconKind linkKind = resolved.KeepRatio ? UiIconKind.Link : UiIconKind.Unlink;
    if (_linkIcon != null && _linkIcon.Kind != linkKind)
    {
      _linkIcon.Kind = linkKind;
      _linkIcon.SetVerticesDirty();
    }
    // The rotation over the shape, its flips beside it, lit while they hold.
    numbers.Show(_rotationField, ShapeTurn.RotationKey);
    float turnWidth = _rotationField.Width + 2 * (LinkSize + 4);
    float turnLeft = left + boxWidth * .5f - turnWidth * .5f,
      turnTop = top - TurnRoom;
    _rotationField.Place(turnLeft, turnTop);
    float flipTop = turnTop + FormulaFieldView.Height * .5f - LinkSize * .5f;
    UiFactory.Place(
      (RectTransform)_flipAcross.transform,
      turnLeft + _rotationField.Width + 4,
      flipTop,
      LinkSize,
      LinkSize
    );
    UiFactory.Place(
      (RectTransform)_flipDown.transform,
      turnLeft + _rotationField.Width + LinkSize + 8,
      flipTop,
      LinkSize,
      LinkSize
    );
    Lit(_flipAcross, resolved.FlipX, ref _flipAcrossLit);
    Lit(_flipDown, resolved.FlipY, ref _flipDownLit);

    OverlayShapeGeometry.Corners(resolved, _corners);
    for (int i = 0; i < _arcs.Count; i++)
    {
      bool corner = corners && i < _corners.Count && !handles;
      string key = _radiusKeys[i];
      bool editing = corner && numbers.Field == key;
      _arcs[i].gameObject.SetActive(corner);
      _radiusFields[i].SetVisible(editing);
      if (!corner)
        continue;
      Vector2 point = preview.Frame(_corners[i]);
      Vector2 outward = Outward(i);
      RectTransform arc = (RectTransform)_arcs[i].transform;
      UiFactory.Place(
        arc,
        point.x - ShapeCornerArcGraphic.Size * .5f,
        point.y - ShapeCornerArcGraphic.Size * .5f,
        ShapeCornerArcGraphic.Size,
        ShapeCornerArcGraphic.Size
      );
      arc.GetComponent<ShapeCornerArcGraphic>().Angle = Mathf.Atan2(outward.y, outward.x) * Mathf.Rad2Deg;
      ShapeCornerArcGraphic.Paint(_arcs[i], editing, reduceMotion);
      if (!editing)
        continue;
      FormulaFieldView radius = _radiusFields[i];
      numbers.Show(radius, key);
      // Further out along the corner rather than against W or H.
      Vector2 center = point + outward * RadiusOffset;
      Rect place = PillAt(center, radius.Width);
      for (int step = 0; step < 8 && (Touches(place, width) || Touches(place, height)); step++)
      {
        center += outward * RadiusStep;
        place = PillAt(center, radius.Width);
      }
      radius.Place(place.x, place.y);
      radius.Root.SetAsLastSibling();
    }
  }

  // A flip in the highlight color while it holds; told only when that changes.
  private static void Lit(Button button, bool on, ref bool? shown)
  {
    if (shown == on)
      return;
    shown = on;
    UiIconInteraction feedback = button.GetComponent<UiIconInteraction>();
    feedback?.SetPalette(on ? UiPalette.SoftAccent : UiPalette.Foreground, UiPalette.SoftAccent);
  }

  private static Rect PillAt(Vector2 center, float width) =>
    new(center.x - width * .5f, center.y - FormulaFieldView.Height * .5f, width, FormulaFieldView.Height);

  private static bool Touches(Rect a, Rect b) =>
    a.xMin < b.xMax + MeasureClearance
    && b.xMin < a.xMax + MeasureClearance
    && a.yMin < b.yMax + MeasureClearance
    && b.yMin < a.yMax + MeasureClearance;

  /// <summary>The corner's arc whose screen point is over it, or -1.</summary>
  public int ArcAt(Vector2 screen, bool shownOnly)
  {
    for (int i = 0; i < _arcs.Count; i++)
      if (
        (!shownOnly || _arcs[i].gameObject.activeSelf)
        && PopoverPlacement.Contains((RectTransform)_arcs[i].transform, screen)
      )
        return i;
    return -1;
  }

  // Away from the shape across the corner (screen y down).
  private Vector2 Outward(int index)
  {
    int count = _corners.Count;
    NVector2 vertex = _corners[index];
    NVector2 toPrevious = NVector2.Normalize(_corners[(index + count - 1) % count] - vertex);
    NVector2 toNext = NVector2.Normalize(_corners[(index + 1) % count] - vertex);
    NVector2 inward = toPrevious + toNext;
    Vector2 direction = inward.LengthSquared() > 1e-6f ? -new Vector2(inward.X, inward.Y).normalized : Vector2.up;
    // Corners moved in 1.1.0 can point inward; keep the arc outside the middle.
    NVector2 center = NVector2.Zero;
    foreach (NVector2 corner in _corners)
      center += corner;
    center /= count;
    Vector2 away = new(vertex.X - center.X, vertex.Y - center.Y);
    if (Vector2.Dot(direction, away) < 0)
      direction = -direction;
    return direction;
  }
}
