using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Values;

namespace Element.Domain.Overlay.Variables;

/// <summary>
/// What type a variable gives, and whether it can be what its field needs.
/// Numbers are joined only by operators, and only numbers can be; pieces
/// side by side show as they are, which only a field of type Any takes. A
/// function gives the type it says, or for a condition, steps and pick
/// what the place it sits in takes; each of its slots takes what the
/// function says. A comparison's right side takes what its left gives.
/// </summary>
internal static class OverlayVariableTypes
{
  private const int MaxDepth = 16;

  /// <summary>What a piece gives, as far as can be known before the game runs; Any for a condition with empty answers.</summary>
  public static OverlayValueType TypeOf(OverlayPiece piece) => TypeOf(piece, 0);

  /// <summary>What a variable gives: one piece's type, Number for a calculation, Any for pieces side by side.</summary>
  public static OverlayValueType TypeOf(OverlayVariable variable) => TypeOf(variable, 0);

  /// <summary>
  /// The first thing that keeps <paramref name="variable"/> from being of
  /// type <paramref name="needed"/>; null when it can be. An empty variable
  /// is a problem unless <paramref name="mayBeEmpty"/>.
  /// </summary>
  public static OverlayTypeProblem Check(OverlayVariable variable, OverlayValueType needed, bool mayBeEmpty = false) =>
    Check(variable, needed, mayBeEmpty, null, -1, 0);

  /// <summary>
  /// Whether a value of <paramref name="found"/> can go where <paramref name="needed"/>
  /// is. What fills a shape (paint) is a color or an image; a comparison's
  /// side takes anything that can be compared.
  /// </summary>
  public static bool Fits(OverlayValueType needed, OverlayValueType found) =>
    needed == OverlayValueType.Any
    || found == OverlayValueType.Any
    || needed == found
    // A time is a number of seconds, and a number of seconds a time.
    || (IsNumber(needed) && IsNumber(found))
    || (needed == OverlayValueType.Paint && (found == OverlayValueType.Color || found == OverlayValueType.Image))
    || (needed == OverlayValueType.Comparable && Comparable(found));

  /// <summary>A number or a time: what calculations take and give.</summary>
  public static bool IsNumber(OverlayValueType type) => type is OverlayValueType.Number or OverlayValueType.Time;

  /// <summary>Whether values of <paramref name="type"/> can be compared: anything but a sign, a fill or pieces side by side.</summary>
  public static bool Comparable(OverlayValueType type) =>
    type
      is OverlayValueType.Number
        or OverlayValueType.Time
        or OverlayValueType.Key
        or OverlayValueType.List
        or OverlayValueType.Text
        or OverlayValueType.Color
        or OverlayValueType.Image
        or OverlayValueType.Bool
        or OverlayValueType.Point
        or OverlayValueType.Font;

  /// <summary>Whether <paramref name="sign"/> can compare values of <paramref name="type"/>: numbers by all six, words also by "contains", the rest by = and ≠.</summary>
  public static bool SignFits(char sign, OverlayValueType type) =>
    type switch
    {
      OverlayValueType.Number or OverlayValueType.Time => sign is '<' or '≤' or '=' or '≠' or '≥' or '>',
      OverlayValueType.Text => sign is '=' or '≠' or '~',
      OverlayValueType.Any or OverlayValueType.Comparable => true,
      _ => sign is '=' or '≠',
    };

  // Either side may be filled first. A Boolean always limits the choice to equality.
  public static OverlayValueType ComparisonType(OverlayPiece piece)
  {
    OverlayValueType left = TypeOf(piece.Slots[OverlayFunctions.Left]);
    OverlayValueType right = TypeOf(piece.Slots[OverlayFunctions.Right]);
    if (left == OverlayValueType.Bool || right == OverlayValueType.Bool)
      return OverlayValueType.Bool;
    return left == OverlayValueType.Any ? right : left;
  }

  /// <summary>The type a catalog value gives.</summary>
  public static OverlayValueType TypeOf(OverlayValueDefinition value) =>
    value.Kind switch
    {
      OverlayValueKind.Number => OverlayValueType.Number,
      OverlayValueKind.Time => OverlayValueType.Time,
      OverlayValueKind.Key => OverlayValueType.Key,
      OverlayValueKind.List => OverlayValueType.List,
      OverlayValueKind.Color => OverlayValueType.Color,
      OverlayValueKind.Bool => OverlayValueType.Bool,
      OverlayValueKind.Any => OverlayValueType.Any,
      OverlayValueKind.Compare => OverlayValueType.Compare,
      OverlayValueKind.Point => OverlayValueType.Point,
      OverlayValueKind.Image => OverlayValueType.Image,
      OverlayValueKind.Font => OverlayValueType.Font,
      _ => OverlayValueType.Text,
    };

