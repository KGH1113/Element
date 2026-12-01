using System.Collections.Generic;
using System.Text;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Gradient;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Tests.Support;
using static Element.Tests.Domain.Overlay.OverlayFixtures;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.Overlay;

// Functions: what each works out, the types they give and take, comparisons
// of every type, and how they save.
internal static class OverlayFunctionTests
{
  [Suite("functions work out numbers, colors, words and answers, and compare values of every type")]
  public static void Run()
  {
    NumbersComeOut();
    PowersAndGroups();
    ColorsComeOut();
    WordsComeOut();
    AnswersAreChosen();
    ComparisonsOfEveryType();
    TypesFitWhereTheyGo();
    EveryFunctionSavesAsRead();
  }

  private static double Number(string text, Numbers numbers = null)
  {
    Check(OverlayVariable.Parse(text).TryNumber(numbers ?? new Numbers(), out double result, out _), text + " gives a number");
    return result;
  }

  private static void NumbersComeOut()
  {
    Numbers numbers = new() { [OverlayValueId.Combo] = 150 };
    Check(Number("map({combo};0;200;40;300)", numbers) == 235, "a range is brought to another");
    Check(Number("map({combo};0;100;40;300)", numbers) == 300, "and kept inside it");
    Check(Number("map(5;3;3;7;9)") == 7, "a range with no width gives its start");
    Check(Number("clamp({combo}*2;0;250)", numbers) == 250, "a clamp keeps the value between its ends");
    Check(Number("clamp(-4;10;0)") == 0, "ends given the wrong way round still hold");
    Check(Number("min({combo};120;300)", numbers) == 120 && Number("max(1;7;3)") == 7, "smallest and largest");
    Check(Number("round(2.345;2)") == 2.35 && Number("round(2.5;0)") == 3, "round goes half away from zero");
    Check(Number("floor(0.29;2)") == .29 && Number("ceil(1.001;1)") == 1.1, "floor and ceil keep exact decimals");
    Check(Number("abs(3-10)") == 7, "an absolute value");
    Check(Number("mod(7;4)") == 3 && Number("mod(-1;4)") == 3, "a remainder never negative for a positive divisor");
    Check(!OverlayVariable.Parse("mod(7;0)").TryNumber(numbers, out _, out _), "nothing divides by zero");
    Check(
      !OverlayVariable.Parse("clamp({miss};0;10)").TryNumber(numbers, out _, out _),
      "a value with no data gives no result"
    );
  }

  private static void PowersAndGroups()
  {
    Check(Number("2^3^2") == 512, "powers go from the right");
    Check(Number("2*3^2") == 18 && Number("(2*3)^2") == 36, "a power before a product, a group first");
    Check(Number("10-2^2*2") == 2, "then + and −");
  }

  private static void ColorsComeOut()
  {
    Numbers numbers = new() { [OverlayValueId.ProgressCurrent] = 50 };
    OverlayRgba highlight = new(0, 0, 1, 1);
    Check(
      OverlayVariable.Parse("mix({progress-current};#FF0000;#00FF00;#0000FF)").TryRgba(numbers, highlight, out OverlayRgba middle)
        && OverlayColorMath.Same(middle, new OverlayRgba(0, 1, 0, 1)),
      "half way through three colors is the middle one"
    );
    Check(
      OverlayVariable.Parse("mix(0;#FFFFFF;{highlight-color})").TryRgba(numbers, highlight, out OverlayRgba start)
        && OverlayColorMath.Same(start, new OverlayRgba(1, 1, 1, 1))
        && OverlayVariable.Parse("mix(100;#FFFFFF;{highlight-color})").TryRgba(numbers, highlight, out OverlayRgba end)
        && OverlayColorMath.Same(end, highlight),
      "a mix starts at its first color and ends at its last, the highlight color included"
    );
    Check(
      OverlayVariable.Parse("tone(#FF0000;120;100;100)").TryRgba(numbers, highlight, out OverlayRgba green)
        && OverlayColorMath.Same(green, new OverlayRgba(0, 1, 0, 1)),
      "a hue turned by 120° makes red green"
    );
    Check(
      OverlayVariable.Parse("tone(#FFFFFF;0;100;50)").TryRgba(numbers, highlight, out OverlayRgba gray)
        && OverlayColorMath.Same(gray, new OverlayRgba(.5f, .5f, .5f, 1)),
      "half the brightness"
    );
  }

  private static string Words(string text, Texts source)
  {
    StringBuilder output = new();
    Check(OverlayVariableEvaluator.TryAppendText(output, OverlayVariable.Parse(text), source), text + " writes words");
    return output.ToString();
  }

  private static void WordsComeOut()
  {
    Texts source = new() { [OverlayValueId.Combo] = 42 };
    source.Words[OverlayValueId.SongTitle] = "A Dance of Fire and Ice";
    Check(Words("numtext({combo};4;false)", source) == "0042", "a number padded with zeros");
    Check(Words("numtext(1234567;0;true)", source) == "1,234,567", "and grouped with commas");
    Check(Words("numtext(round(3.1;2);0;false)", source) == "3.10", "round keeps its decimals, zeros too");
    Check(Words("cut({song-title};14)", source) == "A Dance of Fir…", "a long title cut, … after it");
    Check(Words("cut({song-title};99)", source) == "A Dance of Fire and Ice", "a short one kept whole");
    Check(Words("rep(\"■\";3)", source) == "■■■", "words written over");
    Check(Words("rep(\"■\";-2)", source) == "", "no fewer than none");
  }

