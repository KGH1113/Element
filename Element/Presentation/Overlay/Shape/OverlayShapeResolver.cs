using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Gradient;
using Element.Domain.Overlay.Images;
using Element.Domain.Overlay.Shape;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Text;
using UnityEngine;

namespace Element.Presentation.Overlay.Shape;

/// <summary>
/// Every number of a shape that can follow a value, parsed once, and worked
/// out into a copy for drawing. Shared by the overlay and the shape editor.
/// </summary>
internal sealed class OverlayShapeResolver
{
  private OverlayVariable _width,
    _height,
    _stroke,
    _rotation,
    _tintCases,
    _flipX,
    _flipY,
    _keepRatio;
  private bool _holdsImages;
  private readonly List<OverlayVariable> _radius = new(4);
  private readonly OverlayGradientFormulas _fillGradient = new(),
    _strokeGradient = new();
  private readonly OverlayResolvedGradient _fillPaint = new(),
    _strokePaint = new();
  private readonly OverlayShadowResolver _shadow = new();

  public OverlayValueMask Mask { get; private set; }
  public OverlayVariable FillAlpha { get; private set; }
  public OverlayVariable StrokeAlpha { get; private set; }

  /// <summary>Cases that give the fill another color while they hold; null for none.</summary>
  public OverlayVariable FillCases { get; private set; }

  /// <summary>Cases that give the border another color while they hold; null for none.</summary>
  public OverlayVariable StrokeCases { get; private set; }

  /// <summary>The fill's gradient as last resolved by <see cref="ResolvePaints"/>; null when solid.</summary>
  public OverlayResolvedGradient FillGradient { get; private set; }

  /// <summary>The border's gradient as last resolved; null when solid.</summary>
  public OverlayResolvedGradient StrokeGradient { get; private set; }

  public void Compile(OverlayShapeSettings shape)
  {
    _width = Parse(shape.WidthFormula);
    _height = Parse(shape.HeightFormula);
    _stroke = Parse(shape.StrokeWidthFormula);
    _rotation = Parse(shape.RotationFormula);
    _tintCases = OverlayFormulaText.Compile(shape.Fill?.TintFormula);
    _flipX = Parse(shape.Fill?.ImageFlipXFormula);
    _flipY = Parse(shape.Fill?.ImageFlipYFormula);
    _keepRatio = Parse(shape.KeepRatioFormula);
    _holdsImages = OverlayImageUse.Holds(shape.Fill);
    FillAlpha = Parse(shape.Fill?.AlphaFormula);
    StrokeAlpha = Parse(shape.Stroke?.AlphaFormula);
    FillCases = OverlayTextComposer.Cases(shape.Fill);
    StrokeCases = OverlayTextComposer.Cases(shape.Stroke);
    _fillGradient.Compile(shape.Fill);
    _strokeGradient.Compile(shape.Stroke);
    _shadow.Compile(shape.Shadow);
    Mask =
      _shadow.Mask
      | Bits(_width)
      | Bits(_height)
      | Bits(_stroke)
      | Bits(_rotation)
      | Bits(_tintCases)
      | Bits(_flipX)
      | Bits(_flipY)
      | Bits(_keepRatio)
      | Bits(FillAlpha)
      | Bits(StrokeAlpha)
      | Bits(FillCases)
      | Bits(StrokeCases)
      | _fillGradient.Mask
      | _strokeGradient.Mask;
    _radius.Clear();
    foreach (OverlayShapePoint point in shape.Points)
    {
      _radius.Add(Parse(point.RadiusFormula));
      Mask |= Bits(_radius[_radius.Count - 1]);
    }
  }

  /// <summary>
  /// Copies <paramref name="shape"/> into <paramref name="output"/> with every
  /// formula worked out. Formulas give pixels as drawn, so they are divided by
  /// the element's scale.
  /// </summary>
  public void Resolve(OverlayShapeSettings shape, IOverlayNumberSource source, float scale, OverlayShapeSettings output)
  {
    scale = Mathf.Max(.01f, scale);
    output.Kind = shape.Kind;
    output.Fill = shape.Fill;
    output.Stroke = shape.Stroke;
    output.Width = Mathf.Max(OverlayShapeGeometry.MinimumSize, Number(_width, source, shape.Width * scale) / scale);
    output.Height = Mathf.Max(OverlayShapeGeometry.MinimumSize, Number(_height, source, shape.Height * scale) / scale);
    // Kept in ratio, the height follows the width as the plain numbers say.
    bool keep = Switch(_keepRatio, source, shape.KeepRatio);
    if (keep && shape.Width > 0)
      output.Height = Mathf.Max(OverlayShapeGeometry.MinimumSize, output.Width * shape.Height / shape.Width);
    output.Rotation = Number(_rotation, source, shape.Rotation);
    output.KeepRatio = keep;
    output.StrokeWidth = Mathf.Max(0, Number(_stroke, source, shape.StrokeWidth * scale) / scale);
    while (output.Points.Count < shape.Points.Count)
      output.Points.Add(new OverlayShapePoint());
    if (output.Points.Count > shape.Points.Count)
      output.Points.RemoveRange(shape.Points.Count, output.Points.Count - shape.Points.Count);
    for (int i = 0; i < shape.Points.Count; i++)
    {
      OverlayShapePoint point = shape.Points[i];
      OverlayShapePoint resolved = output.Points[i];
      resolved.X = point.X;
      resolved.Y = point.Y;
      resolved.Radius = Mathf.Max(0, Number(_radius[i], source, point.Radius * scale) / scale);
    }
  }

