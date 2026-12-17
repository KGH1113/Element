using System;
using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Variables;

namespace Element.Domain.Overlay.Values;

/// <summary>Resolve references only on deletion. Match actual operands, never words or a partial key.</summary>
internal static class OverlayStorageUse
{
  public static List<string> Elements(IEnumerable<OverlayLayoutSettings> layouts, string key)
  {
    List<string> ids = new();
    foreach (OverlayLayoutSettings layout in layouts)
    {
      if (layout == null || !layout.Enabled)
        continue;
      if (
        Uses(layout.GrowFromFormula, key)
        || Uses(layout.VisibleFormula, key)
        || Uses(layout.MoveXFormula, key)
        || Uses(layout.MoveYFormula, key)
        || Text(layout.Text, key)
        || Shape(layout.Shape, key)
      )
        ids.Add(layout.Id);
    }
    return ids;
  }

  public static bool Reads(OverlayStorageSettings storage, string key)
  {
    if (storage == null || storage.Key == key)
      return false;
    if (Uses(storage.Initial, key))
      return true;
    if (storage.Rules != null)
      foreach (OverlayStorageRule rule in storage.Rules)
        if (Uses(rule?.When, key) || Uses(rule?.Value, key))
          return true;
    return false;
  }

  private static bool Text(OverlayTextSettings text, string key)
  {
    if (Shadow(text?.Shadow, key))
      return true;
    if (text?.Runs != null)
      foreach (OverlayTextRun run in text.Runs)
        if (
          run != null
          && (
            Uses(run.Value, key)
            || Uses(run.SizeFormula, key)
            || Uses(run.Font, key)
            || Uses(run.AnimateFormula, key)
            || Color(run.Color, key)
          )
        )
          return true;
    return false;
  }

  private static bool Shape(OverlayShapeSettings shape, string key)
  {
    if (shape == null)
      return false;
    if (
      Uses(shape.WidthFormula, key)
      || Uses(shape.HeightFormula, key)
      || Uses(shape.RotationFormula, key)
      || Uses(shape.KeepRatioFormula, key)
      || Uses(shape.StrokeWidthFormula, key)
      || Color(shape.Fill, key)
      || Color(shape.Stroke, key)
      || Shadow(shape.Shadow, key)
    )
      return true;
    if (shape.Points != null)
      foreach (OverlayShapePoint point in shape.Points)
        if (Uses(point?.RadiusFormula, key))
          return true;
    return false;
  }

  private static bool Shadow(OverlayShadowSettings shadow, string key) =>
    shadow != null
    && (
      Uses(shadow.XFormula, key)
      || Uses(shadow.YFormula, key)
      || Uses(shadow.SizeFormula, key)
      || Uses(shadow.BlurFormula, key)
      || Color(shadow.Color, key)
    );

  private static bool Color(OverlayColorSettings color, string key)
  {
    if (color == null)
      return false;
    if (
      Uses(color.Formula, key)
      || Uses(color.AlphaFormula, key)
      || Uses(color.TintFormula, key)
      || Uses(color.ImageFlipXFormula, key)
      || Uses(color.ImageFlipYFormula, key)
      || Uses(color.Gradient?.AngleFormula, key)
    )
      return true;
    if (color.Gradient?.Stops != null)
      foreach (OverlayGradientStop stop in color.Gradient.Stops)
        if (Uses(stop?.PositionFormula, key) || Uses(stop?.AlphaFormula, key))
          return true;
    return false;
  }

  private static bool Uses(string formula, string key) =>
    !string.IsNullOrEmpty(formula)
    && formula.IndexOf(key, StringComparison.Ordinal) >= 0
    && Contains(OverlayVariable.Parse(formula), key);

  private static bool Contains(OverlayVariable variable, string key)
  {
    for (int i = 0; i < variable.Count; i++)
    {
      OverlayPiece piece = variable[i];
      if (piece.Kind == OverlayPieceKind.Value && OverlayValueCatalog.Get(piece.Value).Key == key)
        return true;
      foreach (OverlayVariable slot in piece.Slots)
        if (Contains(slot, key))
          return true;
    }
    return false;
  }
}
