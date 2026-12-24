using System;
using System.Text;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Gradient;
using Element.Domain.Overlay.Values;

namespace Element.Domain.Overlay.Variables;

/// <summary>
/// Works a variable out. Runs each time a value a field reads changes, so
/// nothing here allocates. Numbers join by ^ first, then × ÷, then + −. A
/// function works its slots out and gives one new value; a condition, steps
/// and pick give one of their answers, the otherwise or the first while a
/// value they read has no data yet.
/// </summary>
internal static class OverlayVariableEvaluator
{
  // Functions and groups hold variables of their own; this many deep is enough.
  private const int MaxDepth = 16;

  // Words worked out to shorten, repeat or compare them, one pair per depth.
  [ThreadStatic]
  private static StringBuilder[] _words;

  /// <summary>
  /// The number a variable gives. <paramref name="isTime"/> is true when the
  /// result is a time (a time not divided by another time). False when a
  /// value has no data, a piece isn't a number, pieces sit side by side, or
  /// the result isn't finite.
  /// </summary>
  public static bool TryNumber(
    OverlayVariable variable,
    IOverlayNumberSource source,
    out double result,
    out bool isTime
  ) => TryNumber(variable, source, 0, out result, out isTime);

  /// <summary>The color piece a variable gives: one picked by hand, or a color value such as the highlight color; false for a color a function works out.</summary>
  public static bool TryColor(OverlayVariable variable, IOverlayNumberSource source, out OverlayPiece color) =>
    TrySingle(variable, source, 0, OverlayValueType.Color, out color);

  /// <summary>
  /// The color a variable gives, worked out: one picked by hand, the
  /// highlight color (<paramref name="highlight"/>), or what a function
  /// mixes or adjusts. Opaque unless a function's colors aren't.
  /// </summary>
  public static bool TryRgba(
    OverlayVariable variable,
    IOverlayNumberSource source,
    OverlayRgba highlight,
    out OverlayRgba color
  ) => TryRgba(variable, source, highlight, 0, out color);

  /// <summary>
  /// What fills a shape as the variable gives it: a color piece, a color
  /// value such as the highlight color, or an image piece; false for a color a function works out.
  /// </summary>
  public static bool TryPaint(OverlayVariable variable, IOverlayNumberSource source, out OverlayPiece paint) =>
    TrySingle(variable, source, 0, OverlayValueType.Paint, out paint);

  /// <summary>
  /// What fills a shape, worked out: an image by its file name
  /// (<paramref name="image"/>), or else a color (<paramref name="color"/>,
  /// <paramref name="image"/> null).
  /// </summary>
  public static bool TryPaint(
    OverlayVariable variable,
    IOverlayNumberSource source,
    OverlayRgba highlight,
    out OverlayRgba color,
    out string image
  )
  {
    image = null;
    color = default;
    if (TrySingle(variable, source, 0, OverlayValueType.Image, out OverlayPiece picture))
    {
      image = picture.Text;
      return true;
    }
    return TryRgba(variable, source, highlight, 0, out color);
  }

  /// <summary>True or false, as the variable gives it.</summary>
  public static bool TryBool(OverlayVariable variable, IOverlayNumberSource source, out bool value) =>
    TryBool(variable, source, 0, out value);

  /// <summary>The point a variable gives: one picked, or what a function gives.</summary>
  public static bool TryPoint(OverlayVariable variable, IOverlayNumberSource source, out OverlayGrowth point)
  {
    point = OverlayGrowth.Auto;
    if (!TrySingle(variable, source, 0, OverlayValueType.Point, out OverlayPiece piece))
      return false;
    point = piece.Point;
    return true;
  }

  /// <summary>The font a variable gives, by its key: one picked, or what a function gives.</summary>
  public static bool TryFont(OverlayVariable variable, IOverlayNumberSource source, out string font)
  {
    font = null;
    if (!TrySingle(variable, source, 0, OverlayValueType.Font, out OverlayPiece piece))
      return false;
    font = piece.Text;
    return true;
  }

  /// <summary>
  /// Appends the words a variable of words gives: words typed, a value's
  /// words, or what a function writes. False when a value it needs has
  /// nothing yet; what was appended then is taken back.
  /// </summary>
  public static bool TryAppendText(StringBuilder output, OverlayVariable variable, IOverlayNumberSource source)
  {
    int length = output.Length;
    if (AppendText(output, variable, source, 0))
      return true;
    output.Length = length;
    return false;
  }

  /// <summary>
  /// The answer a condition, steps or pick gives now: a condition's then
  /// while true, its otherwise while false or while what it tests has no
  /// data; the answer of the step the value is in; the answer picked by
  /// number. Null for any other piece.
  /// </summary>
  public static OverlayVariable Chosen(OverlayPiece function, IOverlayNumberSource source) =>
    Chosen(function, source, 0);

