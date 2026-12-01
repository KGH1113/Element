using System.Collections.Generic;
using System.Text;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Gradient;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Values;
using UnityEngine;

namespace Element.Presentation.Overlay.Text;

// Turns text runs into TMP rich text. Literal text never becomes markup, and
// a value is wrapped in a link so its characters can be found after layout:
// every value in the editor, animated ones in the overlay.
internal static class OverlayTextComposer
{
  public const string ValueLink = "v";

  /// <summary>
  /// Parses every formula in <paramref name="runs"/>; returns the values they
  /// use. Gradient runs take a slot in <paramref name="gradients"/>.
  /// </summary>
  public static OverlayValueMask Compile(
    IReadOnlyList<OverlayTextRun> runs,
    List<OverlayCompiledRun> output,
    OverlayTextGradients gradients = null
  )
  {
    output.Clear();
    gradients?.Clear();
    OverlayValueMask mask = OverlayValueMask.None;
    if (runs == null)
      return mask;
    foreach (OverlayTextRun run in runs)
    {
      if (run == null)
        continue;
      OverlayCompiledRun compiled = new()
      {
        Run = run,
        Value = run.IsValue ? OverlayFormulaText.Compile(run.Value) : null,
        Size = OverlayFormulaText.Compile(run.SizeFormula),
        Alpha = OverlayFormulaText.Compile(run.Color?.AlphaFormula),
        Cases = Cases(run.Color),
        Font = OverlayFontKey.Normalize(run.Font),
      };
      if (run.IsValue && compiled.Value == null)
        continue;
      if (gradients != null && run.Color != null && run.Color.IsGradient)
        compiled.Gradient = gradients.Add(run.Color);
      mask |= Mask(compiled.Value) | Mask(compiled.Size) | Mask(compiled.Alpha) | Mask(compiled.Cases);
      output.Add(compiled);
    }
    return mask | (gradients?.Mask ?? OverlayValueMask.None);
  }

  /// <summary>
  /// Live overlay text. Values without data show their sample only when
  /// <paramref name="samples"/>. Size formulas give pixels as drawn, so they are
  /// divided by <paramref name="elementScale"/>. Runs in another font than the
  /// default switch to it through <paramref name="fonts"/>. Each animated
  /// value adds where its text sits in <paramref name="output"/> to
  /// <paramref name="animated"/>, in order; one showing something is a link,
  /// one showing nothing has no link and a length of zero.
  /// </summary>
  public static void Compose(
    StringBuilder output,
    IReadOnlyList<OverlayCompiledRun> runs,
    OverlayValues values,
    bool samples,
    Color highlight,
    float elementScale,
    OverlayFonts fonts = null,
    List<(int Start, int Length)> animated = null
  )
  {
    output.Clear();
    animated?.Clear();
    if (runs == null)
      return;
    IOverlayNumberSource source = samples ? values?.WithSamples : values;
    foreach (OverlayCompiledRun compiled in runs)
    {
      OverlayTextRun run = compiled.Run;
      float size = Size(run.Size, compiled.Size, source, elementScale);
      string font = fonts?.OpenTag(compiled.Font);
      // A case that holds gives a solid color, over a gradient too.
      Color solid = Resolve(run.Color, highlight, compiled.Alpha, source, compiled.Cases, out bool cased);
      Color color =
        compiled.Gradient >= 0 && !cased
          ? OverlayTextGradients.Marker(compiled.Gradient)
          : OverlayTextGradients.AvoidMarker(solid);
      OpenStyle(output, color, size, font);
      if (compiled.Value != null)
      {
        if (run.Animate)
          AppendAnimated(output, compiled.Value, values, samples, animated);
        else
          OverlayFormulaText.Append(output, compiled.Value, values, samples);
      }
      else
        AppendLiteral(output, run.Text);
      CloseStyle(output, size, font);
    }
  }

  private static void AppendAnimated(
    StringBuilder output,
    OverlayVariable value,
    OverlayValues values,
    bool samples,
    List<(int Start, int Length)> animated
  )
  {
    int tag = output.Length;
    output.Append("<link=\"").Append(ValueLink).Append("\">");
    int start = output.Length;
    OverlayFormulaText.Append(output, value, values, samples);
    int length = output.Length - start;
    if (length == 0)
    {
      // Nothing to grow: no link, so the links stay one per value shown.
      output.Length = tag;
      animated?.Add((tag, 0));
      return;
    }
    output.Append("</link>");
    animated?.Add((start, length));
  }

  /// <summary>The values <paramref name="formula"/> uses; none without a formula.</summary>
  public static OverlayValueMask Mask(OverlayVariable formula) => formula?.Mask ?? OverlayValueMask.None;

