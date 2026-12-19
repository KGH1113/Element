using System.Globalization;
using System.Text;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;

namespace Element.Presentation.Overlay.Values;

/// <summary>
/// An "이전 값" piece: what its input was before it last became something
/// else. Until the input first changes, it is what the input is now. It keeps
/// one value more than the input and makes a new answer only when the input
/// changes.
/// </summary>
internal sealed class PreviousWatch
{
  private readonly OverlayVariable _input;
  private readonly OverlayDatum _last = new();
  private readonly OverlayDatum _now = new();
  private readonly OverlayDatum _before = new();
  private readonly OverlayPiece _single;
  private readonly OverlayValueDefinition _value;
  private readonly StringBuilder _written = new(16);
  private OverlayVariable _answer;
  private bool _stale = true;
  private int _settles = int.MinValue;

  public PreviousWatch(OverlayVariable input)
  {
    _input = input;
    // One value with decimals of its own is written the same way, zeros kept, so a text keeps its width.
    if (input != null && input.IsSingleValue(out OverlayValueId id))
    {
      OverlayValueDefinition value = OverlayValueCatalog.Get(id);
      if (OverlayValueNumbers.HasOwnDigits(input[0], value))
      {
        _single = input[0];
        _value = value;
      }
    }
  }

  /// <summary>What the input was, after a look at it now; null while it has no data.</summary>
  public OverlayVariable Read(IOverlayNumberSource source, int settles)
  {
    if (settles != _settles)
      Start(source, settles);
    else
      See(source);
    return Answer;
  }

  /// <summary>A level started or started again: what the input is now is also what it was.</summary>
  public void Start(IOverlayNumberSource source, int settles)
  {
    _settles = settles;
    Take(source, _last);
    _before.CopyFrom(_last);
    _stale = true;
  }

  /// <summary>Looks at the input: when it became something else, what it was is kept.</summary>
  public void See(IOverlayNumberSource source)
  {
    Take(source, _now);
    if (_now.SameAs(_last))
      return;
    // Its first data: nothing came before it yet.
    _before.CopyFrom(_last.Has ? _last : _now);
    _last.CopyFrom(_now);
    _stale = true;
  }

  /// <summary>What the input was when it was last seen; null while it has no data.</summary>
  public OverlayVariable Answer
  {
    get
    {
      if (_stale)
      {
        OverlayPiece piece = PieceOf(_before);
        _answer = piece != null ? new OverlayVariable(piece) : null;
        _stale = false;
      }
      return _answer;
    }
  }

  private void Take(IOverlayNumberSource source, OverlayDatum into)
  {
    if (!OverlayVariableEvaluator.TryDatum(_input, source, into))
      into.Clear();
  }

  // An item is written whole: a number with every digit it has.
  private static OverlayPiece ItemOf(OverlayDatum item) =>
    item.Type switch
    {
      OverlayValueType.Number => OverlayPiece.NumberPiece(item.Number.ToString("R", CultureInfo.InvariantCulture)),
      OverlayValueType.Time => OverlayPiece.TimePiece(item.Number.ToString("0.#########", CultureInfo.InvariantCulture)),
      OverlayValueType.Text => OverlayPiece.TextPiece(item.Words.ToString()),
      OverlayValueType.Bool => OverlayPiece.BoolPiece(item.Bool),
      OverlayValueType.Any => null,
      _ => item.Piece?.Clone(),
    };

  private OverlayPiece PieceOf(OverlayDatum datum)
  {
    switch (datum.Type)
    {
      case OverlayValueType.Number when _single != null:
      {
        int digits = OverlayValueNumbers.DigitsOf(_single, _value);
        long scaled = OverlayValueNumbers.Scaled(datum.Number, digits, _value.Rounding);
        return OverlayPiece.NumberPiece(_written.Clear().AppendScaled(scaled, digits, true).ToString());
      }
      // Every digit it has, so it is compared exactly.
      case OverlayValueType.Number:
        return OverlayPiece.NumberPiece(datum.Number.ToString("R", CultureInfo.InvariantCulture));
      // A time typed as its seconds alone, decimals kept.
      case OverlayValueType.Time when datum.Number >= 0:
        return OverlayPiece.TimePiece(datum.Number.ToString("0.#########", CultureInfo.InvariantCulture));
      case OverlayValueType.Time:
        return OverlayPiece.NumberPiece(datum.Number);
      case OverlayValueType.Text:
        return OverlayPiece.TextPiece(datum.Words.ToString());
      case OverlayValueType.Bool:
        return OverlayPiece.BoolPiece(datum.Bool);
      // A list is written as one made by hand, its items in order.
      case OverlayValueType.List:
      {
        var items = new OverlayVariable[datum.Count];
        for (int i = 0; i < items.Length; i++)
        {
          OverlayPiece item = ItemOf(datum.Item(i));
          items[i] = item != null ? new OverlayVariable(item) : new OverlayVariable();
        }
        return OverlayPiece.FunctionPiece(OverlayFunctions.Items, items);
      }
      default:
        // A color, an image, a font, a key or a point.
        return datum.Piece?.Clone();
    }
  }
}