  /// <summary>
  /// Whether <paramref name="value"/> compares with <paramref name="than"/>
  /// by <paramref name="compare"/>: numbers the same to six decimals are the
  /// same, so 0.1 + 0.2 = 0.3.
  /// </summary>
  public static bool Holds(char compare, double value, double than)
  {
    bool same = Same(value, than);
    double difference = value - than;
    return compare switch
    {
      '<' => !same && difference < 0,
      '≤' => same || difference < 0,
      '=' => same,
      '≠' => !same,
      '≥' => same || difference > 0,
      '>' => !same && difference > 0,
      _ => false,
    };
  }

  /// <summary>The number from <paramref name="start"/> to <paramref name="end"/>: one piece, or numbers joined by operators.</summary>
  public static bool TryRange(
    OverlayVariable variable,
    int start,
    int end,
    IOverlayNumberSource source,
    out double result,
    out bool isTime
  ) => Calculate(variable, start, end, source, 0, out result, out isTime);

  /// <summary>
  /// The number digits start from: what their value's slot gives, every value
  /// in it at all its decimals rather than the ones the overlay shows.
  /// </summary>
  public static bool TryFinest(OverlayVariable variable, IOverlayNumberSource source, out double result) =>
    TryNumber(variable, source, 0, out result, out _, finest: true);

  /// <summary>
  /// The decimals digits keeps (<paramref name="decimals"/>): written in a
  /// text, its result shows exactly that many, zeros kept.
  /// False for any other piece, or while its decimals can't be worked out.
  /// </summary>
  public static bool TryFixedDecimals(OverlayPiece piece, IOverlayNumberSource source, out int decimals)
  {
    decimals = 0;
    if (!IsRounding(piece) || piece.Slots.Length < 2)
      return false;
    if (!TryNumber(piece.Slots[1], source, 1, out double digits, out _))
      return false;
    decimals = (int)Math.Max(0, Math.Min(OverlayFunctions.MostDecimals, Math.Floor(digits + 1e-9)));
    return true;
  }

  /// <summary>
  /// How digits writes its number in a text: so many decimals (zeros kept),
  /// padded with zeros to <paramref name="whole"/> whole digits, with
  /// <paramref name="commas"/> between thousands or not. False for any other
  /// piece, or while its decimals can't be worked out.
  /// </summary>
  public static bool TryDigitsWriting(
    OverlayPiece piece,
    IOverlayNumberSource source,
    out int decimals,
    out int whole,
    out bool commas
  )
  {
    whole = 0;
    commas = false;
    if (!TryFixedDecimals(piece, source, out decimals))
      return false;
    if (
      piece.Slots.Length > OverlayFunctions.DigitsWhole
      && TryNumber(piece.Slots[OverlayFunctions.DigitsWhole], source, 1, out double digits, out _)
    )
      whole = (int)Math.Max(0, Math.Min(OverlayFunctions.MostWholeDigits, Math.Floor(digits + 1e-9)));
    if (piece.Slots.Length > OverlayFunctions.DigitsCommas)
      commas = TryBool(piece.Slots[OverlayFunctions.DigitsCommas], source, 1, out bool on) && on;
    return true;
  }

  private static bool Same(double value, double than) =>
    Math.Abs(value - than) <= 5e-7 * Math.Max(1, Math.Max(Math.Abs(value), Math.Abs(than)));

  private static bool IsRounding(OverlayPiece piece) =>
    OverlayFunctions.Is(piece, OverlayFunctions.Round)
    || OverlayFunctions.Is(piece, OverlayFunctions.Floor)
    || OverlayFunctions.Is(piece, OverlayFunctions.Ceil);

  // ---- Numbers ----

  // <paramref name="finest"/>: for digits, a value is read at every decimal it has; cut to what the overlay shows
  // first, progress would reach them whole and only ever read 36.00. What a condition compares stays as shown.
  private static bool TryNumber(
    OverlayVariable variable,
    IOverlayNumberSource source,
    int depth,
    out double result,
    out bool isTime,
    bool finest = false
  )
  {
    result = 0;
    isTime = false;
    if (variable == null || variable.Count == 0 || depth > MaxDepth)
      return false;
    // Pieces side by side give no one number.
    if (variable.SegmentEnd(0) != variable.Count)
      return false;
    return Calculate(variable, 0, variable.Count, source, depth, out result, out isTime, finest);
  }

