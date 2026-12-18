using System.Globalization;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;

namespace Element.Domain.Overlay.Variables;

/// <summary>
/// One piece of a variable: something typed or picked (a number, words, a
/// color, true or false, a comparison's sign, a point, an image, a font), an
/// operator, a live value, a function with its slots, or a variable inside
/// the variable. Pieces are changed in place while they are edited; copy one
/// with <see cref="Clone"/> to keep it.
/// </summary>
internal sealed class OverlayPiece
{
  private OverlayPiece(OverlayPieceKind kind) => Kind = kind;

  public OverlayPieceKind Kind { get; }

  /// <summary>A number as typed, words, a color's #RRGGBB, an image's file name, a font's key, or a function's key.</summary>
  public string Text { get; set; } = string.Empty;

  public OverlayValueId Value { get; set; }

  /// <summary>An operator (+ - * / ^) or a comparison's sign (&lt; ≤ = ≠ ≥ &gt; ~).</summary>
  public char Op { get; set; }

  public bool Bool { get; set; }

  /// <summary>A point of an element's box, or Auto.</summary>
  public OverlayGrowth Point { get; set; } = OverlayGrowth.Auto;

  /// <summary>
  /// How many decimals a value with decimals is read at here; -1 for as many
  /// as the value itself shows (<see cref="Values.OverlayValueNumbers"/>).
  /// </summary>
  public int Digits { get; set; } = -1;

  /// <summary>A function's slots, or a group's one; empty for the rest.</summary>
  public OverlayVariable[] Slots { get; private set; } = System.Array.Empty<OverlayVariable>();

  public static OverlayPiece NumberPiece(string typed) => new(OverlayPieceKind.Number) { Text = typed ?? "0" };

  public static OverlayPiece NumberPiece(double number) => NumberPiece(OverlayVariable.NumberText(number));

  public static OverlayPiece TextPiece(string words) => new(OverlayPieceKind.Text) { Text = words ?? string.Empty };

  public static OverlayPiece ColorPiece(string hex) =>
    new(OverlayPieceKind.Color) { Text = (hex ?? "#FFFFFF").ToUpperInvariant() };

  /// <summary>An image by its file name in the Images folder; empty while none is picked yet.</summary>
  public static OverlayPiece ImagePiece(string name) => new(OverlayPieceKind.Image) { Text = name ?? string.Empty };

  /// <summary>A font by its key; empty for the overlay's own font.</summary>
  public static OverlayPiece FontPiece(string key) => new(OverlayPieceKind.Font) { Text = key ?? string.Empty };

  public static OverlayPiece BoolPiece(bool value) => new(OverlayPieceKind.Bool) { Bool = value };

  public static OverlayPiece ComparePiece(char op) => new(OverlayPieceKind.Compare) { Op = op };

  public static OverlayPiece PointPiece(OverlayGrowth point) => new(OverlayPieceKind.Point) { Point = point };

  public static OverlayPiece OperatorPiece(char op) => new(OverlayPieceKind.Operator) { Op = op };

  public static OverlayPiece ValuePiece(OverlayValueId id) => new(OverlayPieceKind.Value) { Value = id };

  /// <summary>A value read at <paramref name="digits"/> decimals; -1 for as many as it shows.</summary>
  public static OverlayPiece ValuePiece(OverlayValueId id, int digits) =>
    new(OverlayPieceKind.Value) { Value = id, Digits = digits };

  /// <summary>The function <paramref name="key"/> with <paramref name="slots"/>.</summary>
  public static OverlayPiece FunctionPiece(string key, params OverlayVariable[] slots)
  {
    OverlayVariable[] own = new OverlayVariable[slots?.Length ?? 0];
    for (int i = 0; i < own.Length; i++)
      own[i] = slots[i] ?? new OverlayVariable();
    return new OverlayPiece(OverlayPieceKind.Function) { Text = key ?? string.Empty, Slots = own };
  }

  public static OverlayPiece GroupPiece(OverlayVariable inner) =>
    new(OverlayPieceKind.Group) { Slots = new[] { inner ?? new OverlayVariable() } };

  /// <summary>A time as typed: "14:30:00", "1:27", "0:00.250".</summary>
  public static OverlayPiece TimePiece(string typed) => new(OverlayPieceKind.Time) { Text = typed ?? "0:00" };

  /// <summary>A key by its Unity key name; empty while it waits for one to be pressed.</summary>
  public static OverlayPiece KeyPiece(string name) => new(OverlayPieceKind.Key) { Text = name ?? string.Empty };



  /// <summary>A function's slot <paramref name="index"/> joins at <paramref name="index"/>, an empty one.</summary>
  public void InsertSlot(int index, OverlayVariable slot = null)
  {
    index = System.Math.Max(0, System.Math.Min(Slots.Length, index));
    OverlayVariable[] slots = new OverlayVariable[Slots.Length + 1];
    for (int i = 0, j = 0; i < slots.Length; i++)
      slots[i] = i == index ? slot ?? new OverlayVariable() : Slots[j++];
    Slots = slots;
  }

  /// <summary>A function's slot <paramref name="index"/> goes, with what it holds.</summary>
  public void RemoveSlot(int index)
  {
    if (index < 0 || index >= Slots.Length)
      return;
    OverlayVariable[] slots = new OverlayVariable[Slots.Length - 1];
    for (int i = 0, j = 0; i < Slots.Length; i++)
      if (i != index)
        slots[j++] = Slots[i];
    Slots = slots;
  }

  /// <summary>Something worked out: everything but an operator.</summary>
  public bool IsOperand => Kind != OverlayPieceKind.Operator;

  /// <summary>The highlight color itself: not a storage or another value that gives a color.</summary>
  public bool IsHighlightColor => Kind == OverlayPieceKind.Value && Value == OverlayValueId.HighlightColor;

  /// <summary>A color a color setting holds by itself: one picked by hand, or the highlight color.</summary>
  public bool IsOwnColor => Kind == OverlayPieceKind.Color || IsHighlightColor;

  /// <summary>A number typed so far that counts: not empty, a lone "-" or ".".</summary>
  public bool HasNumber => Kind == OverlayPieceKind.Number && TryNumber(Text, out _);

  public double NumberValue => TryNumber(Text, out double number) ? number : 0;

  public OverlayPiece Clone()
  {
    OverlayPiece copy = new(Kind)
    {
      Text = Text,
      Value = Value,
      Op = Op,
      Bool = Bool,
      Point = Point,
      Digits = Digits,
    };
    if (Slots.Length > 0)
    {
      copy.Slots = new OverlayVariable[Slots.Length];
      for (int i = 0; i < Slots.Length; i++)
        copy.Slots[i] = Slots[i].Clone();
    }
    return copy;
  }

  public bool SameAs(OverlayPiece other)
  {
    if (
      other == null
      || Kind != other.Kind
      || Text != other.Text
      || Value != other.Value
      || Op != other.Op
      || Bool != other.Bool
      || Point != other.Point
      || Digits != other.Digits
    )
      return false;
    if (Slots.Length != other.Slots.Length)
      return false;
    for (int i = 0; i < Slots.Length; i++)
      if (!Slots[i].SameAs(other.Slots[i]))
        return false;
    return true;
  }

  internal static bool TryNumber(string text, out double number)
  {
    number = 0;
    if (string.IsNullOrEmpty(text) || text == "-" || text == ".")
      return false;
    return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
      && !double.IsNaN(number)
      && !double.IsInfinity(number);
  }
}