  private static void AnswersAreChosen()
  {
    Numbers numbers = new() { [OverlayValueId.Accuracy] = 97 };
    Check(Number("steps({accuracy};1;95;2;99;3)", numbers) == 2, "the step the value is in");
    numbers[OverlayValueId.Accuracy] = 99;
    Check(Number("steps({accuracy};1;95;2;99;3)", numbers) == 3, "a bound reached counts as passed");
    numbers.Remove(OverlayValueId.Accuracy);
    Check(Number("steps({accuracy};1;95;2;99;3)", numbers) == 1, "with no data, the first answer");
    Check(Number("pick(1;10;20;30)") == 20 && Number("pick(9;10;20;30)") == 30, "picked from 0; past the last, the last");
    Check(Number("pick(-3;10;20)") == 10, "before the first, the first");
    Check(
      OverlayVariable.Parse("pick(1;img(\"a.png\");img(\"b.png\"))").TryPaint(numbers, out OverlayPiece picture)
        && picture.Text == "b.png",
      "pick gives an image where the place takes one"
    );
  }

  private static bool Holds(string test, IOverlayNumberSource source) =>
    OverlayVariable.Parse(test).TryBool(source, out bool holds) && holds;

  private static void ComparisonsOfEveryType()
  {
    Texts source = new() { [OverlayValueId.Combo] = 120, [OverlayValueId.Miss] = 0 };
    source.Words[OverlayValueId.SongTitle] = "  Remix of Song  ";
    Check(Holds("all({combo}>=100;{miss}=0)", source), "all hold");
    Check(!Holds("all({combo}>=100;{miss}>0)", source) && Holds("any({combo}>=100;{miss}>0)", source), "all and any");
    Check(Holds("{song-title}=\"remix of song\"", source), "words compare without minding case or spaces at the ends");
    Check(Holds("{song-title}~\"REMIX\"", source) && !Holds("{song-title}~\"live\"", source), "words contain words");
    Check(Holds("#5AC8FA=#5ac8fa", source) && Holds("#FFFFFF!=#000000", source), "colors are the same or not");
    Check(Holds("true!=false", source), "true or false compares too");
    Check(Holds("img(\"Star.png\")=img(\"star.png\")", source), "images by their names");
    Check(Holds("at(TopLeft)=at(TopLeft)", source) && Holds("font(\"A|Bold\")!=font(\"B|Bold\")", source), "points and fonts");
    Check(!Holds("all({accuracy}>99)", source), "a comparison with no data doesn't hold");
  }

  private static OverlayTypeProblem Problem(string text, OverlayValueType type) =>
    OverlayVariableTypes.Check(OverlayVariable.Parse(text), type);

  private static void TypesFitWhereTheyGo()
  {
    Check(Problem("clamp({combo};0;100)", OverlayValueType.Number) == null, "a clamp is a number");
    Check(Problem("clamp({combo};0;100)", OverlayValueType.Color) != null, "not a color");
    Check(Problem("mix(50;#FFFFFF;#000000)", OverlayValueType.Color) == null, "a mix is a color");
    Check(Problem("mix(50;#FFFFFF;#000000)", OverlayValueType.Paint) == null, "and fills a shape");
    Check(Problem("mix(50;#FFFFFF;3)", OverlayValueType.Color)?.Slot == 2, "its colors must be colors");
    Check(Problem("cut({song-title};5)", OverlayValueType.Any) == null, "words a function writes go in a text");
    Check(Problem("steps({combo};at(TopLeft);50;at(Auto))", OverlayValueType.Point) == null, "steps give points");
    Check(Problem("pick({combo};font(\"A|Bold\");font(\"B|Bold\"))", OverlayValueType.Font) == null, "pick gives fonts");
    Check(Problem("if({combo}>1;at(TopLeft);at(Auto))", OverlayValueType.Any) != null, "a point shows in no text");
    Check(Problem("all({combo}>1;#FFFFFF=#FFFFFF)", OverlayValueType.Bool) == null, "a list of comparisons is true or false");
    Check(Problem("1+clamp({combo};0;9)", OverlayValueType.Number) == null, "a number function calculates");
    Check(
      OverlayVariable.Parse("1+mix(5;#FFFFFF;#000000)").Serialize() == "1",
      "a color one doesn't: it drops out of a calculation, with its operator"
    );
  }

  private static void EveryFunctionSavesAsRead()
  {
    foreach (OverlayFunction function in OverlayFunctions.Every)
    {
      OverlayPiece made = OverlayFunctions.Create(function.Key);
      Check(made != null && function.Fits(made.Slots.Length), function.Key + " starts with slots it can have");
      string saved = new OverlayVariable(made).Serialize();
      // A comparison by itself stands in a list of one, the way true or false is made.
      string expected = function.Key == OverlayFunctions.Comparison ? "all(" + saved + ")" : saved;
      Check(
        OverlayVariable.Parse(saved).Serialize() == expected,
        function.Key + " saves as read: " + saved + " → " + OverlayVariable.Parse(saved).Serialize()
      );
    }
  }

  // Numbers and words for functions that write or compare words.
  private sealed class Texts : Dictionary<OverlayValueId, double>, IOverlayNumberSource, IOverlayTextSource
  {
    public readonly Dictionary<OverlayValueId, string> Words = new();

    public bool TryGetNumber(OverlayValueId id, out double number) => TryGetValue(id, out number);

    public bool TryAppendText(OverlayValueId id, StringBuilder output)
    {
      if (!Words.TryGetValue(id, out string words))
        return false;
      output.Append(words);
      return true;
    }

    public OverlayRgba Highlight => new(0, 0, 1, 1);
  }
}