  private static bool Calculate(
    OverlayVariable variable,
    int start,
    int end,
    IOverlayNumberSource source,
    int depth,
    out double result,
    out bool isTime,
    bool finest = false
  )
  {
    result = 0;
    isTime = false;
    if (end <= start)
      return false;
    double total = 0;
    double term = 0;
    int termTime = 0;
    bool hasTerm = false;
    bool anyTime = false;
    char addOperator = '+';
    char multiplyOperator = '\0';
    int i = start;
    while (i < end)
    {
      OverlayPiece piece = variable[i];
      if (piece.Kind == OverlayPieceKind.Operator)
      {
        i++;
        if (piece.Op is '*' or '/' or '%')
        {
          if (hasTerm)
            multiplyOperator = piece.Op;
          continue;
        }
        if (piece.Op == '^')
          continue;
        if (hasTerm)
          Close();
        addOperator = piece.Op;
        multiplyOperator = '\0';
        continue;
      }
      // A lone "-" still being typed counts as nothing yet.
      if (piece.Kind == OverlayPieceKind.Number && !piece.HasNumber)
      {
        i++;
        continue;
      }
      if (!Power(variable, ref i, end, source, depth, finest, out double operand, out bool time))
        return false;
      if (!hasTerm || multiplyOperator == '\0')
      {
        if (hasTerm)
          Close();
        term = operand;
        termTime = time ? 1 : 0;
        hasTerm = true;
      }
      else if (multiplyOperator == '*')
      {
        term *= operand;
        termTime += time ? 1 : 0;
      }
      else if (multiplyOperator == '%')
      {
        if (operand == 0)
          return false;
        term = Remainder(term, operand);
      }
      else
      {
        term /= operand;
        termTime -= time ? 1 : 0;
      }
      multiplyOperator = '\0';
    }
    if (hasTerm)
      Close();
    result = total;
    isTime = anyTime;
    return !double.IsNaN(result) && !double.IsInfinity(result);

    void Close()
    {
      total = addOperator == '-' ? total - term : total + term;
      if (termTime == 1)
        anyTime = true;
      hasTerm = false;
    }
  }

  // Keep the floor-based behavior of saved mod() expressions, including negative operands.
  private static double Remainder(double x, double n)
  {
    double value = x - n * Math.Floor(x / n + 1e-12);
    return Same(value, n) || Same(value, 0) ? 0 : value;
  }

  // An operand and the powers after it, from the right: 2 ^ 3 ^ 2 is 2 ^ 9. A power is never a time.
  private static bool Power(
    OverlayVariable variable,
    ref int i,
    int end,
    IOverlayNumberSource source,
    int depth,
    bool finest,
    out double number,
    out bool time
  )
  {
    if (!Operand(variable[i], source, depth, finest, out number, out time))
      return false;
    i++;
    if (i + 1 >= end || variable[i].Kind != OverlayPieceKind.Operator || variable[i].Op != '^')
      return true;
    i++;
    // A lone "-" still being typed leaves the power for later.
    if (variable[i].Kind == OverlayPieceKind.Number && !variable[i].HasNumber)
    {
      i++;
      return true;
    }
    if (!Power(variable, ref i, end, source, depth, finest, out double exponent, out _))
      return false;
    number = Math.Pow(number, exponent);
    time = false;
    return true;
  }

  private static bool Operand(
    OverlayPiece piece,
    IOverlayNumberSource source,
    int depth,
    bool finest,
    out double number,
    out bool time
  )
  {
    number = 0;
    time = false;
    switch (piece.Kind)
    {
      case OverlayPieceKind.Number:
        number = piece.NumberValue;
        return true;
      case OverlayPieceKind.Time:
        time = true;
        return OverlayTimes.TryParse(piece.Text, out number);
      case OverlayPieceKind.Value:
        OverlayValueDefinition value = OverlayValueCatalog.Get(piece.Value);
        if (!value.IsNumeric || source == null || !source.TryGetNumber(piece.Value, out number))
          return false;
        // A value with decimals is compared and calculated at as many as this place reads, cut the game's way.
        if (value.HasDigits)
          number = OverlayValueNumbers.Cut(number, OverlayValueNumbers.DigitsOf(piece, value, finest), value.Rounding);
        time = value.Kind == OverlayValueKind.Time;
        return true;
      case OverlayPieceKind.Function:
        return FunctionNumber(piece, source, depth, finest, out number, out time);
      case OverlayPieceKind.Group:
        return TryNumber(piece.Slots[0], source, depth + 1, out number, out time, finest);
      default:
        return false;
    }
  }

  // What a function gives as a number: its own working out, or the answer it chooses.
  private static bool FunctionNumber(
    OverlayPiece piece,
    IOverlayNumberSource source,
    int depth,
    bool finest,
    out double number,
    out bool time
  )
  {
    number = 0;
    time = false;
    OverlayFunction function = OverlayFunctions.Of(piece);
    if (function == null || depth > MaxDepth)
      return false;
    if (function.FollowsPlace)
    {
      // What its input was is kept as it showed: it has no finer decimals to give.
      finest &= function.Key != OverlayFunctions.Previous;
      return TryNumber(Chosen(piece, source, depth), source, depth + 1, out number, out time, finest);
    }
    OverlayVariable[] slots = piece.Slots;
    switch (function.Key)
    {
      case OverlayFunctions.Map:
      {
        if (
          !Number(slots, 0, out double x, out _)
          || !Number(slots, 1, out double a, out _)
          || !Number(slots, 2, out double b, out _)
          || !Number(slots, 3, out double c, out time)
          || !Number(slots, 4, out double d, out _)
        )
          return false;
        double t = Same(a, b) ? 0 : Clamp((x - a) / (b - a), 0, 1);
        number = c + (d - c) * t;
        return true;
      }
      case OverlayFunctions.Round:
      case OverlayFunctions.Floor:
      case OverlayFunctions.Ceil:
      {
        // Digits choose the decimals, so their value comes with all of its own.
        finest = true;
        if (!Number(slots, 0, out double x, out time) || !TryFixedDecimals(piece, source, out int decimals))
          return false;
        double scale = Math.Pow(10, decimals),
          scaled = x * scale,
          nudge = 1e-9 * Math.Max(1, Math.Abs(scaled));
        scaled =
          function.Key == OverlayFunctions.Floor ? Math.Floor(scaled + nudge)
          : function.Key == OverlayFunctions.Ceil ? Math.Ceiling(scaled - nudge)
          : Math.Round(scaled, MidpointRounding.AwayFromZero);
        number = scaled / scale;
        return true;
      }
      case OverlayFunctions.Count when slots.Length == 1:
      {
        if (!TryList(slots[0], source, depth + 1, Scratch(depth, 0), out OverlayDatum counted))
          return false;
        number = counted.Count;
        return true;
      }
      case OverlayFunctions.Mod:
      {
        if (!Number(slots, 0, out double x, out time) || !Number(slots, 1, out double n, out _) || n == 0)
          return false;
        number = Remainder(x, n);
        return true;
      }
      default:
        return false;
    }

    bool Number(OverlayVariable[] all, int index, out double value, out bool isTime)
    {
      value = 0;
      isTime = false;
      return index < all.Length && TryNumber(all[index], source, depth + 1, out value, out isTime, finest);
    }
  }