  /// <summary>
  /// What slot <paramref name="slot"/> of <paramref name="function"/> takes,
  /// where the function gives <paramref name="place"/>.
  /// </summary>
  public static OverlayValueType SlotType(OverlayPiece function, int slot, OverlayValueType place)
  {
    OverlayFunctionSlot spec = OverlayFunctions.Of(function)?.SlotAt(slot);
    if (spec == null)
      return OverlayValueType.Any;
    switch (spec.Rule)
    {
      case OverlaySlotRule.Place:
        return place;
      case OverlaySlotRule.Comparable:
        return OverlayValueType.Comparable;
      case OverlaySlotRule.LikeSlot:
        OverlayValueType like =
          spec.Like >= 0 && spec.Like < function.Slots.Length
            ? TypeOf(function.Slots[spec.Like])
            : OverlayValueType.Any;
        return like == OverlayValueType.Any ? OverlayValueType.Comparable : like;
      default:
        return spec.Type;
    }
  }

  /// <summary>Whether slot <paramref name="slot"/> of <paramref name="function"/> may stay empty where it gives <paramref name="place"/>: an answer in a text's content.</summary>
  public static bool SlotMayBeEmpty(OverlayPiece function, int slot, OverlayValueType place) =>
    place == OverlayValueType.Any && OverlayFunctions.Of(function)?.IsAnswer(slot) == true;

  /// <summary>The live values a variable reads, in its slots too.</summary>
  public static OverlayValueMask Mask(OverlayVariable variable, int depth)
  {
    OverlayValueMask mask = OverlayValueMask.None;
    if (variable == null || depth > MaxDepth)
      return mask;
    for (int i = 0; i < variable.Count; i++)
    {
      OverlayPiece piece = variable[i];
      if (piece.Kind == OverlayPieceKind.Value)
        mask |= OverlayValueCatalog.Bit(piece.Value);
      else if (OverlayFunctions.Is(piece, OverlayFunctions.Changed))
        mask |= OverlayValueCatalog.Bit(OverlayValueId.MakeChanged);
      foreach (OverlayVariable slot in piece.Slots)
        mask |= Mask(slot, depth + 1);
    }
    return mask;
  }

  private static OverlayValueType TypeOf(OverlayPiece piece, int depth)
  {
    if (depth > MaxDepth)
      return OverlayValueType.Any;
    switch (piece.Kind)
    {
      case OverlayPieceKind.Number:
        return OverlayValueType.Number;
      case OverlayPieceKind.Text:
        return OverlayValueType.Text;
      case OverlayPieceKind.Color:
        return OverlayValueType.Color;
      case OverlayPieceKind.Bool:
        return OverlayValueType.Bool;
      case OverlayPieceKind.Compare:
        return OverlayValueType.Compare;
      case OverlayPieceKind.Point:
        return OverlayValueType.Point;
      case OverlayPieceKind.Image:
        return OverlayValueType.Image;
      case OverlayPieceKind.Font:
        return OverlayValueType.Font;
      case OverlayPieceKind.Time:
        return OverlayValueType.Time;
      case OverlayPieceKind.Key:
        return OverlayValueType.Key;
      case OverlayPieceKind.Value:
        return TypeOf(OverlayValueCatalog.Get(piece.Value));
      case OverlayPieceKind.Function:
        OverlayFunction function = OverlayFunctions.Of(piece);
        if (function == null)
          return OverlayValueType.Any;
        if (!function.FollowsPlace)
          return function.Gives;
        // What it gives is what its first answer that holds something gives.
        for (int s = 0; s < piece.Slots.Length; s++)
          if (function.IsAnswer(s) && !piece.Slots[s].IsEmpty)
            return TypeOf(piece.Slots[s], depth + 1);
        return OverlayValueType.Any;
      case OverlayPieceKind.Group:
        return TypeOf(piece.Slots[0], depth + 1);
      default:
        return OverlayValueType.Any;
    }
  }

  private static OverlayValueType TypeOf(OverlayVariable variable, int depth)
  {
    if (variable == null || variable.IsEmpty || depth > MaxDepth)
      return OverlayValueType.Any;
    int end = variable.SegmentEnd(0);
    if (end != variable.Count)
      return OverlayValueType.Any;
    return end > 1 ? OverlayValueType.Number : TypeOf(variable[0], depth);
  }

