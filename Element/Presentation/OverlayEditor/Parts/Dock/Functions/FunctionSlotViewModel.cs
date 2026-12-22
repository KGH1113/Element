using System;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Field;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// One of a function's slots as its input method shows it: what it holds
/// (pills, one large number or word, or one color), or while empty its
/// type's mark and name. A click goes into it.
/// </summary>
internal sealed class FunctionSlotViewModel : ViewModel
{
  /// <param name="slot">Which slot it is.</param>
  /// <param name="enter">Goes into this slot.</param>
  /// <param name="shrink">Lets this slot's group of repeating slots go.</param>
  /// <param name="enterInner">Goes into this slot, then into a slot of the comparison it holds.</param>
  public FunctionSlotViewModel(int slot, Action<int> enter, Action<int> shrink, Action<int, int> enterInner)
  {
    Slot = slot;
    Enter = Command(() => enter(slot));
    Shrink = Command(() => shrink?.Invoke(slot));
    EnterLeft = Command(() => enterInner?.Invoke(slot, 0));
    EnterSign = Command(() => enterInner?.Invoke(slot, 1));
    EnterRight = Command(() => enterInner?.Invoke(slot, 2));
  }

  public readonly int Slot;

  /// <summary>What goes in it, said while it is empty and in its corner: "decimals", "then".</summary>
  public readonly State<string> Name = new("");

  /// <summary>What the slot must give, for its mark while it is empty.</summary>
  public readonly State<OverlayValueType> Type = new(OverlayValueType.Number);

  public readonly State<SlotLook> Look = new(SlotLook.Empty);

  /// <summary>The dock is in this slot while its function stays whole (a true-or-false slot): it is outlined.</summary>
  public readonly State<bool> Picked = new(false);

  /// <summary>Which slot of which function this is now: drawn in another shape of the function, it is the same one.</summary>
  public readonly State<SlotIdentity> Identity = new(default);

  /// <summary>The function's input method this slot is in: where it says how its shapes move into each other.</summary>
  public FunctionFormViewModel Form { get; internal set; }

  /// <summary>What it holds as pills.</summary>
  public readonly State<FieldChip[]> Chips = new(Array.Empty<FieldChip>());

  /// <summary>One number or word written large, and how large.</summary>
  public readonly State<string> Big = new("");

  public readonly State<float> BigSize = new(30);

  /// <summary>One color, and what it is called: its HEX, or "Highlight color".</summary>
  public readonly State<UiColor> Swatch = new(Color.white);

  public readonly State<string> Caption = new("");

  /// <summary>What the first thing it holds gives, for the mark it has where there is no room for words.</summary>
  public readonly State<OverlayValueType> Lead = new(OverlayValueType.Number);

  /// <summary>Its first piece is a function: its mark has the f.</summary>
  public readonly State<bool> LeadFunction = new(false);

  /// <summary>What it holds in a word or two, where there is no room for pills: its first value's name, "…" after it for more.</summary>
  public readonly State<string> Brief = new("");

  /// <summary>Its first value is words not typed yet: where pills have no room, a hollow box stands for them.</summary>
  public readonly State<bool> LeadBlank = new(false);

  /// <summary>It holds one function that chooses (a condition, steps, pick), and nothing else.</summary>
  public readonly State<bool> Nested = new(false);

  /// <summary>A comparison's sign picked by hand; '\0' while the slot holds something else.</summary>
  public readonly State<char> Sign = new('\0');

  /// <summary>It keeps the field from being finished, and finishing was just refused: its outline says so.</summary>
  public readonly State<bool> Bad = new(false);

  /// <summary>It is one of what repeats, and one can still go: it shows its ×.</summary>
  public readonly State<bool> Removable = new(false);

  /// <summary>What it works out to now, for a bar or a knob: NaN while it gives no number.</summary>
  public readonly State<double> Number = new(double.NaN);

  public Command Enter { get; }

  /// <summary>A row of a comparison list: straight into what it compares, its sign, or what it compares with.</summary>
  public Command EnterLeft { get; }

  public Command EnterSign { get; }

  public Command EnterRight { get; }

  /// <summary>It holds one comparison: a list shows it as a row of what it compares, its sign and what it compares with.</summary>
  public readonly State<bool> IsComparison = new(false);

  public readonly State<string> LeftBrief = new("");

  public readonly State<OverlayValueType> LeftType = new(OverlayValueType.Comparable);

  public readonly State<bool> LeftFunction = new(false);

  public readonly State<string> RightBrief = new("");

  public readonly State<OverlayValueType> RightType = new(OverlayValueType.Comparable);

  public readonly State<bool> RightFunction = new(false);

  /// <summary>Takes this slot's group of repeating slots out.</summary>
  public Command Shrink { get; }
}