  private static double Clamp(double value, double low, double high) =>
    value < low ? low
    : value > high ? high
    : value;

  // ---- The answer a function chooses ----

  private static OverlayVariable Chosen(OverlayPiece function, IOverlayNumberSource source, int depth)
  {
    OverlayVariable[] slots = function?.Slots;
    if (slots == null || depth > MaxDepth || function.Kind != OverlayPieceKind.Function)
      return null;
    switch (function.Text)
    {
      // Without a source that watches it, it is what its input is now.
      case OverlayFunctions.Previous when slots.Length == 1:
        return source is IOverlayChangeSource changes ? changes.Previous(function) : slots[0];
      case OverlayFunctions.If when slots.Length == 5:
        return Compare(slots, source, depth, out bool holds) && holds
          ? slots[OverlayFunctions.Then]
          : slots[OverlayFunctions.Otherwise];
      case OverlayFunctions.Steps when slots.Length >= 2:
      {
        // The answer after the last bound the value has reached; the first answer below every bound.
        if (!TryNumber(slots[0], source, depth + 1, out double value, out _))
          return slots[1];
        OverlayVariable chosen = slots[1];
        for (int bound = 2; bound + 1 < slots.Length; bound += 2)
          if (TryNumber(slots[bound], source, depth + 1, out double at, out _) && (value > at || Same(value, at)))
            chosen = slots[bound + 1];
        return chosen;
      }
      default:
        return null;
    }
  }

  // ---- One piece of a type ----

  // One piece that is of type <paramref name="type"/>, through the answers functions choose and groups.
  private static bool TrySingle(
    OverlayVariable variable,
    IOverlayNumberSource source,
    int depth,
    OverlayValueType type,
    out OverlayPiece piece
  )
  {
    piece = null;
    if (variable == null || variable.Count != 1 || depth > MaxDepth)
      return false;
    OverlayPiece only = variable[0];
    switch (only.Kind)
    {
      case OverlayPieceKind.Color when type == OverlayValueType.Color || type == OverlayValueType.Paint:
      case OverlayPieceKind.Image
        when (type == OverlayValueType.Paint || type == OverlayValueType.Image) && only.Text.Length > 0:
      case OverlayPieceKind.Bool when type == OverlayValueType.Bool:
      case OverlayPieceKind.Compare when type == OverlayValueType.Compare:
      case OverlayPieceKind.Point when type == OverlayValueType.Point:
      case OverlayPieceKind.Font when type == OverlayValueType.Font:
      case OverlayPieceKind.Key when type == OverlayValueType.Key && only.Text.Length > 0:
        piece = only;
        return true;
      case OverlayPieceKind.Value
        when (type == OverlayValueType.Color || type == OverlayValueType.Paint)
          && OverlayValueCatalog.Get(only.Value).IsColor
          && !OverlayValueCatalog.Get(only.Value).IsStorage:
        piece = only;
        return true;
      case OverlayPieceKind.Value
        when Kept(only.Value, source, out OverlayDatum kept) && OverlayVariableTypes.Fits(type, kept.Type):
        piece = kept.Piece;
        return piece != null;
      case OverlayPieceKind.Function:
        OverlayVariable chosen = Chosen(only, source, depth);
        return chosen != null && TrySingle(chosen, source, depth + 1, type, out piece);
      case OverlayPieceKind.Group:
        return TrySingle(only.Slots[0], source, depth + 1, type, out piece);
      default:
        return false;
    }
  }

  // ---- Colors ----

