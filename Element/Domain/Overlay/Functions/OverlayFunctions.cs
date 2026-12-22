using System.Collections.Generic;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using static Element.Domain.Overlay.Functions.OverlayFunctionSlot;

namespace Element.Domain.Overlay.Functions;

/// <summary>
/// Every function, in the order the dock lists them. A function is saved by
/// its key with its slots after it: <c>map({combo};0;200;40;300)</c>.
/// </summary>
internal static class OverlayFunctions
{
  /// <summary>A condition compares its first three slots and returns one of the last two.</summary>
  public const int Left = 0,
    Sign = 1,
    Right = 2,
    Then = 3,
    Otherwise = 4;

  public const string If = "if",
    Comparison = "cmp",
    All = "all",
    Any = "any",
    Round = "round",
    Floor = "floor",
    Ceil = "ceil",
    Map = "map",
    Mod = "mod",
    Mix = "mix",
    Tone = "tone",
    Cut = "cut",
    Steps = "steps",
    TimeText = "timetext",
    Has = "has",
    Changed = "changed",
    Previous = "prev",
    Items = "list",
    Count = "count";

  /// <summary>Digits' slots: the number, its decimals, how many whole digits it is padded to, commas or not.</summary>
  public const int DigitsValue = 0,
    DigitsDecimals = 1,
    DigitsWhole = 2,
    DigitsCommas = 3;

  /// <summary>The most decimals digits keeps.</summary>
  public const int MostDecimals = 4;

  /// <summary>The most whole digits a number is padded to.</summary>
  public const int MostWholeDigits = 12;

  // The formula reader also knows operations from older presets. Those have no maker in the dock.
  private static readonly OverlayFunction[] Ordered =
  {
    new(
      If,
      OverlayValueId.MakeCondition,
      OverlayValueType.Any,
      new[]
      {
        new OverlayFunctionSlot("left", OverlaySlotRule.Comparable),
        Typed(OverlayValueType.Compare, "sign"),
        new OverlayFunctionSlot("right", OverlaySlotRule.LikeSlot, like: Left),
        Answer("then"),
        Answer("otherwise"),
      }
    ),
    new(
      Map,
      null,
      OverlayValueType.Number,
      new[] { Number("value"), Number("from"), Number("to"), Number("newFrom"), Number("newTo") }
    ),
    new(
      Mix,
      OverlayValueId.MakeMix,
      OverlayValueType.Color,
      new[] { Number("amount") },
      new[] { Typed(OverlayValueType.Color, "color") },
      2,
      8
    ),
    new(
      Steps,
      null,
      OverlayValueType.Any,
      new[] { Number("value"), Answer("answer") },
      new[] { Number("bound"), Answer("answer") },
      1,
      15
    ),
    Digits(Round),
    Digits(Floor),
    Digits(Ceil),
    new(
      Cut,
      OverlayValueId.MakeCut,
      OverlayValueType.Text,
      new[] { Typed(OverlayValueType.Text, "text"), Number("longest") }
    ),
    new(
      Tone,
      OverlayValueId.MakeTone,
      OverlayValueType.Color,
      new[] { Typed(OverlayValueType.Color, "color"), Number("hue"), Number("saturation"), Number("brightness") }
    ),
    new(Mod, null, OverlayValueType.Number, new[] { Number("value"), Number("divisor") }),
    new(
      All,
      null,
      OverlayValueType.Bool,
      null,
      new[] { Typed(OverlayValueType.Bool, "comparison") },
      1,
      12,
      "comparisons"
    ),
    new(
      Any,
      null,
      OverlayValueType.Bool,
      null,
      new[] { Typed(OverlayValueType.Bool, "comparison") },
      1,
      12,
      "comparisons"
    ),
    new(
      Comparison,
      null,
      OverlayValueType.Bool,
      new[]
      {
        new OverlayFunctionSlot("left", OverlaySlotRule.Comparable),
        Typed(OverlayValueType.Compare, "sign"),
        new OverlayFunctionSlot("right", OverlaySlotRule.LikeSlot, like: Left),
      }
    ),
    new(TimeText, null, OverlayValueType.Text, new[] { Typed(OverlayValueType.Time, "time") }),
    new(
      Has,
      OverlayValueId.MakeHas,
      OverlayValueType.Bool,
      new[] { Typed(OverlayValueType.List, "list"), new OverlayFunctionSlot("sought", OverlaySlotRule.Comparable) }
    ),
    // Items of any type in a row: a list made by hand.
    new(
      Items,
      OverlayValueId.MakeItems,
      OverlayValueType.List,
      null,
      new[] { new OverlayFunctionSlot("item", OverlaySlotRule.Comparable) },
      0,
      32
    ),
    new(Count, OverlayValueId.MakeCount, OverlayValueType.Number, new[] { Typed(OverlayValueType.List, "list") }),
    // A pulse when the input changes.
    new(
      Changed,
      OverlayValueId.MakeChanged,
      OverlayValueType.Bool,
      new[] { new OverlayFunctionSlot("watch", OverlaySlotRule.Comparable) },
      needsClock: true
    ),
    // What the input was before it last became something else; the same as now until it first changes.
    new(
      Previous,
      OverlayValueId.MakePrevious,
      OverlayValueType.Any,
      new[] { new OverlayFunctionSlot("watch", OverlaySlotRule.Place) },
      needsClock: true
    ),
  };

