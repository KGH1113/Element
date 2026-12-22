using System.Collections.Generic;
using System.Text;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Gradient;

namespace Element.Domain.Overlay.Variables;

/// <summary>
/// One value worked out and kept, of any type: what a storage holds, an item
/// of a list, the keys held down. It is filled in place and reused, so
/// keeping a value that changes every frame allocates nothing; only an
/// image, a font or a key that changes to another name makes a new piece.
/// </summary>
internal sealed class OverlayDatum
{
  private readonly List<OverlayDatum> _items = new();
  private OverlayPiece _piece;
  private string _text;

  /// <summary>What it holds; <see cref="OverlayValueType.Any"/> while it holds nothing.</summary>
  public OverlayValueType Type { get; private set; } = OverlayValueType.Any;

  public bool Has => Type != OverlayValueType.Any;

  /// <summary>A number, or a time's seconds.</summary>
  public double Number { get; private set; }

  public bool Bool { get; private set; }

  public OverlayRgba Rgba { get; private set; }

  public OverlayGrowth Point { get; private set; }

  // Keep the same enum spelling in both the saved snapshot and the displayed list.
  public string PointName =>
    Point switch
    {
      OverlayGrowth.Auto => nameof(OverlayGrowth.Auto),
      OverlayGrowth.TopLeft => nameof(OverlayGrowth.TopLeft),
      OverlayGrowth.Top => nameof(OverlayGrowth.Top),
      OverlayGrowth.TopRight => nameof(OverlayGrowth.TopRight),
      OverlayGrowth.Left => nameof(OverlayGrowth.Left),
      OverlayGrowth.Center => nameof(OverlayGrowth.Center),
      OverlayGrowth.Right => nameof(OverlayGrowth.Right),
      OverlayGrowth.BottomLeft => nameof(OverlayGrowth.BottomLeft),
      OverlayGrowth.Bottom => nameof(OverlayGrowth.Bottom),
      OverlayGrowth.BottomRight => nameof(OverlayGrowth.BottomRight),
      _ => Point.ToString(),
    };

  /// <summary>Words; an image's file name, a font's key or a key's Unity name.</summary>
  public StringBuilder Words { get; } = new(16);

  /// <summary>Use the original literal or key name when an immutable string is needed.</summary>
  public string Text
  {
    get
    {
      if (_text == null || !SameExact(Words, _text))
        _text = Words.ToString();
      return _text;
    }
  }

  /// <summary>How many items a list holds.</summary>
  public int Count { get; private set; }

  public OverlayDatum Item(int index) => _items[index];

  public void Clear()
  {
    Type = OverlayValueType.Any;
    Count = 0;
    _text = null;
    Words.Clear();
  }

  public void SetNumber(double number, bool time = false)
  {
    Clear();
    Type = time ? OverlayValueType.Time : OverlayValueType.Number;
    Number = number;
  }

  public void SetBool(bool value)
  {
    Clear();
    Type = OverlayValueType.Bool;
    Bool = value;
  }

  public void SetColor(OverlayRgba color)
  {
    Clear();
    Type = OverlayValueType.Color;
    Rgba = color;
  }

  public void SetPoint(OverlayGrowth point)
  {
    Clear();
    Type = OverlayValueType.Point;
    Point = point;
  }

  /// <summary>Words, or the name an image, a font or a key goes by (<paramref name="type"/>).</summary>
  public void SetWords(OverlayValueType type, StringBuilder words)
  {
    Clear();
    Type = type;
    Words.Append(words);
  }

  public void SetWords(OverlayValueType type, string words)
  {
    Clear();
    Type = type;
    _text = words;
    Words.Append(words);
  }

  /// <summary>Makes it an empty list; items go in with <see cref="AddItem"/>.</summary>
  public void SetList()
  {
    Clear();
    Type = OverlayValueType.List;
  }

  /// <summary>A new item at the end of the list, empty; items are reused, not made again.</summary>
  public OverlayDatum AddItem()
  {
    if (Count == _items.Count)
      _items.Add(new OverlayDatum());
    OverlayDatum item = _items[Count++];
    item.Clear();
    return item;
  }

  public void CopyFrom(OverlayDatum other)
  {
    if (ReferenceEquals(this, other))
      return;
    Clear();
    if (other == null || !other.Has)
      return;
    Type = other.Type;
    Number = other.Number;
    Bool = other.Bool;
    Rgba = other.Rgba;
    Point = other.Point;
    _text = other._text;
    Words.Append(other.Words);
    for (int i = 0; i < other.Count; i++)
      AddItem().CopyFrom(other._items[i]);
  }