  private static bool TryRgba(
    OverlayVariable variable,
    IOverlayNumberSource source,
    OverlayRgba highlight,
    int depth,
    out OverlayRgba color
  )
  {
    color = default;
    if (variable == null || variable.Count != 1 || depth > MaxDepth)
      return false;
    OverlayPiece only = variable[0];
    switch (only.Kind)
    {
      case OverlayPieceKind.Color:
        return OverlayColorMath.TryHex(only.Text, out color);
      case OverlayPieceKind.Value when OverlayValueCatalog.Get(only.Value).IsStorage:
        if (!Kept(only.Value, source, out OverlayDatum kept) || kept.Type != OverlayValueType.Color)
          return false;
        color = kept.Rgba;
        return true;
      case OverlayPieceKind.Value when OverlayValueCatalog.Get(only.Value).IsColor:
        color = highlight.WithAlpha(1);
        return true;
      case OverlayPieceKind.Group:
        return TryRgba(only.Slots[0], source, highlight, depth + 1, out color);
      case OverlayPieceKind.Function:
        return FunctionRgba(only, source, highlight, depth, out color);
      default:
        return false;
    }
  }

  private static bool FunctionRgba(
    OverlayPiece piece,
    IOverlayNumberSource source,
    OverlayRgba highlight,
    int depth,
    out OverlayRgba color
  )
  {
    color = default;
    OverlayFunction function = OverlayFunctions.Of(piece);
    if (function == null)
      return false;
    if (function.FollowsPlace)
      return TryRgba(Chosen(piece, source, depth), source, highlight, depth + 1, out color);
    OverlayVariable[] slots = piece.Slots;
    switch (function.Key)
    {
      case OverlayFunctions.Mix when slots.Length >= 3:
      {
        // The colors stand evenly from 0 to 100; the amount picks the place between two of them.
        if (!TryNumber(slots[0], source, depth + 1, out double amount, out _))
          return false;
        int colors = slots.Length - 1;
        double at = Clamp(amount, 0, 100) / 100 * (colors - 1);
        int from = (int)Math.Min(colors - 2, Math.Floor(at));
        if (
          !TryRgba(slots[1 + from], source, highlight, depth + 1, out OverlayRgba a)
          || !TryRgba(slots[2 + from], source, highlight, depth + 1, out OverlayRgba b)
        )
          return false;
        color = OverlayOklab.Mix(a, b, (float)(at - from));
        return true;
      }
      case OverlayFunctions.Tone when slots.Length == 4:
      {
        if (
          !TryRgba(slots[0], source, highlight, depth + 1, out OverlayRgba basis)
          || !TryNumber(slots[1], source, depth + 1, out double turn, out _)
          || !TryNumber(slots[2], source, depth + 1, out double saturation, out _)
          || !TryNumber(slots[3], source, depth + 1, out double brightness, out _)
        )
          return false;
        color = OverlayColorMath.Tone(basis, turn, saturation, brightness);
        return true;
      }
      default:
        return false;
    }
  }

  // ---- True or false ----

  private static bool TryBool(OverlayVariable variable, IOverlayNumberSource source, int depth, out bool value)
  {
    value = false;
    if (variable == null || variable.Count != 1 || depth > MaxDepth)
      return false;
    OverlayPiece only = variable[0];
    switch (only.Kind)
    {
      case OverlayPieceKind.Bool:
        value = only.Bool;
        return true;
      case OverlayPieceKind.Value when OverlayValueCatalog.Get(only.Value).Kind == OverlayValueKind.Bool:
        if (source == null || !source.TryGetNumber(only.Value, out double number))
          return false;
        value = number != 0;
        return true;
      case OverlayPieceKind.Group:
        return TryBool(only.Slots[0], source, depth + 1, out value);
      case OverlayPieceKind.Function:
        return FunctionBool(only, source, depth, out value);
      default:
        return false;
    }
  }

  private static bool FunctionBool(OverlayPiece piece, IOverlayNumberSource source, int depth, out bool value)
  {
    value = false;
    OverlayFunction function = OverlayFunctions.Of(piece);
    if (function == null)
      return false;
    if (function.FollowsPlace)
      return TryBool(Chosen(piece, source, depth), source, depth + 1, out value);
    OverlayVariable[] slots = piece.Slots;
    switch (function.Key)
    {
      // A comparison whose values have no data yet doesn't hold; a list is still worked out.
      case OverlayFunctions.All:
        value = slots.Length > 0;
        foreach (OverlayVariable row in slots)
          if (!TryBool(row, source, depth + 1, out bool holds) || !holds)
            value = false;
        return true;
      case OverlayFunctions.Any:
        foreach (OverlayVariable row in slots)
          if (TryBool(row, source, depth + 1, out bool holds) && holds)
            value = true;
        return true;
      case OverlayFunctions.Comparison when slots.Length == 3:
        return Compare(slots, source, depth, out value);
      case OverlayFunctions.Has when slots.Length == 2:
      {
        OverlayDatum item = Scratch(depth, 1);
        if (
          !TryList(slots[0], source, depth + 1, Scratch(depth, 0), out OverlayDatum list)
          || !TryDatum(slots[1], source, depth + 1, item)
        )
          return false;
        value = list.Holds(item);
        return true;
      }
      case OverlayFunctions.Changed:
        value = source is IOverlayChangeSource changes && changes.JustChanged(piece);
        return true;
      default:
        return false;
    }
  }

