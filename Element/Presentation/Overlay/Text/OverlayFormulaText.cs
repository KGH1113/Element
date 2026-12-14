using System;
using System.Text;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Values;

namespace Element.Presentation.Overlay.Text;

/// <summary>
/// Shows and calculates variables. Pieces side by side show one after the
/// other: one value exactly as the game writes it (or at the decimals chosen
/// for it there, zeros kept), words as typed, anything
/// calculated up to two decimals or as m:ss when the result is a time, a
/// condition as the answer it gives now. Nothing here allocates, so texts
/// updating on every hit stay free of garbage.
/// </summary>
internal static class OverlayFormulaText
{
  // Conditions and groups hold variables of their own; this many deep is enough.
  private const int MaxDepth = 16;

  /// <summary>Appends what a variable shows; nothing for a part whose values have no data yet.</summary>
  public static void Append(StringBuilder output, OverlayVariable formula, OverlayValues values, bool samples) =>
    Append(output, formula, values, samples, 0);

  private static void Append(
    StringBuilder output,
    OverlayVariable variable,
    OverlayValues values,
    bool samples,
    int depth
  )
  {
    if (variable == null || variable.IsEmpty || depth > MaxDepth)
      return;
    IOverlayNumberSource source = samples ? values?.WithSamples : values;
    for (int start = 0; start < variable.Count; )
    {
      int end = variable.SegmentEnd(start);
      if (end - start > 1)
      {
        if (OverlayVariableEvaluator.TryRange(variable, start, end, source, out double result, out bool time))
          AppendResult(output, result, time);
      }
      else
        AppendPiece(output, variable[start], values, samples, source, depth);
      start = end;
    }
  }

  private static void AppendPiece(
    StringBuilder output,
    OverlayPiece piece,
    OverlayValues values,
    bool samples,
    IOverlayNumberSource source,
    int depth
  )
  {
    switch (piece.Kind)
    {
      case OverlayPieceKind.Value:
        OverlayValueDefinition value = OverlayValueCatalog.Get(piece.Value);
        // Read at decimals of its own, it is written at exactly that many, zeros kept, so its width holds.
        if (OverlayValueNumbers.HasOwnDigits(piece, value))
        {
          if (source != null && source.TryGetNumber(piece.Value, out double raw))
          {
            int digits = OverlayValueNumbers.DigitsOf(piece, value);
            output.AppendScaled(OverlayValueNumbers.Scaled(raw, digits, value.Rounding), digits, true);
          }
          break;
        }
        OverlayTextComposer.AppendValue(output, piece.Value, values, samples);
        break;
      case OverlayPieceKind.Number:
        if (piece.HasNumber)
          output.Append(piece.Text);
        break;
      case OverlayPieceKind.Text:
        output.Append(piece.Text);
        break;
      case OverlayPieceKind.Color:
        output.Append(piece.Text);
        break;
      case OverlayPieceKind.Bool:
        output.Append(piece.Bool ? Ui.Theme.UiLocale.L("참", "true") : Ui.Theme.UiLocale.L("거짓", "false"));
        break;
      case OverlayPieceKind.Function:
        AppendFunction(output, piece, values, samples, source, depth);
        break;
      case OverlayPieceKind.Group:
        Append(output, piece.Slots[0], values, samples, depth + 1);
        break;
      case OverlayPieceKind.Time:
        output.Append(piece.Text);
        break;
      case OverlayPieceKind.Key:
        output.Append(OverlayKeyLabels.Label(piece.Text));
        break;
    }
  }

  // A function writes what it gives: the answer it chooses, its words, true or false, or its number
  // (round, floor and ceil at their own decimals, zeros kept, so the text keeps its width).
  private static void AppendFunction(
    StringBuilder output,
    OverlayPiece piece,
    OverlayValues values,
    bool samples,
    IOverlayNumberSource source,
    int depth
  )
  {
    Domain.Overlay.Functions.OverlayFunction function = Domain.Overlay.Functions.OverlayFunctions.Of(piece);
    if (function == null)
      return;
    if (function.FollowsPlace)
    {
      Append(output, OverlayVariableEvaluator.Chosen(piece, source), values, samples, depth + 1);
      return;
    }
    OverlayVariable alone = Alone(piece);
    switch (function.Gives)
    {
      case OverlayValueType.Text:
        OverlayVariableEvaluator.TryAppendText(output, alone, source);
        return;
      case OverlayValueType.Bool:
        if (OverlayVariableEvaluator.TryBool(alone, source, out bool holds))
          output.Append(holds ? Ui.Theme.UiLocale.L("참", "true") : Ui.Theme.UiLocale.L("거짓", "false"));
        return;
      case OverlayValueType.List:
        // Its items one after another, as the keys held down show.
        _list ??= new OverlayDatum();
        if (OverlayVariableEvaluator.TryDatum(alone, source, _list))
          OverlayStorages.Show(output, _list);
        return;
      case OverlayValueType.Number:
        if (!OverlayVariableEvaluator.TryNumber(alone, source, out double number, out bool time))
          return;
        // Digits writes its number its own way: so many decimals, padded, with commas or not.
        if (OverlayVariableEvaluator.TryDigitsWriting(piece, source, out int decimals, out int whole, out bool commas))
        {
          Domain.Overlay.Functions.OverlayNumberWriting.Append(output, number, decimals, true, whole, commas);
          return;
        }
        AppendResult(output, number, time);
        return;
    }
  }

  [ThreadStatic]
  private static OverlayDatum _list;

  // One piece as a variable of its own, to work it out alone; one kept for each depth, so nothing allocates.
  [ThreadStatic]
  private static OverlayVariable[] _alone;

  private static OverlayVariable Alone(OverlayPiece piece)
  {
    _alone ??= new OverlayVariable[1];
    OverlayVariable alone = _alone[0] ??= new OverlayVariable();
    alone.Clear();
    alone.Add(piece);
    return alone;
  }

  public static StringBuilder AppendResult(StringBuilder output, double value, bool time)
  {
    if (!time)
      return output.AppendRounded(value, 2);
    long seconds = (long)Math.Round(value);
    if (seconds < 0)
    {
      output.Append('-');
      seconds = -seconds;
    }
    int whole = (int)Math.Min(int.MaxValue, seconds);
    return output.AppendClock(whole, whole);
  }

  /// <summary>
  /// A number field: its formula's result, or <paramref name="fallback"/> when
  /// it has no formula or a value it needs has no data.
  /// </summary>
  public static double Resolve(OverlayVariable formula, IOverlayNumberSource source, double fallback)
  {
    if (formula == null || formula.IsEmpty || !formula.TryNumber(source, out double result, out _))
      return fallback;
    return result;
  }

  /// <summary>Parsed once when settings change; null when the field has no formula.</summary>
  public static OverlayVariable Compile(string text)
  {
    if (string.IsNullOrEmpty(text))
      return null;
    OverlayVariable formula = OverlayVariable.Parse(text);
    return formula.IsEmpty ? null : formula;
  }
}