  /// <summary>
  /// The same value: the same type and contents, items in the same order.
  /// Words and names count as the same regardless of case and of spaces at
  /// their ends when <paramref name="loose"/>, as a comparison sees them.
  /// </summary>
  public bool SameAs(OverlayDatum other, bool loose = false)
  {
    if (other == null || Type != other.Type)
      return false;
    switch (Type)
    {
      case OverlayValueType.Any:
        return true;
      case OverlayValueType.Number:
      case OverlayValueType.Time:
        return loose ? OverlayVariableEvaluator.Holds('=', Number, other.Number) : Number == other.Number;
      case OverlayValueType.Bool:
        return Bool == other.Bool;
      case OverlayValueType.Color:
        return Functions.OverlayColorMath.Same(Rgba, other.Rgba);
      case OverlayValueType.Point:
        return Point == other.Point;
      case OverlayValueType.List:
        if (Count != other.Count)
          return false;
        for (int i = 0; i < Count; i++)
          if (!_items[i].SameAs(other._items[i], loose))
            return false;
        return true;
      default:
        return loose ? SameLoose(Words, other.Words) : SameExact(Words, other.Words);
    }
  }

  /// <summary>Whether the list holds an item that is <paramref name="value"/>, as a comparison sees it.</summary>
  public bool Holds(OverlayDatum value)
  {
    for (int i = 0; i < Count; i++)
      if (ItemIs(i, value))
        return true;
    return false;
  }

  /// <summary>Whether the list's item <paramref name="index"/> is <paramref name="value"/>, as a comparison sees it.</summary>
  public bool ItemIs(int index, OverlayDatum value) =>
    Type == OverlayValueType.List
    && value != null
    && value.Has
    && index >= 0
    && index < Count
    && (_items[index].SameAs(value, true) || SameNumbers(_items[index], value));

  /// <summary>
  /// A piece standing for what it holds, for places that read pieces (an
  /// image, a font, a point, a key, a picked color). Kept between reads; a
  /// new one is made only when the name it stands for changes.
  /// </summary>
  public OverlayPiece Piece
  {
    get
    {
      switch (Type)
      {
        case OverlayValueType.Image:
          if (_piece == null || _piece.Kind != OverlayPieceKind.Image || !SameExact(Words, _piece.Text))
            _piece = OverlayPiece.ImagePiece(Text);
          return _piece;
        case OverlayValueType.Font:
          if (_piece == null || _piece.Kind != OverlayPieceKind.Font || !SameExact(Words, _piece.Text))
            _piece = OverlayPiece.FontPiece(Text);
          return _piece;
        case OverlayValueType.Key:
          if (_piece == null || _piece.Kind != OverlayPieceKind.Key || !SameExact(Words, _piece.Text))
            _piece = OverlayPiece.KeyPiece(Text);
          return _piece;
        case OverlayValueType.Point:
          if (_piece == null || _piece.Kind != OverlayPieceKind.Point)
            _piece = OverlayPiece.PointPiece(Point);
          _piece.Point = Point;
          return _piece;
        case OverlayValueType.Color:
          string hex = Rgba.ToHex();
          if (_piece == null || _piece.Kind != OverlayPieceKind.Color || _piece.Text != hex)
            _piece = OverlayPiece.ColorPiece(hex);
          return _piece;
        default:
          return null;
      }
    }
  }

  // A number and a time are both seconds or plain numbers: a list of numbers holds a time of the same count.
  private static bool SameNumbers(OverlayDatum a, OverlayDatum b) =>
    (a.Type is OverlayValueType.Number or OverlayValueType.Time)
    && (b.Type is OverlayValueType.Number or OverlayValueType.Time)
    && OverlayVariableEvaluator.Holds('=', a.Number, b.Number);

  private static bool SameExact(StringBuilder a, StringBuilder b)
  {
    if (a.Length != b.Length)
      return false;
    for (int i = 0; i < a.Length; i++)
      if (a[i] != b[i])
        return false;
    return true;
  }

  private static bool SameExact(StringBuilder a, string b)
  {
    b ??= string.Empty;
    if (a.Length != b.Length)
      return false;
    for (int i = 0; i < a.Length; i++)
      if (a[i] != b[i])
        return false;
    return true;
  }

  // As a comparison sees words: case and spaces at the ends don't count, and − is -.
  internal static bool SameLoose(StringBuilder a, StringBuilder b)
  {
    Trim(a, out int aStart, out int aEnd);
    Trim(b, out int bStart, out int bEnd);
    if (aEnd - aStart != bEnd - bStart)
      return false;
    for (int i = 0; i < aEnd - aStart; i++)
      if (Fold(a[aStart + i]) != Fold(b[bStart + i]))
        return false;
    return true;
  }

  private static char Fold(char c) => c == '−' ? '-' : char.ToUpperInvariant(c);

  private static void Trim(StringBuilder words, out int start, out int end)
  {
    start = 0;
    end = words.Length;
    while (start < end && char.IsWhiteSpace(words[start]))
      start++;
    while (end > start && char.IsWhiteSpace(words[end - 1]))
      end--;
  }
}
