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
  /// <summary>A condition's slots: true or false, then what it gives while true, then while false.</summary>
  public const int Test = 0,
    Then = 1,
    Otherwise = 2;

  /// <summary>A comparison's slots: what is compared, the sign, what it is compared with.</summary>
  public const int Left = 0,
    Sign = 1,
    Right = 2;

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

  // In the order the dock lists them: the ones used most first.
  private static readonly OverlayFunction[] Ordered =
  {
    new(
      If,
      OverlayValueId.MakeCondition,
      "조건",
      "Condition",
      OverlayValueType.Any,
      new[] { Typed(OverlayValueType.Bool, "참·거짓", "True or false"), Answer("이면", "Then"), Answer("아니면", "Otherwise") }
    ),
    new(
      Map,
      OverlayValueId.MakeMap,
      "범위 바꾸기",
      "Map range",
      OverlayValueType.Number,
      new[]
      {
        Number("값", "Value"),
        Number("입력 시작", "From"),
        Number("입력 끝", "To"),
        Number("결과 시작", "New from"),
        Number("결과 끝", "New to"),
      }
    ),
    new(
      Mix,
      OverlayValueId.MakeMix,
      "섞기",
      "Mix",
      OverlayValueType.Color,
      new[] { Number("비율", "Amount") },
      new[] { Typed(OverlayValueType.Color, "색", "Color") },
      2,
      8
    ),
    new(
      Steps,
      OverlayValueId.MakeSteps,
      "범위에 따라",
      "By range",
      OverlayValueType.Any,
      new[] { Number("값", "Value"), Answer("답", "Answer") },
      new[] { Number("경계", "Bound"), Answer("답", "Answer") },
      1,
      15
    ),
    Digits(Round, "반올림", "Round"),
    Digits(Floor, "버림", "Round down"),
    Digits(Ceil, "올림", "Round up"),
    new(
      Cut,
      OverlayValueId.MakeCut,
      "글자 자르기",
      "Shorten",
      OverlayValueType.Text,
      new[] { Typed(OverlayValueType.Text, "글자", "Words"), Number("최대 길이", "Longest") }
    ),
    new(
      Tone,
      OverlayValueId.MakeTone,
      "색 조절",
      "Adjust color",
      OverlayValueType.Color,
      new[]
      {
        Typed(OverlayValueType.Color, "색", "Color"),
        Number("색상", "Hue"),
        Number("채도", "Saturation"),
        Number("밝기", "Brightness"),
      }
    ),
    new(
      Mod,
      OverlayValueId.MakeMod,
      "나머지",
      "Remainder",
      OverlayValueType.Number,
      new[] { Number("값", "Value"), Number("나눌 수", "Divide by") }
    ),
    new(
      All,
      OverlayValueId.MakeList,
      "모두 맞을 때",
      "All hold",
      OverlayValueType.Bool,
      null,
      new[] { Typed(OverlayValueType.Bool, "비교", "Comparison") },
      1,
      12,
      "list"
    ),
    new(
      Any,
      OverlayValueId.MakeList,
      "하나라도 맞을 때",
      "Any holds",
      OverlayValueType.Bool,
      null,
      new[] { Typed(OverlayValueType.Bool, "비교", "Comparison") },
      1,
      12,
      "list"
    ),
    new(
      Comparison,
      OverlayValueId.MakeCompare,
      "비교",
      "Comparison",
      OverlayValueType.Bool,
      new[]
      {
        new OverlayFunctionSlot("왼쪽", "Left", OverlaySlotRule.Comparable),
        Typed(OverlayValueType.Compare, "기호", "Sign"),
        new OverlayFunctionSlot("오른쪽", "Right", OverlaySlotRule.LikeSlot, like: Left),
      }
    ),
    new(
      TimeText,
      OverlayValueId.MakeTimeText,
      "시각 쓰기",
      "Write time",
      OverlayValueType.Text,
      new[] { Typed(OverlayValueType.Time, "시각", "Time") }
    ),
    new(
      Has,
      OverlayValueId.MakeHas,
      "포함",
      "Includes",
      OverlayValueType.Bool,
      new[]
      {
        Typed(OverlayValueType.List, "리스트", "List"),
        new OverlayFunctionSlot("찾을 값", "Value", OverlaySlotRule.Comparable),
      }
    ),
    // Items of any type in a row: a list made by hand.
    new(
      Items,
      OverlayValueId.MakeItems,
      "리스트",
      "List",
      OverlayValueType.List,
      null,
      new[] { new OverlayFunctionSlot("항목", "Item", OverlaySlotRule.Comparable) },
      0,
      32
    ),
    new(
      Count,
      OverlayValueId.MakeCount,
      "개수",
      "Count",
      OverlayValueType.Number,
      new[] { Typed(OverlayValueType.List, "리스트", "List") }
    ),
    // True only at the moment what it watches changes: a storage's condition, run after each game event.
    new(
      Changed,
      OverlayValueId.MakeChanged,
      "방금 바뀜",
      "Just changed",
      OverlayValueType.Bool,
      new[] { new OverlayFunctionSlot("지켜볼 값", "Watch", OverlaySlotRule.Comparable) },
      needsClock: true
    ),
  };

  // Digits: a number kept to so many decimals, rounded one of three ways; written in a text, padded with zeros
  // to so many whole digits, with commas or not. It still gives a number, so it goes into calculations too.
  private static OverlayFunction Digits(string key, string korean, string english) =>
    new(
      key,
      OverlayValueId.MakeRound,
      korean,
      english,
      OverlayValueType.Number,
      new[]
      {
        Number("값", "Value"),
        Number("소수 자리", "Decimals"),
        Number("정수 자리", "Whole digits"),
        Typed(OverlayValueType.Bool, "쉼표", "Commas"),
      },
      family: "round"
    );

  private static readonly Dictionary<string, OverlayFunction> ByKey = CreateIndex();

  /// <summary>Every function, in the dock's order.</summary>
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
  /// and brightness. A comparison list has one comparison, empty, and a
  /// condition's test is such a list.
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
        FillDefaults(key, slots);
        break;
      case All:
      case Any:
        if (slots.Length > 0)
          slots[0].Add(BlankComparison());
        break;
      case If:
        slots[Test].Add(Blank(All));
        break;
    }
    return OverlayPiece.FunctionPiece(key, slots);
  }

  /// <summary>A comparison with nothing in it yet: what, its sign and with what all to be filled.</summary>
  public static OverlayPiece BlankComparison() =>
    OverlayPiece.FunctionPiece(Comparison, new OverlayVariable(), new OverlayVariable(), new OverlayVariable());

  /// <summary>
  /// A function piece of <paramref name="key"/> filled with an example that
  /// works where it would go (<paramref name="place"/>: what that place
  /// takes), for its card in the list to show what it does: a condition on
  /// X-Accuracy 100, a range over progress, the song title shortened. What is
  /// put in comes empty instead (<see cref="Blank"/>).
  /// </summary>
  public static OverlayPiece Example(string key, OverlayValueType place)
  {
    OverlayPiece piece = Create(key);
    if (piece == null)
      return null;
    OverlayVariable[] slots = piece.Slots;
    switch (key)
    {
      case If:
        slots[Test].Clear();
        slots[Test].Add(ListOf(OverlayValueId.Accuracy, 100));
        Put(slots[Then], ExampleAnswer(place, 2));
        Put(slots[Otherwise], ExampleAnswer(place, 0));
        break;
      case Map:
        Put(slots[0], OverlayPiece.ValuePiece(OverlayValueId.ProgressCurrent));
        break;
      case Mix:
        Put(slots[0], OverlayPiece.ValuePiece(OverlayValueId.ProgressCurrent));
        break;
      case Steps:
        Put(slots[0], OverlayPiece.ValuePiece(OverlayValueId.Accuracy));
        slots[2].Clear();
        slots[2].Add(OverlayPiece.NumberPiece(95));
        piece = InsertBound(piece, 99);
        slots = piece.Slots;
        Put(slots[1], ExampleAnswer(place, 0));
        Put(slots[3], ExampleAnswer(place, 1));
        Put(slots[5], ExampleAnswer(place, 2));
        break;
      case Round:
      case Floor:
      case Ceil:
        Put(slots[DigitsValue], OverlayPiece.ValuePiece(OverlayValueId.Accuracy));
        break;
      case Cut:
        Put(slots[0], OverlayPiece.ValuePiece(OverlayValueId.SongTitle));
        break;
      case Tone:
        Put(slots[0], OverlayPiece.ValuePiece(OverlayValueId.HighlightColor));
        slots[3].Clear();
        slots[3].Add(OverlayPiece.NumberPiece(60));
        break;
      case Mod:
        // The combo's last two digits: it counts 0 to 99 over and over.
        Put(slots[0], OverlayPiece.ValuePiece(OverlayValueId.Combo));
        slots[1].Clear();
        slots[1].Add(OverlayPiece.NumberPiece(100));
        break;
      case All:
      case Any:
        slots[0].Clear();
        slots[0].Add(Compare(OverlayValueId.Miss, 0));
        break;
      case TimeText:
        Put(slots[0], OverlayPiece.ValuePiece(OverlayValueId.Clock));
        break;
      case Has:
        Put(slots[0], OverlayPiece.ValuePiece(OverlayValueId.PressedKeys));
        Put(slots[1], OverlayPiece.KeyPiece("K"));
        break;
      case Changed:
        Put(slots[0], OverlayPiece.ValuePiece(OverlayValueId.Combo));
        break;
      case Items:
        piece = OverlayPiece.FunctionPiece(
          Items,
          new OverlayVariable(OverlayPiece.KeyPiece("D")),
          new OverlayVariable(OverlayPiece.KeyPiece("K"))
        );
        break;
      case Count:
        Put(slots[0], OverlayPiece.ValuePiece(OverlayValueId.PressedKeys));
        break;
    }
    return piece;
  }

  // One more bound and answer at the end of steps, the bound at <paramref name="bound"/>.
  private static OverlayPiece InsertBound(OverlayPiece steps, double bound)
  {
    OverlayVariable[] slots = new OverlayVariable[steps.Slots.Length + 2];
    for (int i = 0; i < steps.Slots.Length; i++)
      slots[i] = steps.Slots[i];
    slots[slots.Length - 2] = new OverlayVariable(OverlayPiece.NumberPiece(bound));
    slots[slots.Length - 1] = new OverlayVariable();
    return OverlayPiece.FunctionPiece(Steps, slots);
  }

  // An example answer of the place's type, the lowest (0) to the highest (2): numbers grow, colors warm to the
  // highlight, words climb B, A, S; true or false is false then true. Null where no example fits (an image, a font).
  private static OverlayPiece ExampleAnswer(OverlayValueType place, int level) =>
    place switch
    {
      OverlayValueType.Number => OverlayPiece.NumberPiece(level == 0 ? 50 : level == 1 ? 75 : 100),
      OverlayValueType.Color or OverlayValueType.Paint => level == 2
        ? OverlayPiece.ValuePiece(OverlayValueId.HighlightColor)
        : OverlayPiece.ColorPiece(level == 0 ? "#FFFFFF" : "#FFD166"),
      OverlayValueType.Text or OverlayValueType.Any => OverlayPiece.TextPiece(level == 0 ? "B" : level == 1 ? "A" : "S"),
      OverlayValueType.Bool => OverlayPiece.BoolPiece(level > 0),
      OverlayValueType.Time => OverlayPiece.TimePiece(level == 0 ? "0:00" : level == 1 ? "0:30" : "1:00"),
      OverlayValueType.Key => OverlayPiece.KeyPiece(level == 0 ? "D" : level == 1 ? "F" : "J"),
      _ => null,
    };

  private static void Put(OverlayVariable slot, OverlayPiece piece)
  {
    if (piece == null)
      return;
    slot.Clear();
    slot.Add(piece);
  }

  // A comparison of a value with a number by =.
  private static OverlayPiece Compare(OverlayValueId value, double than) =>
    OverlayPiece.FunctionPiece(
      Comparison,
      new OverlayVariable(OverlayPiece.ValuePiece(value)),
      new OverlayVariable(OverlayPiece.ComparePiece('=')),
      new OverlayVariable(OverlayPiece.NumberPiece(than))
    );

  // A list of one comparison of a value with a number by =.
  private static OverlayPiece ListOf(OverlayValueId value, double than) =>
    OverlayPiece.FunctionPiece(All, new OverlayVariable(Compare(value, than)));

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
    OverlayPiece comparison = OverlayPiece.FunctionPiece(Comparison, left, sign, right);
    OverlayPiece list = OverlayPiece.FunctionPiece(All, new OverlayVariable(comparison));
    return OverlayPiece.FunctionPiece(If, new OverlayVariable(list), then, otherwise);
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