  /// <summary>
  /// Works out the fill's and the border's gradients for <paramref name="resolved"/>'s
  /// box into <see cref="FillGradient"/> and <see cref="StrokeGradient"/>. A
  /// case that holds gives a solid color instead.
  /// </summary>
  public void ResolvePaints(OverlayShapeSettings resolved, IOverlayNumberSource source, Color highlight)
  {
    FillGradient =
      !Holds(FillCases, source)
      && _fillGradient.Resolve(resolved.Fill, highlight, source, resolved.Width, resolved.Height, _fillPaint)
        ? _fillPaint
        : null;
    StrokeGradient =
      !Holds(StrokeCases, source)
      && _strokeGradient.Resolve(resolved.Stroke, highlight, source, resolved.Width, resolved.Height, _strokePaint)
        ? _strokePaint
        : null;
  }

  /// <summary>The fill as drawn now: its own color, or the one a case gives.</summary>
  public Color FillColor(OverlayShapeSettings resolved, IOverlayNumberSource source, Color highlight) =>
    OverlayTextComposer.Resolve(resolved.Fill, highlight, FillAlpha, source, FillCases, out _);

  /// <summary>
  /// The image the fill shows now, by name: the one a case gives while it
  /// holds, otherwise the fill's own; empty for an image yet to be picked,
  /// null while it shows a color.
  /// </summary>
  public string FillImage(OverlayShapeSettings resolved, IOverlayNumberSource source)
  {
    OverlayColorSettings fill = resolved.Fill;
    if (fill == null)
      return null;
    if (FillCases != null && FillCases.TryPaint(source, out OverlayPiece paint))
      return paint.Kind == OverlayPieceKind.Image ? paint.Text : null;
    if (fill.IsImage)
      return fill.Image;
    return _holdsImages ? string.Empty : null;
  }

  /// <summary>Whether an image fill is mirrored left to right now.</summary>
  public bool FlipX(OverlayShapeSettings resolved, IOverlayNumberSource source) =>
    Switch(_flipX, source, resolved.Fill?.ImageFlipX ?? false);

  /// <summary>Whether an image fill is upside down now.</summary>
  public bool FlipY(OverlayShapeSettings resolved, IOverlayNumberSource source) =>
    Switch(_flipY, source, resolved.Fill?.ImageFlipY ?? false);

  // A true-or-false field: what its variable gives, or its plain switch.
  private static bool Switch(OverlayVariable formula, IOverlayNumberSource source, bool plain) =>
    formula != null && formula.Count > 0 ? formula.TryBool(source, out bool value) && value : plain;

  /// <summary>An image fill's color: its tint (white for none), as opaque as the tint and the fill's opacity together.</summary>
  public Color ImageTint(OverlayShapeSettings resolved, IOverlayNumberSource source, Color highlight)
  {
    OverlayColorSettings fill = resolved.Fill;
    float opacity = OverlayTextComposer.Resolve(fill, highlight, FillAlpha, source).a;
    Color tint;
    if (
      _tintCases != null
      && OverlayVariableEvaluator.TryRgba(
        _tintCases,
        source,
        OverlayTextComposer.Rgba(highlight),
        out OverlayRgba given
      )
    )
      tint = new Color(given.R, given.G, given.B, 1);
    else
      tint =
        fill == null ? Color.white
        : fill.TintHighlight ? highlight
        : OverlayTextComposer.ParseHex(fill.TintHex);
    tint.a = opacity;
    return tint;
  }

  /// <summary>
  /// The shadow as drawn now, in the box's units: its numbers are pixels as
  /// drawn, like the border width's, so they are divided by the element's scale.
  /// </summary>
  public OverlayShadowLook Shadow(OverlayShapeSettings shape, IOverlayNumberSource source, Color highlight, float scale)
  {
    scale = Mathf.Max(.01f, scale);
    OverlayShadowLook look = _shadow.Resolve(shape?.Shadow, source, highlight, scale);
    return new OverlayShadowLook(look.Color, look.X / scale, look.Y / scale, look.Size / scale, look.Blur / scale);
  }

  /// <summary>The border as drawn now: its own color, or the one a case gives.</summary>
  public Color StrokeColor(OverlayShapeSettings resolved, IOverlayNumberSource source, Color highlight) =>
    OverlayTextComposer.Resolve(resolved.Stroke, highlight, StrokeAlpha, source, StrokeCases, out _);

  private static bool Holds(OverlayVariable cases, IOverlayNumberSource source) =>
    cases != null && OverlayVariableEvaluator.TryRgba(cases, source, default, out _);

  private static float Number(OverlayVariable formula, IOverlayNumberSource source, float fallback)
  {
    double value = OverlayFormulaText.Resolve(formula, source, fallback);
    return Mathf.Clamp((float)value, -100000, 100000);
  }

  private static OverlayVariable Parse(string text) => OverlayFormulaText.Compile(text);

  private static OverlayValueMask Bits(OverlayVariable formula) => OverlayTextComposer.Mask(formula);
}
