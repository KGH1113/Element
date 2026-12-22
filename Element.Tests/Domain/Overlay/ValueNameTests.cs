using Element.Domain.Overlay.Values;
using Element.Presentation.Overlay.Values;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.Overlay;

// Built-in values are named by their keys, and the judgment a condition reads
// is data no language changes.
internal static class ValueNameTests
{
  [Suite("value names: every built-in value and category has one, the last judgment reads the same words")]
  public static void Run()
  {
    EveryBuiltInValueIsNamed();
    TheLastJudgmentReadsItsSavedWords();
  }

  // The locale build refuses a key one language lacks, so a name found here is in both.
  private static void EveryBuiltInValueIsNamed()
  {
    foreach (OverlayValueDefinition value in OverlayValueCatalog.BuiltIn)
      Check(value.GivenName == null && ValueNames.Of(value) != value.Key, value.Key + " has a name");
    foreach (OverlayValueCategory category in OverlayValueCatalog.Categories)
      Check(!string.IsNullOrEmpty(ValueNames.Of(category)), category + " has a name");
    Check(!string.IsNullOrEmpty(ValueNames.Of(OverlayValueCategory.Storage)), "storages have a name");
  }

  private static void TheLastJudgmentReadsItsSavedWords()
  {
    OverlayValues values = new();
    HitValues hits = new(values);
    (HitMargin Hit, string Word)[] judgments =
    {
      (HitMargin.FailOverload, "Overload"),
      (HitMargin.TooEarly, "Too Early"),
      (HitMargin.VeryEarly, "Very Early"),
      (HitMargin.EarlyPerfect, "Early Perfect"),
      (HitMargin.PerfectMinus, "Perfect −"),
      (HitMargin.XPerfect, "XPerfect"),
      (HitMargin.Auto, "XPerfect"),
      (HitMargin.PerfectPlus, "Perfect +"),
      (HitMargin.LatePerfect, "Late Perfect"),
      (HitMargin.VeryLate, "Very Late"),
      (HitMargin.TooLate, "Too Late"),
      (HitMargin.FailMiss, "Miss"),
    };
    foreach ((HitMargin hit, string word) in judgments)
    {
      hits.Register(hit);
      Check(
        values.TryGet(OverlayValueId.LastHit, out var shown) && shown.ToString() == word,
        hit + " reads as " + word
      );
    }
  }
}
