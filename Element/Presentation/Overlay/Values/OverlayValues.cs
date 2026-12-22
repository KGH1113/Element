using System.Text;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Text;
using UnityEngine;

namespace Element.Presentation.Overlay.Values;

/// <summary>
/// The latest text and number of every value. Features write here; elements
/// that use a value redraw only when it changed. Setting an unchanged value
/// costs no allocation and redraws nothing.
/// </summary>
internal sealed class OverlayValues
  : IOverlayNumberSource,
    IOverlayTextSource,
    IOverlayDatumSource,
    IOverlayChangeSource
{
  // Room for every value the catalog can hold, so values other mods add
  // later never resize these.
  private readonly StringBuilder[] _text = new StringBuilder[OverlayValueCatalog.Capacity];
  private readonly double[] _number = new double[OverlayValueCatalog.Capacity];
  private readonly bool[] _has = new bool[OverlayValueCatalog.Capacity];
  private readonly long[] _stamp = new long[OverlayValueCatalog.Capacity];

  // A value with decimals as last set, at the most decimals any place reads it: it changed only when this did.
  private readonly long[] _finest = new long[OverlayValueCatalog.Capacity];
  private readonly StringBuilder _written = new(32);

  // Values a number or words can't hold (the keys held down, a storage of any type), kept whole; made on first use.
  private readonly OverlayDatum[] _datum = new OverlayDatum[OverlayValueCatalog.Capacity];
  private OverlayValueMask _dirty;
  private long _stampNow;
  private readonly System.Runtime.CompilerServices.ConditionalWeakTable<OverlayPiece, ChangeWatch> _changes = new();
  private readonly System.Runtime.CompilerServices.ConditionalWeakTable<OverlayPiece, PreviousWatch> _previous = new();
  private bool _pulse;
  private int _frame;

  public OverlayValues()
  {
    for (int i = 0; i < _text.Length; i++)
      _text[i] = new StringBuilder(32);
    WithSamples = new SampleNumbers(this);
  }

  /// <summary>Live numbers, falling back to each value's example for the editor.</summary>
  public IOverlayNumberSource WithSamples { get; }

  /// <summary>
  /// Advances on every change. With <see cref="ChangedSince"/> a second
  /// reader, such as an open editor, sees what changed without taking the
  /// canvas's changes.
  /// </summary>
  public long Stamp => _stampNow;

  /// <summary>The values changed after <paramref name="stamp"/>.</summary>
  public OverlayValueMask ChangedSince(long stamp)
  {
    if (stamp >= _stampNow)
      return OverlayValueMask.None;
    OverlayValueMask changed = OverlayValueMask.None;
    int count = System.Math.Min(_stamp.Length, OverlayValueCatalog.Count);
    for (int i = 0; i < count; i++)
      if (_stamp[i] > stamp)
        changed |= OverlayValueCatalog.Bit((OverlayValueId)i);
    return changed;
  }

  /// <summary>
  /// Advances when a level starts or restarts. Values set then are a fresh
  /// start, not a change: animated values take them without growing.
  /// </summary>
  public int Settles { get; private set; }

  // Time-dependent formulas need the fractional value on every frame.
  // The HH:MM:SS text changes at most once a second.
  public void SetClock(double seconds)
  {
    const int slot = (int)OverlayValueId.Clock;
    if (_has[slot] && _number[slot] == seconds)
      return;
    if (!_has[slot] || System.Math.Floor(_number[slot]) != System.Math.Floor(seconds))
      _text[slot].Clear().AppendClock(seconds);
    _number[slot] = seconds;
    _has[slot] = true;
    Changed(OverlayValueId.Clock);
  }

  /// <summary>A number as shown (<paramref name="value"/>) and as calculated with (<paramref name="number"/>).</summary>
  public void Set(OverlayValueId id, StringBuilder value, double number)
  {
    StringBuilder current = _text[(int)id];
    if (_has[(int)id] && Same(current, value) && _number[(int)id] == number)
      return;
    current.Clear().Append(value);
    _number[(int)id] = number;
    _has[(int)id] = true;
    Changed(id);
  }

  /// <summary>
  /// A value with decimals, whole (<paramref name="raw"/>): it is written as
  /// the overlay shows it (its own decimals, cut the game's way), and kept
  /// whole for places that read it at more or fewer. It changes when it does
  /// at the most decimals a place may read, not at every tiny step.
  /// </summary>
  public void SetNumber(OverlayValueId id, double raw)
  {
    OverlayValueDefinition value = OverlayValueCatalog.Get(id);
    long finest = OverlayValueNumbers.Scaled(raw, value.MostDigits, value.Rounding);
    if (_has[(int)id] && _finest[(int)id] == finest && !double.IsNaN(_number[(int)id]))
      return;
    _finest[(int)id] = finest;
    _written.Clear().AppendScaled(OverlayValueNumbers.Scaled(raw, value.Digits, value.Rounding), value.Digits, false);
    Set(id, _written, raw);
  }

  /// <summary>Words such as the song title; they have no number.</summary>
  public void Set(OverlayValueId id, string value)
  {
    StringBuilder current = _text[(int)id];
    if (_has[(int)id] && Same(current, value))
      return;
    current.Clear().Append(value);
    _number[(int)id] = double.NaN;
    _has[(int)id] = true;
    Changed(id);
  }

  public void Clear(OverlayValueId id)
  {
    if (!_has[(int)id])
      return;
    _has[(int)id] = false;
    _text[(int)id].Clear();
    _datum[(int)id]?.Clear();
    Changed(id);
  }

  /// <summary>
  /// A value of any type, kept whole (<paramref name="value"/>), with what it
  /// shows in a text (<paramref name="shown"/>) and its number for
  /// calculations (NaN for none). Unchanged, it costs no allocation and
  /// redraws nothing.
  /// </summary>
  public void SetDatum(OverlayValueId id, OverlayDatum value, StringBuilder shown, double number)
  {
    OverlayDatum kept = _datum[(int)id] ??= new OverlayDatum();
    if (
      _has[(int)id]
      && kept.SameAs(value)
      && Same(_text[(int)id], shown)
      && (_number[(int)id] == number || (double.IsNaN(number) && double.IsNaN(_number[(int)id])))
    )
      return;
    kept.CopyFrom(value);
    _text[(int)id].Clear().Append(shown);
    _number[(int)id] = number;
    _has[(int)id] = true;
    Changed(id);
  }

  public bool TryGetDatum(OverlayValueId id, out OverlayDatum datum)
  {
    datum = _datum[(int)id];
    return _has[(int)id] && datum != null && datum.Has;
  }

  /// <summary>When value <paramref name="id"/> last changed, on the scale of <see cref="Stamp"/>; 0 for never.</summary>
  public long StampOf(OverlayValueId id) => _stamp[(int)id];

  public void AppendKey(string name, StringBuilder output) => output.Append(OverlayKeyLabels.Label(name));

  private void Changed(OverlayValueId id)
  {
    _dirty |= OverlayValueCatalog.Bit(id);
    _stamp[(int)id] = ++_stampNow;
  }

  public bool TryGetNumber(OverlayValueId id, out double number)
  {
    number = _number[(int)id];
    return _has[(int)id] && !double.IsNaN(number);
  }

  public void Settle() => Settles++;

  /// <summary>Appends what value <paramref name="id"/> reads as words now: what the overlay shows for it.</summary>
  public bool TryAppendText(OverlayValueId id, StringBuilder output)
  {
    if (!_has[(int)id])
      return false;
    output.Append(_text[(int)id]);
    return true;
  }

  /// <summary>The highlight color now, for functions that mix or compare it.</summary>
  public Domain.Overlay.Gradient.OverlayRgba Highlight => Rgba(Ui.Theme.UiTheme.Accent);

  private static Domain.Overlay.Gradient.OverlayRgba Rgba(Color color) => new(color.r, color.g, color.b, 1);

  public bool TryGet(OverlayValueId id, out StringBuilder value)
  {
    value = _text[(int)id];
    return _has[(int)id];
  }

  // Compiled expressions retain their own baseline. Weak keys allow a
  // replaced formula or a closed preview to disappear without unregistering.
  public bool JustChanged(OverlayPiece piece)
  {
    if (piece.Slots.Length != 1)
      return false;
    if (!_changes.TryGetValue(piece, out ChangeWatch watch))
    {
      watch = new ChangeWatch(piece.Slots[0]);
      _changes.Add(piece, watch);
    }
    bool changed = watch.Read(this, _frame);
    _pulse |= changed;
    return changed;
  }

  // Like a change, each formula keeps its own: it looks at its input each time it is read.
  public OverlayVariable Previous(OverlayPiece piece)
  {
    if (piece.Slots.Length != 1)
      return null;
    if (!_previous.TryGetValue(piece, out PreviousWatch watch))
    {
      watch = new PreviousWatch(piece.Slots[0]);
      _previous.Add(piece, watch);
    }
    return watch.Read(this, Settles);
  }

  /// <summary>The values changed since the last call.</summary>
  public OverlayValueMask TakeChanges()
  {
    _frame++;
    if (_pulse)
    {
      // Redraw the falling edge even when the watched input is now still.
      _pulse = false;
      Changed(OverlayValueId.MakeChanged);
    }
    OverlayValueMask changes = _dirty;
    _dirty = OverlayValueMask.None;
    return changes;
  }

  /// <summary>
  /// An example for the editor while the game has no live value. A value whose
  /// mod is missing or off shows its name in brackets, so it can still be
  /// found, selected and deleted; the overlay itself shows nothing there.
  /// </summary>
  public static void AppendSample(StringBuilder output, OverlayValueId id)
  {
    OverlayLabels labels = OverlayLocalization.Get(RDString.language);
    switch (id)
    {
      case OverlayValueId.ProgressLabel:
        output.Append(labels.Progress);
        break;
      case OverlayValueId.AccuracyLabel:
        output.Append(labels.XAccuracy);
        break;
      case OverlayValueId.TimeLabel:
        output.Append(labels.MusicTime);
        break;
      default:
        OverlayValueDefinition value = OverlayValueCatalog.Get(id);
        if (value.Available)
        {
          output.Append(value.Sample);
          break;
        }
        output.Append('[');
        OverlayTextComposer.AppendLiteral(
          output,
          value.IsStorage ? StorageNames.Of(value)
            : RDString.language == SystemLanguage.Korean ? value.KoreanName
            : value.EnglishName
        );
        output.Append(']');
        break;
    }
  }

  private sealed class SampleNumbers
    : IOverlayNumberSource,
      IOverlayTextSource,
      IOverlayDatumSource,
      IOverlayChangeSource
  {
    private readonly OverlayValues _live;
    private readonly OverlayDatum _keys = new();

    public bool JustChanged(OverlayPiece piece) => _live.JustChanged(piece);

    // The editor's examples stand still: what it was is what it is.
    public OverlayVariable Previous(OverlayPiece piece) => piece.Slots.Length == 1 ? piece.Slots[0] : null;

    public SampleNumbers(OverlayValues live)
    {
      _live = live;
      // The keys held down, as the editor shows them while no level plays.
      _keys.SetList();
      _keys.AddItem().SetWords(OverlayValueType.Key, "D");
      _keys.AddItem().SetWords(OverlayValueType.Key, "K");
    }

    // No key held reads nothing, as a value without data: its example shows instead.
    public bool TryGetDatum(OverlayValueId id, out OverlayDatum datum)
    {
      if (_live.TryGetDatum(id, out datum) && !(id == OverlayValueId.PressedKeys && datum.Count == 0))
        return true;
      datum = id == OverlayValueId.PressedKeys ? _keys : null;
      return datum != null;
    }

    public void AppendKey(string name, StringBuilder output) => _live.AppendKey(name, output);

    public bool TryAppendText(OverlayValueId id, StringBuilder output)
    {
      if (_live.TryAppendText(id, output))
        return true;
      string sample = OverlayValueCatalog.Get(id).Sample;
      if (string.IsNullOrEmpty(sample))
        return false;
      output.Append(sample);
      return true;
    }

    public Domain.Overlay.Gradient.OverlayRgba Highlight => _live.Highlight;

    public bool TryGetNumber(OverlayValueId id, out double number)
    {
      if (_live.TryGetNumber(id, out number))
        return true;
      number = OverlayValueCatalog.Get(id).SampleNumber;
      return !double.IsNaN(number);
    }
  }

  private static bool Same(StringBuilder a, StringBuilder b)
  {
    if (a.Length != b.Length)
      return false;
    for (int i = 0; i < a.Length; i++)
      if (a[i] != b[i])
        return false;
    return true;
  }

  private static bool Same(StringBuilder a, string b)
  {
    b ??= string.Empty;
    if (a.Length != b.Length)
      return false;
    for (int i = 0; i < b.Length; i++)
      if (a[i] != b[i])
        return false;
    return true;
  }
}