  // What is compared decides how: numbers by size, words without minding case or spaces at the ends, the rest by being the same.
  private static bool Compare(OverlayVariable[] slots, IOverlayNumberSource source, int depth, out bool value)
  {
    value = false;
    if (!TrySingle(slots[OverlayFunctions.Sign], source, depth + 1, OverlayValueType.Compare, out OverlayPiece sign))
      return false;
    OverlayVariable left = slots[OverlayFunctions.Left],
      right = slots[OverlayFunctions.Right];
    switch (OverlayVariableTypes.TypeOf(left))
    {
      case OverlayValueType.Number:
      case OverlayValueType.Time:
      {
        if (
          !TryNumber(left, source, depth + 1, out double a, out _)
          || !TryNumber(right, source, depth + 1, out double b, out _)
        )
          return false;
        value = Holds(sign.Op, a, b);
        return true;
      }
      case OverlayValueType.Text:
      {
        StringBuilder a = Words(depth, 0),
          b = Words(depth, 1);
        if (!AppendText(a.Clear(), left, source, depth + 1) || !AppendText(b.Clear(), right, source, depth + 1))
          return false;
        bool same = SameWords(a, b);
        value = sign.Op switch
        {
          '=' => same,
          '≠' => !same,
          '~' => Contains(a, b),
          _ => false,
        };
        return true;
      }
      case OverlayValueType.Color:
      {
        OverlayRgba highlight = source is IOverlayTextSource words ? words.Highlight : new OverlayRgba(1, 1, 1, 1);
        if (
          !TryRgba(left, source, highlight, depth + 1, out OverlayRgba a)
          || !TryRgba(right, source, highlight, depth + 1, out OverlayRgba b)
        )
          return false;
        return Equal(sign.Op, OverlayColorMath.Same(a, b), out value);
      }
      case OverlayValueType.Bool:
      {
        if (!TryBool(left, source, depth + 1, out bool a) || !TryBool(right, source, depth + 1, out bool b))
          return false;
        return Equal(sign.Op, a == b, out value);
      }
      case OverlayValueType.Key:
      case OverlayValueType.List:
      {
        OverlayDatum a = Scratch(depth, 0),
          b = Scratch(depth, 1);
        if (!TryDatum(left, source, depth + 1, a) || !TryDatum(right, source, depth + 1, b))
          return false;
        return Equal(sign.Op, a.SameAs(b, true), out value);
      }
      case OverlayValueType.Image:
      case OverlayValueType.Point:
      case OverlayValueType.Font:
      {
        OverlayValueType type = OverlayVariableTypes.TypeOf(left);
        if (
          !TrySingle(left, source, depth + 1, type, out OverlayPiece a)
          || !TrySingle(right, source, depth + 1, type, out OverlayPiece b)
        )
          return false;
        bool same =
          type == OverlayValueType.Point
            ? a.Point == b.Point
            : string.Equals(a.Text, b.Text, StringComparison.OrdinalIgnoreCase);
        return Equal(sign.Op, same, out value);
      }
      default:
        return false;
    }
  }

  private static bool Equal(char sign, bool same, out bool value)
  {
    value = sign == '=' ? same : sign == '≠' && !same;
    return sign == '=' || sign == '≠';
  }

  // ---- Kept values, lists ----

  /// <summary>
  /// Works a variable out whole into <paramref name="into"/>, whatever its
  /// type: a number, a time, words, true or false, a color, an image, a
  /// font, a point, a key or a list. False while something it reads has no
  /// data, or for pieces side by side.
  /// </summary>
  public static bool TryDatum(OverlayVariable variable, IOverlayNumberSource source, OverlayDatum into) =>
    TryDatum(variable, source, 0, into);

  // What value <paramref name="id"/> holds when it can't be a number or words: a list, a key, a storage's color.
  private static bool Kept(OverlayValueId id, IOverlayNumberSource source, out OverlayDatum datum)
  {
    datum = null;
    OverlayValueKind kind = OverlayValueCatalog.Get(id).Kind;
    if (kind is OverlayValueKind.Number or OverlayValueKind.Time or OverlayValueKind.Text)
      return false;
    return source is IOverlayDatumSource kept && kept.TryGetDatum(id, out datum) && datum != null && datum.Has;
  }