  /// <summary>A run's size in reference pixels; a size formula's pixels are as drawn.</summary>
  public static float Size(float size, OverlayVariable formula, IOverlayNumberSource source, float elementScale)
  {
    if (formula == null)
      return size;
    double pixels = OverlayFormulaText.Resolve(formula, source, double.NaN);
    if (double.IsNaN(pixels))
      return size;
    return Mathf.Clamp((float)pixels, 1, 1000) / Mathf.Max(.01f, elementScale);
  }

  public static Color Resolve(OverlayColorSettings color, Color highlight)
  {
    if (color == null)
      return Color.white;
    Color result = color.Highlight ? highlight : ParseHex(color.Hex);
    result.a = Mathf.Clamp01(color.Alpha);
    return result;
  }

  /// <summary>The color with its opacity formula (percent) applied when it has one.</summary>
  public static Color Resolve(
    OverlayColorSettings color,
    Color highlight,
    OverlayVariable alpha,
    IOverlayNumberSource source
  )
  {
    Color result = Resolve(color, highlight);
    if (alpha != null)
    {
      double percent = OverlayFormulaText.Resolve(alpha, source, double.NaN);
      if (!double.IsNaN(percent))
        result.a = Mathf.Clamp01((float)percent / 100f);
    }
    return result;
  }

  /// <summary>
  /// The color with its opacity formula applied; while one of
  /// <paramref name="cases"/> holds, the color it gives instead, with the
  /// same opacity (<paramref name="cased"/>), so a gradient doesn't show.
  /// </summary>
  public static Color Resolve(
    OverlayColorSettings color,
    Color highlight,
    OverlayVariable alpha,
    IOverlayNumberSource source,
    OverlayVariable cases,
    out bool cased
  )
  {
    Color result = Resolve(color, highlight, alpha, source);
    OverlayRgba given = default;
    cased = cases != null && OverlayVariableEvaluator.TryRgba(cases, source, Rgba(highlight), out given);
    if (!cased)
      return result;
    return new Color(given.R, given.G, given.B, result.a);
  }

  /// <summary>A color as the overlay's functions work with it.</summary>
  public static OverlayRgba Rgba(Color color) => new(color.r, color.g, color.b, 1);

  /// <summary>The color a color piece gives: one picked by hand, or the highlight color.</summary>
  public static Color Given(OverlayPiece color, Color highlight) =>
    color.Kind == OverlayPieceKind.Color ? ParseHex(color.Text) : highlight;

  /// <summary>A color's variable when it is more than a plain color (a condition), parsed once; null otherwise.</summary>
  public static OverlayVariable Cases(OverlayColorSettings color) => OverlayFormulaText.Compile(color?.Formula);

  public static Color ParseHex(string hex)
  {
    if (!string.IsNullOrEmpty(hex))
    {
      string value = hex[0] == '#' ? hex : "#" + hex;
      if (value.Length == 7 && ColorUtility.TryParseHtmlString(value, out Color color))
        return color;
    }
    return Color.white;
  }

  internal static void AppendValue(StringBuilder output, OverlayValueId id, OverlayValues values, bool samples)
  {
    if (values != null && values.TryGet(id, out StringBuilder live) && live.Length > 0)
      output.Append(live);
    else if (samples)
      OverlayValues.AppendSample(output, id);
  }

  /// <summary>
  /// Opens a run's font tag (none for the default font), its color and, unless
  /// it is the base size, its size in reference pixels.
  /// </summary>
  internal static void OpenStyle(StringBuilder output, Color color, float size, string fontTag = null)
  {
    if (fontTag != null)
      output.Append(fontTag);
    OpenColor(output, color);
    if (HasSize(size))
      output.Append("<size=").AppendRounded(size, 2).Append('>');
  }

  internal static void CloseStyle(StringBuilder output, float size, string fontTag = null)
  {
    if (HasSize(size))
      output.Append("</size>");
    output.Append("</color>");
    if (fontTag != null)
      output.Append(OverlayFonts.CloseTag);
  }

  private static bool HasSize(float size) =>
    size > 0 && Mathf.Abs(size - Domain.Overlay.Defaults.OverlayElementDefaults.TextSize) > .005f;

  internal static void OpenColor(StringBuilder output, Color resolved)
  {
    output.Append("<color=#").AppendHexRgb(resolved);
    int alpha = Mathf.Clamp(Mathf.RoundToInt(resolved.a * 255), 0, 255);
    const string digits = "0123456789ABCDEF";
    output.Append(digits[alpha >> 4]).Append(digits[alpha & 15]).Append('>');
  }

  // A lone '<' inside noparse cannot open a tag, so typed text never turns into markup.
  internal static void AppendLiteral(StringBuilder output, string text)
  {
    if (string.IsNullOrEmpty(text))
      return;
    foreach (char c in text)
      if (c == '<')
        output.Append("<noparse><</noparse>");
      else
        output.Append(c);
  }
}