  private static OverlayTypeProblem Check(
    OverlayVariable variable,
    OverlayValueType needed,
    bool mayBeEmpty,
    OverlayPiece owner,
    int slot,
    int depth
  )
  {
    if (depth > MaxDepth)
      return new OverlayTypeProblem(OverlayTypeProblemKind.TooDeep, null, needed, OverlayValueType.Any, slot, owner);
    if (variable == null || variable.IsEmpty)
      return mayBeEmpty
        ? null
        : new OverlayTypeProblem(OverlayTypeProblemKind.Empty, null, needed, OverlayValueType.Any, slot, owner);
    for (int start = 0; start < variable.Count; )
    {
      if (variable[start].Kind == OverlayPieceKind.Operator)
        return new OverlayTypeProblem(
          OverlayTypeProblemKind.Dangling,
          variable[start],
          needed,
          OverlayValueType.Number,
          slot,
          owner
        );
      int end = variable.SegmentEnd(start);
      // Two values side by side only show as they are, which only Any takes.
      if (start > 0 && needed != OverlayValueType.Any)
        return new OverlayTypeProblem(
          OverlayTypeProblemKind.SideBySide,
          variable[start],
          needed,
          OverlayValueType.Any,
          slot,
          owner
        );
      if (end < variable.Count && variable[end].Kind == OverlayPieceKind.Operator)
        return new OverlayTypeProblem(
          OverlayTypeProblemKind.Dangling,
          variable[end],
          needed,
          OverlayValueType.Number,
          slot,
          owner
        );
      bool calculation = end - start > 1;
      // In a calculation every piece is a number; alone, a piece is what the field needs.
      OverlayValueType each = calculation ? OverlayValueType.Number : needed;
      for (int i = start; i < end; i += 2)
      {
        OverlayPiece piece = variable[i];
        OverlayTypeProblem inner = CheckPiece(piece, each, depth);
        if (inner != null)
          return inner.Owner != null
            ? inner
            : new OverlayTypeProblem(inner.Kind, inner.Piece, inner.Needed, inner.Found, slot, owner);
        OverlayValueType found = TypeOf(piece, depth);
        if (calculation && !IsNumber(found) && found != OverlayValueType.Any)
          return new OverlayTypeProblem(
            OverlayTypeProblemKind.NotNumber,
            piece,
            OverlayValueType.Number,
            found,
            slot,
            owner
          );
        if (!calculation && !Fits(needed, found))
          return new OverlayTypeProblem(OverlayTypeProblemKind.WrongType, piece, needed, found, slot, owner);
        // A sign, a point, an image or a font only goes where one is needed: a text shows none of them.
        if (
          (
            found == OverlayValueType.Compare
            || found == OverlayValueType.Point
            || found == OverlayValueType.Image
            || found == OverlayValueType.Font
          )
          && needed != found
          && needed != OverlayValueType.Comparable
          && !(found == OverlayValueType.Image && needed == OverlayValueType.Paint)
        )
          return new OverlayTypeProblem(OverlayTypeProblemKind.WrongType, piece, needed, found, slot, owner);
      }
      start = end;
    }
    return null;
  }

  // What is inside a piece: a function's slots, a group's variable.
  private static OverlayTypeProblem CheckPiece(OverlayPiece piece, OverlayValueType needed, int depth)
  {
    switch (piece.Kind)
    {
      // A key is there once one is pressed.
      case OverlayPieceKind.Key when string.IsNullOrEmpty(piece.Text):
        return new OverlayTypeProblem(OverlayTypeProblemKind.Empty, piece, needed, OverlayValueType.Key, -1, null);
      case OverlayPieceKind.Time when !OverlayTimes.TryParse(piece.Text, out _):
        return new OverlayTypeProblem(OverlayTypeProblemKind.Empty, piece, needed, OverlayValueType.Time, -1, null);
      case OverlayPieceKind.Function:
        return CheckFunction(piece, needed, depth);
      case OverlayPieceKind.Group:
        return Check(piece.Slots[0], needed, false, null, -1, depth + 1);
      // An image is there once one is picked.
      case OverlayPieceKind.Image when string.IsNullOrEmpty(piece.Text):
        return new OverlayTypeProblem(OverlayTypeProblemKind.Empty, piece, needed, OverlayValueType.Image, -1, null);
      default:
        return null;
    }
  }

  // Each slot as the function says; a comparison's sign must suit what it compares.
  private static OverlayTypeProblem CheckFunction(OverlayPiece piece, OverlayValueType needed, int depth)
  {
    OverlayFunction function = OverlayFunctions.Of(piece);
    if (function == null)
      return null;
    // Where the place takes words, any type the answers give shows; a sign or a point has none of its own.
    OverlayValueType place = function.FollowsPlace ? needed : function.Gives;
    for (int s = 0; s < piece.Slots.Length; s++)
    {
      OverlayValueType type = SlotType(piece, s, place);
      OverlayTypeProblem problem = Check(piece.Slots[s], type, SlotMayBeEmpty(piece, s, place), piece, s, depth + 1);
      if (problem != null)
        return problem;
    }
    if (function.Key is OverlayFunctions.Comparison or OverlayFunctions.If)
    {
      OverlayVariable sign = piece.Slots[OverlayFunctions.Sign];
      OverlayValueType compared = ComparisonType(piece);
      if (sign.Count == 1 && sign[0].Kind == OverlayPieceKind.Compare && !SignFits(sign[0].Op, compared))
        return new OverlayTypeProblem(
          OverlayTypeProblemKind.WrongType,
          sign[0],
          OverlayValueType.Compare,
          compared,
          OverlayFunctions.Sign,
          piece
        );
    }
    return null;
  }
}