  private static bool TryDatum(OverlayVariable variable, IOverlayNumberSource source, int depth, OverlayDatum into)
  {
    into.Clear();
    if (variable == null || variable.IsEmpty || depth > MaxDepth || variable.SegmentEnd(0) != variable.Count)
      return false;
    OverlayValueType type = OverlayVariableTypes.TypeOf(variable);
    if (type == OverlayValueType.Any && variable.Count == 1)
    {
      // A storage or a function giving whatever its place takes: what it holds now says.
      OverlayPiece only = variable[0];
      if (only.Kind == OverlayPieceKind.Value && Kept(only.Value, source, out OverlayDatum held))
      {
        into.CopyFrom(held);
        return true;
      }
      if (only.Kind == OverlayPieceKind.Function && OverlayFunctions.Of(only)?.FollowsPlace == true)
        return TryDatum(Chosen(only, source, depth), source, depth + 1, into);
    }
    switch (type)
    {
      case OverlayValueType.Number:
      case OverlayValueType.Time:
        if (!TryNumber(variable, source, depth, out double number, out bool time))
          return false;
        into.SetNumber(number, time || type == OverlayValueType.Time);
        return true;
      case OverlayValueType.Text:
      {
        StringBuilder words = Words(depth, 1);
        if (!AppendText(words.Clear(), variable, source, depth, out string literal))
          return false;
        if (literal != null)
          into.SetWords(OverlayValueType.Text, literal);
        else
          into.SetWords(OverlayValueType.Text, words);
        return true;
      }
      case OverlayValueType.Bool:
        if (!TryBool(variable, source, depth, out bool yes))
          return false;
        into.SetBool(yes);
        return true;
      case OverlayValueType.Color:
      {
        OverlayRgba highlight = source is IOverlayTextSource words ? words.Highlight : new OverlayRgba(1, 1, 1, 1);
        if (!TryRgba(variable, source, highlight, depth, out OverlayRgba color))
          return false;
        into.SetColor(color);
        return true;
      }
      case OverlayValueType.Point:
        if (!TrySingle(variable, source, depth, type, out OverlayPiece point))
          return false;
        into.SetPoint(point.Point);
        return true;
      case OverlayValueType.Image:
      case OverlayValueType.Font:
      case OverlayValueType.Key:
        if (!TrySingle(variable, source, depth, type, out OverlayPiece named))
          return false;
        into.SetWords(type, named.Text);
        return true;
      case OverlayValueType.List:
        if (!TryList(variable, source, depth, into, out OverlayDatum list))
          return false;
        if (!ReferenceEquals(list, into))
          into.CopyFrom(list);
        return true;
      default:
        // Something whose type shows only when worked out: a number first, then words.
        if (TryNumber(variable, source, depth, out double any, out bool anyTime))
        {
          into.SetNumber(any, anyTime);
          return true;
        }
        StringBuilder anyWords = Words(depth, 1);
        if (!AppendText(anyWords.Clear(), variable, source, depth))
          return false;
        into.SetWords(OverlayValueType.Text, anyWords);
        return true;
    }
  }

  /// <summary>
  /// The list a variable gives: a list typed out (its items worked out into
  /// <paramref name="scratch"/>), the keys held down or a storage holding a
  /// list (read where they are kept), or the answer a function chooses.
  /// </summary>
  private static bool TryList(
    OverlayVariable variable,
    IOverlayNumberSource source,
    int depth,
    OverlayDatum scratch,
    out OverlayDatum list
  )
  {
    list = null;
    if (variable == null || variable.Count != 1 || depth > MaxDepth)
      return false;
    OverlayPiece only = variable[0];
    switch (only.Kind)
    {
      case OverlayPieceKind.Value:
        if (!Kept(only.Value, source, out OverlayDatum kept) || kept.Type != OverlayValueType.List)
          return false;
        list = kept;
        return true;
      case OverlayPieceKind.Function when OverlayFunctions.Is(only, OverlayFunctions.Items):
        scratch.SetList();
        foreach (OverlayVariable slot in only.Slots)
        {
          OverlayDatum item = scratch.AddItem();
          // An item with nothing yet stays in its place, holding nothing.
          TryDatum(slot, source, depth + 1, item);
        }
        list = scratch;
        return true;
      case OverlayPieceKind.Function:
        OverlayVariable chosen = Chosen(only, source, depth);
        return chosen != null && TryList(chosen, source, depth + 1, scratch, out list);
      case OverlayPieceKind.Group:
        return TryList(only.Slots[0], source, depth + 1, scratch, out list);
      default:
        return false;
    }
  }

  // Values worked out whole to compare or look up, two kept for each depth, so nothing allocates.
  [ThreadStatic]
  private static OverlayDatum[] _scratch;

  private static OverlayDatum Scratch(int depth, int which)
  {
    _scratch ??= new OverlayDatum[(MaxDepth + 2) * 2];
    int index = Math.Min(depth, MaxDepth + 1) * 2 + which;
    return _scratch[index] ??= new OverlayDatum();
  }

  // ---- Words ----

  private static StringBuilder Words(int depth, int which)
  {
    _words ??= new StringBuilder[(MaxDepth + 2) * 2];
    int index = Math.Min(depth, MaxDepth + 1) * 2 + which;
    return _words[index] ??= new StringBuilder(64);
  }

  private static bool AppendText(
    StringBuilder output,
    OverlayVariable variable,
    IOverlayNumberSource source,
    int depth
  ) => AppendText(output, variable, source, depth, out _);

