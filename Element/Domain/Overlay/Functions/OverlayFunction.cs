using System;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;

namespace Element.Domain.Overlay.Functions;

/// <summary>
/// What a function is: its saved key, the value in the dock that makes it,
/// what it gives (a type of its own, or the place's for a condition) and
/// its slots. Some slots repeat: two or more numbers for the smallest, a
/// row more for a comparison list. Functions in one family (smallest and
/// largest; round, floor and ceil; all and any) share their slots, so one
/// can become the other.
/// </summary>
internal sealed class OverlayFunction
{
  public OverlayFunction(
    string key,
    OverlayValueId? maker,
    string korean,
    string english,
    OverlayValueType gives,
    OverlayFunctionSlot[] head,
    OverlayFunctionSlot[] repeat = null,
    int fewest = 0,
    int most = 0,
    string family = null,
    bool needsClock = false
  )
  {
    NeedsClock = needsClock;
    Key = key;
    Maker = maker;
    Korean = korean;
    English = english;
    Gives = gives;
    Head = head ?? Array.Empty<OverlayFunctionSlot>();
    Repeat = repeat ?? Array.Empty<OverlayFunctionSlot>();
    Fewest = Repeat.Length == 0 ? 0 : fewest;
    Most = Repeat.Length == 0 ? 0 : most;
    Family = family ?? key;
  }

  /// <summary>How it is saved: <c>map(…)</c>.</summary>
  public readonly string Key;

  /// <summary>The dock entry, or null for a saved formula with no standalone button.</summary>
  public readonly OverlayValueId? Maker;

  public readonly string Korean;

  public readonly string English;

  /// <summary>What comes out; <see cref="OverlayValueType.Any"/> for the type of the place it sits in.</summary>
  public readonly OverlayValueType Gives;

  /// <summary>The slots it always has, in order.</summary>
  public readonly OverlayFunctionSlot[] Head;

  /// <summary>Slots that come again after the head, as a group; empty for none.</summary>
  public readonly OverlayFunctionSlot[] Repeat;

  /// <summary>How many times the repeating group comes, at least and at most.</summary>
  public readonly int Fewest,
    Most;

  /// <summary>Functions of one family share their slots: one can turn into another in place.</summary>
  public readonly string Family;

  /// <summary>
  /// It needs the time now and keeps something of its own between one
  /// working out and the next (a value that follows smoothly). None of the
  /// functions here does; the time values will.
  /// </summary>
  public readonly bool NeedsClock;

  /// <summary>It gives what the place it sits in takes: a condition, steps, pick.</summary>
  public bool FollowsPlace => Gives == OverlayValueType.Any;

  /// <summary>How many slots a new one has.</summary>
  public int StartCount => Head.Length + Repeat.Length * Fewest;

  /// <summary>Whether it can have <paramref name="count"/> slots.</summary>
  public bool Fits(int count)
  {
    if (Repeat.Length == 0)
      return count == Head.Length;
    int extra = count - Head.Length;
    return extra >= Repeat.Length * Fewest && extra <= Repeat.Length * Most && extra % Repeat.Length == 0;
  }

  /// <summary>Whether another repeating group can still be added.</summary>
  public bool CanGrow(int count) => Repeat.Length > 0 && count + Repeat.Length <= Head.Length + Repeat.Length * Most;

  /// <summary>Whether a repeating group can still be taken out.</summary>
  public bool CanShrink(int count) =>
    Repeat.Length > 0 && count - Repeat.Length >= Head.Length + Repeat.Length * Fewest;

  /// <summary>What slot <paramref name="index"/> is.</summary>
  public OverlayFunctionSlot SlotAt(int index) =>
    index < Head.Length ? Head[index]
    : Repeat.Length > 0 ? Repeat[(index - Head.Length) % Repeat.Length]
    : null;

  /// <summary>Whether slot <paramref name="index"/> is one of its answers: it takes what the place takes.</summary>
  public bool IsAnswer(int index) => SlotAt(index)?.Rule == OverlaySlotRule.Place;

  /// <summary>Where the repeating group that slot <paramref name="index"/> is in starts; -1 in the head.</summary>
  public int GroupStart(int index) =>
    index < Head.Length || Repeat.Length == 0
      ? -1
      : Head.Length + (index - Head.Length) / Repeat.Length * Repeat.Length;
}