  // Digits: a number kept to so many decimals, rounded one of three ways; written in a text, padded with zeros
  // to so many whole digits, with commas or not. It still gives a number, so it goes into calculations too.
  private static OverlayFunction Digits(string key) =>
    new(
      key,
      OverlayValueId.MakeRound,
      OverlayValueType.Number,
      new[] { Number("value"), Number("decimals"), Number("wholeDigits"), Typed(OverlayValueType.Bool, "commas") },
      family: "round"
    );

  private static readonly Dictionary<string, OverlayFunction> ByKey = CreateIndex();

  /// <summary>Every recognized function, including saved expressions from earlier versions.</summary>
  public static IReadOnlyList<OverlayFunction> Every => Ordered;

  public static bool TryGet(string key, out OverlayFunction function)
  {
    function = null;
    return key != null && ByKey.TryGetValue(key, out function);
  }

  /// <summary>The function a piece is; null for a piece that isn't one.</summary>
  public static OverlayFunction Of(OverlayPiece piece) =>
    piece != null && piece.Kind == OverlayPieceKind.Function && ByKey.TryGetValue(piece.Text, out OverlayFunction f)
      ? f
      : null;

  /// <summary>The first function a value of the dock makes.</summary>
  public static OverlayFunction MadeBy(OverlayValueId maker)
  {
    foreach (OverlayFunction function in Ordered)
      if (function.Maker == maker)
        return function;
    return null;
  }

  /// <summary>Where the function a value of the dock makes stands in the dock's order; -1 for none.</summary>
  public static int OrderOf(OverlayValueId maker)
  {
    for (int i = 0; i < Ordered.Length; i++)
      if (Ordered[i].Maker == maker)
        return i;
    return -1;
  }

  /// <summary>The functions of <paramref name="family"/>, in order: smallest and largest, round floor and ceil, all and any.</summary>
  public static List<OverlayFunction> Family(string family)
  {
    List<OverlayFunction> members = new();
    foreach (OverlayFunction function in Ordered)
      if (function.Family == family)
        members.Add(function);
    return members;
  }

  /// <summary>Whether <paramref name="piece"/> is the function <paramref name="key"/>.</summary>
  public static bool Is(OverlayPiece piece, string key) =>
    piece != null && piece.Kind == OverlayPieceKind.Function && piece.Text == key;

  /// <summary>A comparison list: all or any.</summary>
  public static bool IsList(OverlayPiece piece) => Is(piece, All) || Is(piece, Any);

  /// <summary>
  /// A new function piece of <paramref name="key"/>, its slots as a new one
  /// has them: empty, or with a start where an empty one couldn't work (the
  /// ends of a range, a comparison's sign).
  /// </summary>
  public static OverlayPiece Create(string key)
  {
    if (!TryGet(key, out OverlayFunction function))
      return null;
    OverlayVariable[] slots = new OverlayVariable[function.StartCount];
    for (int i = 0; i < slots.Length; i++)
      slots[i] = new OverlayVariable();
    FillDefaults(key, slots);
    return OverlayPiece.FunctionPiece(key, slots);
  }

