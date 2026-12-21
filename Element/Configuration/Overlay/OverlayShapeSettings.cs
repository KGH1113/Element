using System;
using System.Collections.Generic;

namespace Element.Configuration.Overlay;

// Width, Height and StrokeWidth are reference units (1920x1080) before the
// element's Scale, which grows the whole shape uniformly. Rotation (degrees,
// clockwise) turns what is drawn around the box's middle; the box itself,
// where the element sits, stays as it is. With KeepRatio the height follows
// the width as Height / Width says.
[Serializable]
[CopiedInPlace]
public sealed class OverlayShapeSettings
{
  public OverlayShapeKind Kind = OverlayShapeKind.Square;
  public float Width = 160f;
  public float Height = 160f;
  public List<OverlayShapePoint> Points = new();
  public OverlayColorSettings Fill = OverlayColorSettings.HighlightColor();
  public OverlayColorSettings Stroke = OverlayColorSettings.Custom("#FFFFFF");
  public float StrokeWidth;
  public string WidthFormula = string.Empty;
  public string HeightFormula = string.Empty;
  public string StrokeWidthFormula = string.Empty;
  public float Rotation;
  public string RotationFormula = string.Empty;
  public bool KeepRatio;

  // Whether the height keeps the ratio, as a variable giving true or false; empty for the plain switch.
  public string KeepRatioFormula = string.Empty;

  // 그림자 under the fill and the border; none until its color has some opacity.
  public OverlayShadowSettings Shadow = OverlayShadowSettings.ForShape();

  public OverlayShapeSettings Clone()
  {
    OverlayShapeSettings copy = new()
    {
      Kind = Kind,
      Width = Width,
      Height = Height,
      Fill = (Fill ?? OverlayColorSettings.HighlightColor()).Clone(),
      Stroke = (Stroke ?? OverlayColorSettings.Custom("#FFFFFF")).Clone(),
      StrokeWidth = StrokeWidth,
      WidthFormula = WidthFormula ?? string.Empty,
      HeightFormula = HeightFormula ?? string.Empty,
      StrokeWidthFormula = StrokeWidthFormula ?? string.Empty,
      Rotation = Rotation,
      RotationFormula = RotationFormula ?? string.Empty,
      KeepRatio = KeepRatio,
      KeepRatioFormula = KeepRatioFormula ?? string.Empty,
      Shadow = (Shadow ?? OverlayShadowSettings.ForShape()).Clone(),
    };
    if (Points != null)
      foreach (OverlayShapePoint point in Points)
        if (point != null)
          copy.Points.Add(point.Clone());
    return copy;
  }

  public bool SameAs(OverlayShapeSettings other)
  {
    if (
      other == null
      || Kind != other.Kind
      || Width != other.Width
      || Height != other.Height
      || StrokeWidth != other.StrokeWidth
      || Rotation != other.Rotation
      || KeepRatio != other.KeepRatio
      || !OverlayColorSettings.SameFormula(KeepRatioFormula, other.KeepRatioFormula)
      || !OverlayColorSettings.SameFormula(RotationFormula, other.RotationFormula)
      || !OverlayColorSettings.SameFormula(WidthFormula, other.WidthFormula)
      || !OverlayColorSettings.SameFormula(HeightFormula, other.HeightFormula)
      || !OverlayColorSettings.SameFormula(StrokeWidthFormula, other.StrokeWidthFormula)
      || !(Fill?.SameAs(other.Fill) ?? other.Fill == null)
      || !(Stroke?.SameAs(other.Stroke) ?? other.Stroke == null)
      || !(Shadow?.SameAs(other.Shadow) ?? other.Shadow == null)
    )
      return false;
    int count = Points?.Count ?? 0;
    if (count != (other.Points?.Count ?? 0))
      return false;
    for (int i = 0; i < count; i++)
      if (!(Points[i]?.SameAs(other.Points[i]) ?? other.Points[i] == null))
        return false;
    return true;
  }
}
