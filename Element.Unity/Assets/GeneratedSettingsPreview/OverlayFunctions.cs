using System.Collections.Generic;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using static Element.Domain.Overlay.Functions.OverlayFunctionSlot;

namespace Element.Domain.Overlay.Functions
{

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
    Min = "min",
    Max = "max",
    Map = "map",
    Clamp = "clamp",
    Abs = "abs",
    Mod = "mod",
    Mix = "mix",
    Tone = "tone",
    NumText = "numtext",
    Cut = "cut",
    Rep = "rep",
    Steps = "steps",
    Pick = "pick";

  /// <summary>The most decimals round, floor and ceil keep.</summary>
  public const int MostDecimals = 4;

  /// <summary>The most times words are written over.</summary>
  public const int MostRepeats = 200;

  private static readonly OverlayFunction[] Ordered =
  {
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
      Clamp,
      OverlayValueId.MakeClamp,
      "범위 제한",
      "Clamp",
      OverlayValueType.Number,
      new[] { Number("값", "Value"), Number("최소", "Lowest"), Number("최대", "Highest") }
    ),
    new(
      Min,
      OverlayValueId.MakeMinMax,
      "최소",
      "Smallest",
      OverlayValueType.Number,
      null,
      new[] { Number("값", "Value") },
      2,
      8,
      "minmax"
    ),
    new(
      Max,
      OverlayValueId.MakeMinMax,
      "최대",
      "Largest",
      OverlayValueType.Number,
      null,
      new[] { Number("값", "Value") },
      2,
      8,
      "minmax"
    ),
    new(
      Round,
      OverlayValueId.MakeRound,
      "반올림",
      "Round",
      OverlayValueType.Number,
      new[] { Number("값", "Value"), Number("자리 수", "Decimals") },
      family: "round"
    ),
    new(
      Floor,
      OverlayValueId.MakeRound,
      "버림",
      "Round down",
      OverlayValueType.Number,
      new[] { Number("값", "Value"), Number("자리 수", "Decimals") },
      family: "round"
    ),
    new(
      Ceil,
      OverlayValueId.MakeRound,
      "올림",
      "Round up",
      OverlayValueType.Number,
      new[] { Number("값", "Value"), Number("자리 수", "Decimals") },
      family: "round"
    ),
    new(Abs, OverlayValueId.MakeAbs, "절댓값", "Absolute", OverlayValueType.Number, new[] { Number("값", "Value") }),
    new(
      Mod,
      OverlayValueId.MakeMod,
      "나머지",
      "Remainder",
      OverlayValueType.Number,
      new[] { Number("값", "Value"), Number("나눌 수", "Divide by") }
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
      NumText,
      OverlayValueId.MakeNumText,
      "숫자 쓰기",
      "Write number",
      OverlayValueType.Text,
      new[]
      {
        Number("숫자", "Number"),
        Number("자릿수", "Digits"),
        Typed(OverlayValueType.Bool, "쉼표", "Commas"),
      }
    ),
    new(
      Cut,
      OverlayValueId.MakeCut,
      "글자 자르기",
      "Shorten",
      OverlayValueType.Text,
      new[] { Typed(OverlayValueType.Text, "글자", "Words"), Number("최대 길이", "Longest") }
    ),
    new(
      Rep,
      OverlayValueId.MakeRep,
      "여러 번 쓰기",
      "Repeat words",
      OverlayValueType.Text,
      new[] { Typed(OverlayValueType.Text, "글자", "Words"), Number("횟수", "Times") }
    ),
    new(
      If,
      OverlayValueId.MakeCondition,
      "조건",
      "Condition",
      OverlayValueType.Any,
      new[] { Typed(OverlayValueType.Bool, "참·거짓", "True or false"), Answer("이면", "Then"), Answer("아니면", "Otherwise") }
    ),
    new(
      Steps,
      OverlayValueId.MakeSteps,
      "구간",
      "Steps",
      OverlayValueType.Any,
      new[] { Number("값", "Value"), Answer("답", "Answer") },
      new[] { Number("경계", "Bound"), Answer("답", "Answer") },
      1,
      15
    ),
    new(
      Pick,
      OverlayValueId.MakePick,
      "골라 쓰기",
      "Pick",
      OverlayValueType.Any,
      new[] { Number("번호", "Number") },
      new[] { Answer("답", "Answer") },
      2,
      16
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
  };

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
    switch (key)
    {
      case Map:
        Fill(slots, 1, 0, 100, 0, 100);
        break;
      case Clamp:
        Fill(slots, 1, 0, 100);
        break;
      case Round:
      case Floor:
      case Ceil:
        Fill(slots, 1, 0);
        break;
      case Mod:
        Fill(slots, 1, 2);
        break;
      case Mix:
        slots[1].Add(OverlayPiece.ColorPiece("#FFFFFF"));
        slots[2].Add(OverlayPiece.ValuePiece(OverlayValueId.HighlightColor));
        break;
      case Tone:
        Fill(slots, 1, 0, 100, 100);
        break;
      case NumText:
        Fill(slots, 1, 0);
        slots[2].Add(OverlayPiece.BoolPiece(false));
        break;
      case Cut:
        Fill(slots, 1, 10);
        break;
      case Rep:
        slots[0].Add(OverlayPiece.TextPiece("■"));
        break;
      case Steps:
        Fill(slots, 2, 50);
        break;
      case All:
      case Any:
        slots[0].Add(Create(Comparison));
        break;
      case Comparison:
        slots[Sign].Add(OverlayPiece.ComparePiece('='));
        break;
    }
    return OverlayPiece.FunctionPiece(key, slots);
  }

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

  private static void Fill(OverlayVariable[] slots, int from, params double[] numbers)
  {
    for (int i = 0; i < numbers.Length && from + i < slots.Length; i++)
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

}