  /// <summary>
  /// Puts a start in the slots of <paramref name="key"/> that are empty where
  /// an empty one couldn't work: the ends of a range, a comparison's sign,
  /// digits' decimals. A function saved by an earlier build with fewer slots
  /// gets them too.
  /// </summary>
  public static void FillDefaults(string key, OverlayVariable[] slots)
  {
    switch (key)
    {
      case Map:
        Fill(slots, 1, 0, 100, 0, 100);
        break;
      case Round:
      case Floor:
      case Ceil:
        Fill(slots, DigitsDecimals, 0, 0);
        if (slots.Length > DigitsCommas && slots[DigitsCommas].IsEmpty)
          slots[DigitsCommas].Add(OverlayPiece.BoolPiece(false));
        break;
      case Mod:
        Fill(slots, 1, 2);
        break;
      case Mix:
        if (slots.Length > 2 && slots[1].IsEmpty && slots[2].IsEmpty)
        {
          slots[1].Add(OverlayPiece.ColorPiece("#FFFFFF"));
          slots[2].Add(OverlayPiece.ValuePiece(OverlayValueId.HighlightColor));
        }
        break;
      case Tone:
        Fill(slots, 1, 0, 100, 100);
        break;
      case Cut:
        Fill(slots, 1, 10);
        break;
      case Steps:
        Fill(slots, 2, 50);
        break;
      case All:
      case Any:
        if (slots.Length > 0 && slots[0].IsEmpty)
          slots[0].Add(Create(Comparison));
        break;
      case If:
      case Comparison:
        if (slots.Length > Sign && slots[Sign].IsEmpty)
          slots[Sign].Add(OverlayPiece.ComparePiece('='));
        break;
    }
  }

  /// <summary>
  /// A new function piece of <paramref name="key"/> as it is put in: its
  /// slots empty, for the player to fill. Only how it works keeps a start,
  /// one that changes nothing: digits write no decimals, no zeros in front
  /// and no commas; a color adjusted turns no hue and keeps its saturation
  /// and brightness. A comparison list has its one row, an empty comparison:
  /// its rows are what it is made of. Nothing else is put in: a condition's
  /// test is empty too.
  /// </summary>
  public static OverlayPiece Blank(string key)
  {
    if (!TryGet(key, out OverlayFunction function))
      return null;
    OverlayVariable[] slots = new OverlayVariable[function.StartCount];
    for (int i = 0; i < slots.Length; i++)
      slots[i] = new OverlayVariable();
    switch (key)
    {
      case Round:
      case Floor:
      case Ceil:
      case Tone:
      case If:
        FillDefaults(key, slots);
        break;
      case All:
      case Any:
        if (slots.Length > 0)
          slots[0].Add(BlankComparison());
        break;
    }
    return OverlayPiece.FunctionPiece(key, slots);
  }

  /// <summary>A comparison with nothing in it yet: what, its sign and with what all to be filled.</summary>
  public static OverlayPiece BlankComparison() =>
    OverlayPiece.FunctionPiece(Comparison, new OverlayVariable(), new OverlayVariable(), new OverlayVariable());

  /// <summary>
  /// A condition comparing <paramref name="left"/> by <paramref name="sign"/>
  /// with <paramref name="right"/>: what earlier versions saved as one
  /// condition of five slots.
  /// </summary>
  public static OverlayPiece Condition(
    OverlayVariable left,
    OverlayVariable sign,
    OverlayVariable right,
    OverlayVariable then,
    OverlayVariable otherwise
  )
  {
    return OverlayPiece.FunctionPiece(If, left, sign, right, then, otherwise);
  }

  // Numbers in the slots from <paramref name="from"/> on, each only where the slot is empty.
  private static void Fill(OverlayVariable[] slots, int from, params double[] numbers)
  {
    for (int i = 0; i < numbers.Length && from + i < slots.Length; i++)
      if (slots[from + i].IsEmpty)
        slots[from + i].Add(OverlayPiece.NumberPiece(numbers[i]));
  }

  private static Dictionary<string, OverlayFunction> CreateIndex()
  {
    Dictionary<string, OverlayFunction> index = new();
    foreach (OverlayFunction function in Ordered)
      index.Add(function.Key, function);
    return index;
  }
}