  // A conditional may choose a literal. Carry it through to the saved value so
  // the same labels can alternate every frame without copying their strings.
  private static bool AppendText(
    StringBuilder output,
    OverlayVariable variable,
    IOverlayNumberSource source,
    int depth,
    out string literal
  )
  {
    literal = null;
    if (variable == null || variable.Count != 1 || depth > MaxDepth)
      return false;
    OverlayPiece only = variable[0];
    switch (only.Kind)
    {
      case OverlayPieceKind.Text:
        literal = only.Text;
        output.Append(only.Text);
        return true;
      case OverlayPieceKind.Value when OverlayValueCatalog.Get(only.Value).Kind == OverlayValueKind.Text:
        return source is IOverlayTextSource words && words.TryAppendText(only.Value, output);
      case OverlayPieceKind.Time:
        output.Append(only.Text);
        return true;
      case OverlayPieceKind.Key when only.Text.Length > 0:
        if (source is IOverlayDatumSource keys)
          keys.AppendKey(only.Text, output);
        else
          output.Append(only.Text);
        return true;
      case OverlayPieceKind.Value
        when Kept(only.Value, source, out OverlayDatum kept) && kept.Type == OverlayValueType.Key:
        ((IOverlayDatumSource)source).AppendKey(kept.Text, output);
        return true;
      case OverlayPieceKind.Group:
        return AppendText(output, only.Slots[0], source, depth + 1, out literal);
      case OverlayPieceKind.Function:
        return FunctionText(output, only, source, depth, out literal);
      default:
        return false;
    }
  }

  private static bool FunctionText(
    StringBuilder output,
    OverlayPiece piece,
    IOverlayNumberSource source,
    int depth,
    out string literal
  )
  {
    literal = null;
    OverlayFunction function = OverlayFunctions.Of(piece);
    if (function == null)
      return false;
    if (function.FollowsPlace)
    {
      OverlayVariable chosen = Chosen(piece, source, depth);
      // An empty answer writes nothing, as it shows nothing.
      return chosen != null && (chosen.IsEmpty || AppendText(output, chosen, source, depth + 1, out literal));
    }
    OverlayVariable[] slots = piece.Slots;
    switch (function.Key)
    {
      // Digits are written their own way: so many decimals, padded with zeros, with commas or not.
      case OverlayFunctions.Round:
      case OverlayFunctions.Floor:
      case OverlayFunctions.Ceil:
      {
        if (
          !FunctionNumber(piece, source, depth + 1, false, out double number, out _)
          || !TryDigitsWriting(piece, source, out int decimals, out int whole, out bool commas)
        )
          return false;
        OverlayNumberWriting.Append(output, number, decimals, true, whole, commas);
        return true;
      }
      case OverlayFunctions.TimeText when slots.Length == 1:
      {
        if (!TryNumber(slots[0], source, depth + 1, out double seconds, out _))
          return false;
        output.AppendClock(seconds);
        return true;
      }
      case OverlayFunctions.Cut when slots.Length == 2:
      {
        StringBuilder words = Words(depth, 0);
        if (!AppendText(words.Clear(), slots[0], source, depth + 1))
          return false;
        if (!TryNumber(slots[1], source, depth + 1, out double longest, out _))
          return false;
        int keep = (int)Math.Max(0, Math.Floor(longest + 1e-9));
        int cut = Cut(words, keep);
        for (int i = 0; i < cut; i++)
          output.Append(words[i]);
        if (cut < words.Length)
          output.Append('…');
        return true;
      }
      default:
        return false;
    }
  }

  // How many chars hold the first <paramref name="letters"/> letters: a letter outside the basic plane is two.
  private static int Cut(StringBuilder words, int letters)
  {
    int at = 0;
    for (int letter = 0; letter < letters && at < words.Length; letter++)
      at += char.IsHighSurrogate(words[at]) && at + 1 < words.Length ? 2 : 1;
    return at;
  }

  // Words the same but for case and spaces at their ends.
  private static bool SameWords(StringBuilder a, StringBuilder b)
  {
    Trim(a, out int aStart, out int aEnd);
    Trim(b, out int bStart, out int bEnd);
    if (aEnd - aStart != bEnd - bStart)
      return false;
    for (int i = 0; i < aEnd - aStart; i++)
      if (char.ToUpperInvariant(a[aStart + i]) != char.ToUpperInvariant(b[bStart + i]))
        return false;
    return true;
  }

  // Whether <paramref name="words"/> holds <paramref name="part"/> anywhere, minding neither case nor the spaces at its ends.
  private static bool Contains(StringBuilder words, StringBuilder part)
  {
    Trim(part, out int start, out int end);
    int length = end - start;
    if (length == 0)
      return true;
    for (int at = 0; at + length <= words.Length; at++)
    {
      int i = 0;
      while (i < length && char.ToUpperInvariant(words[at + i]) == char.ToUpperInvariant(part[start + i]))
        i++;
      if (i == length)
        return true;
    }
    return false;
  }

  private static void Trim(StringBuilder words, out int start, out int end)
  {
    start = 0;
    end = words.Length;
    while (start < end && char.IsWhiteSpace(words[start]))
      start++;
    while (end > start && char.IsWhiteSpace(words[end - 1]))
      end--;
  }
}
