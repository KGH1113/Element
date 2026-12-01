using Element.Domain.Overlay.Variables;

namespace Element.Domain.Overlay.Functions
{

/// <summary>One slot of a function: what it takes and what it is called.</summary>
internal sealed class OverlayFunctionSlot
{
  public OverlayFunctionSlot(
    string korean,
    string english,
    OverlaySlotRule rule,
    OverlayValueType type = OverlayValueType.Any,
    int like = -1
  )
  {
    Korean = korean;
    English = english;
    Rule = rule;
    Type = type;
    Like = like;
  }

  public readonly string Korean;

  public readonly string English;

  public readonly OverlaySlotRule Rule;

  /// <summary>The type a <see cref="OverlaySlotRule.Fixed"/> slot takes.</summary>
  public readonly OverlayValueType Type;

  /// <summary>The slot whose type a <see cref="OverlaySlotRule.LikeSlot"/> slot follows.</summary>
  public readonly int Like;

  public static OverlayFunctionSlot Typed(OverlayValueType type, string korean, string english) =>
    new(korean, english, OverlaySlotRule.Fixed, type);

  public static OverlayFunctionSlot Number(string korean, string english) =>
    Typed(OverlayValueType.Number, korean, english);

  public static OverlayFunctionSlot Answer(string korean, string english) =>
    new(korean, english, OverlaySlotRule.Place);
}

}
