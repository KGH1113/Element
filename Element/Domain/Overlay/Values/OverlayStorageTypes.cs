using Element.Configuration.Overlay;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Variables;

namespace Element.Domain.Overlay.Values;

/// <summary>
/// What a storage can hold: a number, words, true or false, a color, a time,
/// a key or a list. A storage keeps its type by name; one kept without (made
/// before types were picked) takes the type of its first value.
/// </summary>
internal static class OverlayStorageTypes
{
  /// <summary>The types a storage can be made as, in the order they are offered.</summary>
  public static readonly OverlayValueType[] Offered =
  {
    OverlayValueType.Number,
    OverlayValueType.Text,
    OverlayValueType.Bool,
    OverlayValueType.Color,
    OverlayValueType.Time,
    OverlayValueType.Key,
    OverlayValueType.List,
  };

  /// <summary>What <paramref name="storage"/> holds.</summary>
  public static OverlayValueType Of(OverlayStorageSettings storage)
  {
    if (storage == null)
      return OverlayValueType.Number;
    if (TryParse(storage.Type, out OverlayValueType kept))
      return kept;
    OverlayValueType first = OverlayVariableTypes.TypeOf(OverlayVariable.Parse(storage.Initial ?? ""));
    foreach (OverlayValueType offered in Offered)
      if (offered == first)
        return first;
    return OverlayValueType.Number;
  }

  /// <summary>How <paramref name="type"/> is kept in a storage's settings.</summary>
  public static string Name(OverlayValueType type) =>
    type switch
    {
      OverlayValueType.Text => "text",
      OverlayValueType.Bool => "bool",
      OverlayValueType.Color => "color",
      OverlayValueType.Time => "time",
      OverlayValueType.Key => "key",
      OverlayValueType.List => "list",
      _ => "number",
    };

  public static bool TryParse(string name, out OverlayValueType type)
  {
    type = name switch
    {
      "number" => OverlayValueType.Number,
      "text" => OverlayValueType.Text,
      "bool" => OverlayValueType.Bool,
      "color" => OverlayValueType.Color,
      "time" => OverlayValueType.Time,
      "key" => OverlayValueType.Key,
      "list" => OverlayValueType.List,
      _ => OverlayValueType.Any,
    };
    return type != OverlayValueType.Any;
  }

  /// <summary>
  /// The first value a new storage of <paramref name="type"/> starts with: 0,
  /// no words, false, white, 0:00, a key still to press, an empty list.
  /// </summary>
  public static string Initial(OverlayValueType type) =>
    type switch
    {
      OverlayValueType.Number => new OverlayVariable(OverlayPiece.NumberPiece(0)).Serialize(),
      OverlayValueType.Bool => new OverlayVariable(OverlayPiece.BoolPiece(false)).Serialize(),
      OverlayValueType.Color => new OverlayVariable(OverlayPiece.ColorPiece("#FFFFFF")).Serialize(),
      OverlayValueType.Time => new OverlayVariable(OverlayPiece.TimePiece("0:00")).Serialize(),
      OverlayValueType.List => new OverlayVariable(OverlayPiece.FunctionPiece(OverlayFunctions.Items)).Serialize(),
      _ => string.Empty,
    };
}
