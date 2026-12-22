using Element.Domain.Overlay.Variables;

namespace Element.Domain.Overlay.Functions;

/// <summary>One slot of a function: what it takes and the id its name is found by.</summary>
internal sealed class OverlayFunctionSlot
{
  public OverlayFunctionSlot(
    string id,
    OverlaySlotRule rule,
    OverlayValueType type = OverlayValueType.Any,
    int like = -1
  )
  {
    Id = id;
    Rule = rule;
    Type = type;
    Like = like;
  }

  /// <summary>What it is for: <c>left</c>, <c>decimals</c>.</summary>
  public readonly string Id;

  public readonly OverlaySlotRule Rule;

  /// <summary>The type a <see cref="OverlaySlotRule.Fixed"/> slot takes.</summary>
  public readonly OverlayValueType Type;

  /// <summary>The slot whose type a <see cref="OverlaySlotRule.LikeSlot"/> slot follows.</summary>
  public readonly int Like;

  public static OverlayFunctionSlot Typed(OverlayValueType type, string id) => new(id, OverlaySlotRule.Fixed, type);

  public static OverlayFunctionSlot Number(string id) => Typed(OverlayValueType.Number, id);

  public static OverlayFunctionSlot Answer(string id) => new(id, OverlaySlotRule.Place);
}
