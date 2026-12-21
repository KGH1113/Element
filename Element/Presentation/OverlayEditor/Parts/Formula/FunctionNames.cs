using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.Parts.Formula;

/// <summary>What the dock calls functions, their slots and a comparison, in the language shown.</summary>
internal static class FunctionNames
{
  /// <summary>A function's name: "범위 제한".</summary>
  public static string Name(OverlayFunction function) => function == null ? "" : L(function.Korean, function.English);

  /// <summary>
  /// What a function is called where it stands: digits by that name, as on
  /// its card, whichever way it rounds (the ways are its input method's
  /// keys); any other function by its own name.
  /// </summary>
  public static string Title(OverlayFunction function)
  {
    if (function == null)
      return "";
    if (function.Family == OverlayFunctions.Round)
    {
      OverlayValueDefinition maker = OverlayValueCatalog.Get(OverlayValueId.MakeRound);
      return L(maker.KoreanName, maker.EnglishName);
    }
    return Name(function);
  }

  /// <summary>
  /// What a function piece says on its pill: its name, a comparison list
  /// how many comparisons it holds, a comparison what it compares.
  /// </summary>
  public static string Label(OverlayPiece piece)
  {
    OverlayFunction function = OverlayFunctions.Of(piece);
    if (function == null)
      return "";
    if (OverlayFunctions.IsList(piece))
    {
      // A list of filled comparisons says its first; one still being filled, how many it holds.
      OverlayPiece first = piece.Slots.Length > 0 && piece.Slots[0].Count == 1 ? piece.Slots[0][0] : null;
      bool filled =
        OverlayFunctions.Is(first, OverlayFunctions.Comparison)
        && !first.Slots[OverlayFunctions.Left].IsEmpty
        && !first.Slots[OverlayFunctions.Right].IsEmpty;
      if (!filled)
        return L(
          "비교 " + piece.Slots.Length + "개",
          piece.Slots.Length + (piece.Slots.Length == 1 ? " comparison" : " comparisons")
        );
      string more = piece.Slots.Length > 1 ? L(" 외 " + (piece.Slots.Length - 1), " +" + (piece.Slots.Length - 1)) : "";
      return Comparison(first) + more;
    }
    if (function.Key == OverlayFunctions.Comparison)
      return Comparison(piece);
    return Title(function);
  }

  /// <summary>What slot <paramref name="slot"/> of <paramref name="owner"/> is called: "최대", "이면".</summary>
  public static string SlotName(OverlayPiece owner, int slot)
  {
    if (owner == null || owner.Kind == OverlayPieceKind.Group)
      return L("묶음", "Group");
    OverlayFunctionSlot spec = OverlayFunctions.Of(owner)?.SlotAt(slot);
    return spec == null ? "" : L(spec.Korean, spec.English);
  }

  /// <summary>A comparison in a few words: "콤보 ≥ 100".</summary>
  public static string Comparison(OverlayPiece comparison)
  {
    if (comparison == null || comparison.Slots.Length != 3)
      return L("비교", "Comparison");
    string left = Brief(comparison.Slots[OverlayFunctions.Left]),
      right = Brief(comparison.Slots[OverlayFunctions.Right]);
    OverlayVariable sign = comparison.Slots[OverlayFunctions.Sign];
    string shown = sign.Count == 1 && sign[0].Kind == OverlayPieceKind.Compare ? Sign(sign[0].Op) : "?";
    return (left.Length == 0 ? "…" : left) + " " + shown + " " + (right.Length == 0 ? "…" : right);
  }

  /// <summary>A comparison's sign as it reads: ≤, ≠, "포함" for contains.</summary>
  public static string Sign(char op) => op == '~' ? L("포함", "contains") : OverlayVariable.Symbol(op).ToString();

  // The first piece of a variable in a word or two.
  private static string Brief(OverlayVariable variable)
  {
    if (variable == null || variable.IsEmpty)
      return "";
    OverlayPiece first = variable[0];
    string word = first.Kind switch
    {
      OverlayPieceKind.Value => ValueSectionNames.ValueName(OverlayValueCatalog.Get(first.Value)),
      OverlayPieceKind.Text => "“" + first.Text + "”",
      OverlayPieceKind.Number => first.Text.Replace('-', '−'),
      OverlayPieceKind.Function => Label(first),
      OverlayPieceKind.Bool => first.Bool ? L("참", "true") : L("거짓", "false"),
      _ => first.Text,
    };
    return variable.Count > 1 ? word + "…" : word;
  }
}
