using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Gradient;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Tests.Support;
using Newtonsoft.Json.Linq;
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
    EveryNameIsWritten();
  }

  private static void EveryNameIsWritten()
  {
    foreach (string language in new[] { "ko", "en" })
    {
      using Stream file = typeof(OverlayFunctionTests).Assembly.GetManifestResourceStream(
        "Locales/" + language + "/functions.json"
      );
      JObject texts = JObject.Parse(new StreamReader(file).ReadToEnd());
      foreach (OverlayFunction function in OverlayFunctions.Every)
      {
        Check(texts["nameById"][function.Key] != null, function.Key + " has a name in " + language);
        foreach (OverlayFunctionSlot slot in function.Head.Concat(function.Repeat))
          Check(texts["slotById"][slot.Id] != null, function.Key + "'s " + slot.Id + " has a name in " + language);
      }
    }
  }

  private static double Number(string text, Numbers numbers = null)
  {
    Check(
      OverlayVariable.Parse(text).TryNumber(numbers ?? new Numbers(), out double result, out _),
      text + " gives a number"
    );
    return result;
  }

  private static void NumbersComeOut()
  {
    Numbers numbers = new() { [OverlayValueId.Combo] = 150 };
    Check(Number("map({combo};0;200;40;300)", numbers) == 235, "a range is brought to another");
    Check(Number("map({combo};0;100;40;300)", numbers) == 300, "and kept inside it");
    Check(Number("map(5;3;3;7;9)") == 7, "a range with no width gives its start");
    Check(
      Number("round(2.345;2;0;false)") == 2.35 && Number("round(2.5;0;0;false)") == 3,
      "digits round half away from zero"
    );
    Check(
      Number("floor(0.29;2;0;false)") == .29 && Number("ceil(1.001;1;0;false)") == 1.1,
      "rounding down and up keep exact decimals"
    );
    Check(Number("round(2.345;2)") == 2.35, "digits saved before whole digits and commas still read");
    Check(Number("round(42;0;5;true)*2") == 84, "padding only changes how it is written: it still calculates");
    Check(Number("mod(7;4)") == 3 && Number("mod(-1;4)") == 3, "a remainder never negative for a positive divisor");
    Check(!OverlayVariable.Parse("mod(7;0)").TryNumber(numbers, out _, out _), "nothing divides by zero");
    Check(
      !OverlayVariable.Parse("map({miss};0;10;0;10)").TryNumber(numbers, out _, out _),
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
      OverlayVariable
        .Parse("mix({progress-current};#FF0000;#00FF00;#0000FF)")
        .TryRgba(numbers, highlight, out OverlayRgba middle)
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
    Check(Words("round({combo};0;4;false)", source) == "0042", "digits pad a number with zeros");
    Check(Words("round(1234567;0;0;true)", source) == "1,234,567", "and group it with commas");
    Check(Words("round(3.1;2;0;false)", source) == "3.10", "and keep its decimals, zeros too");
    Check(Words("cut({song-title};14)", source) == "A Dance of Fir…", "a long title cut, … after it");
    Check(Words("cut({song-title};99)", source) == "A Dance of Fire and Ice", "a short one kept whole");
  }

  private static void AnswersAreChosen()
  {
    Numbers numbers = new() { [OverlayValueId.Accuracy] = 97 };
    Check(Number("steps({accuracy};1;95;2;99;3)", numbers) == 2, "the step the value is in");
    numbers[OverlayValueId.Accuracy] = 99;
    Check(Number("steps({accuracy};1;95;2;99;3)", numbers) == 3, "a bound reached counts as passed");
    numbers.Remove(OverlayValueId.Accuracy);
    Check(Number("steps({accuracy};1;95;2;99;3)", numbers) == 1, "with no data, the first answer");
    Check(
      Number("steps(1;10;1;20;2;30)") == 20 && Number("steps(9;10;1;20;2;30)") == 30,
      "a number picks its answer by whole bounds; past the last, the last"
    );
    Check(
      OverlayVariable.Parse("steps(1;img(\"a.png\");1;img(\"b.png\"))").TryPaint(numbers, out OverlayPiece picture)
        && picture.Text == "b.png",
      "steps give an image where the place takes one"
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
    Check(
      Holds("at(TopLeft)=at(TopLeft)", source) && Holds("font(\"A|Bold\")!=font(\"B|Bold\")", source),
      "points and fonts"
    );
    Check(!Holds("all({accuracy}>99)", source), "a comparison with no data doesn't hold");
  }

  private static OverlayTypeProblem Problem(string text, OverlayValueType type) =>
    OverlayVariableTypes.Check(OverlayVariable.Parse(text), type);

  private static void TypesFitWhereTheyGo()
  {
    Check(Problem("round({combo};0;0;false)", OverlayValueType.Number) == null, "digits are a number");
    Check(Problem("round({combo};0;0;false)", OverlayValueType.Color) != null, "not a color");
    Check(Problem("mix(50;#FFFFFF;#000000)", OverlayValueType.Color) == null, "a mix is a color");
    Check(Problem("mix(50;#FFFFFF;#000000)", OverlayValueType.Paint) == null, "and fills a shape");
    Check(Problem("mix(50;#FFFFFF;3)", OverlayValueType.Color)?.Slot == 2, "its colors must be colors");
    Check(Problem("cut({song-title};5)", OverlayValueType.Any) == null, "words a function writes go in a text");
    Check(Problem("steps({combo};at(TopLeft);50;at(Auto))", OverlayValueType.Point) == null, "steps give points");
    Check(
      Problem("steps({combo};font(\"A|Bold\");50;font(\"B|Bold\"))", OverlayValueType.Font) == null,
      "steps give fonts"
    );
    Check(Problem("if({combo}>1;at(TopLeft);at(Auto))", OverlayValueType.Any) != null, "a point shows in no text");
    Check(
      Problem("all({combo}>1;#FFFFFF=#FFFFFF)", OverlayValueType.Bool) == null,
      "a list of comparisons is true or false"
    );
    Check(Problem("1+map({combo};0;9;0;9)", OverlayValueType.Number) == null, "a number function calculates");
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
