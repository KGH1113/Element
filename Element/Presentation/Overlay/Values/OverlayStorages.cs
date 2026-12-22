using System.Collections.Generic;
using System.Text;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Gradient;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Localization;
using Element.Presentation.Overlay.Text;

namespace Element.Presentation.Overlay.Values;

/// <summary>
/// Profile-wide values. A rule runs once per event and once per frame.
/// Changed results update the in-memory profile snapshot. Saving settings
/// or exporting the profile writes that snapshot without any per-hit I/O.
/// </summary>
internal sealed class OverlayStorages : IOverlayChangeSource
{
  private readonly OverlayValues _values;
  private readonly RuleSource _source;
  private readonly List<Storage> _storages = new();
  private readonly List<Watch> _watches = new();
  private readonly List<PreviousWatch> _previous = new();
  private readonly List<OverlayPiece> _previousPieces = new();
  private readonly HashSet<string> _registered = new();
  private readonly OverlayDatum _next = new();
  private readonly StringBuilder _shown = new(64);
  private long _seen;
  private int _settles = int.MinValue;

  // The language the shown words (true, false) were written in.
  private bool _korean;
  public List<OverlayStorageSettings> Settings { get; private set; } = new();

  public OverlayStorages(OverlayValues values)
  {
    _values = values;
    _source = new RuleSource(values, this);
  }

  /// <summary>How many storages run now.</summary>
  public int Count => _storages.Count;

  /// <summary>Play updates are batched until a scene boundary or a normal settings save.</summary>
  public bool HasUnsavedValues { get; private set; }

  public void MarkSaved() => HasUnsavedValues = false;

  public void Configure(List<OverlayStorageSettings> settings)
  {
    Settings = settings ?? new();
    _storages.Clear();
    _watches.Clear();
    _previous.Clear();
    _previousPieces.Clear();
    HashSet<string> now = new();
    // Register all types before reading a formula, including forward references.
    foreach (OverlayStorageSettings item in Settings)
    {
      if (item == null || !OverlayValueCatalog.IsStorageKey(item.Key) || !now.Add(item.Key))
        continue;
      OverlayValueDefinition value = OverlayValueCatalog.RegisterStorage(
        item.Key,
        (item.Name ?? "").Trim(),
        KindOf(OverlayStorageTypes.Of(item)),
        OverlayChangeTime.Watched(item)
      );
      if (value == null)
        continue;
      _registered.Add(item.Key);
      _storages.Add(new Storage(item, value.Id));
    }
    _registered.RemoveWhere(key =>
    {
      if (now.Contains(key))
        return false;
      if (OverlayValueCatalog.TryGet(key, out OverlayValueDefinition gone))
        _values.Clear(gone.Id);
      OverlayValueCatalog.WithdrawStorage(key);
      return true;
    });
    // A profile may have the same keys as the previous one. Only the
    // incoming snapshot may seed these slots, never the departing profile.
    foreach (Storage storage in _storages)
    {
      OverlayStorageSettings item = storage.Settings;
      if (
        OverlayStorageValue.Read(item.Current, _next)
        && OverlayVariableTypes.Fits(OverlayStorageTypes.Of(item), _next.Type)
      )
        Publish(storage, _next, remember: false);
      else
      {
        item.Current = null;
        _values.Clear(storage.Id);
      }
    }
    foreach (Storage storage in _storages)
    {
      OverlayStorageSettings item = storage.Settings;
      if (item.Current == null)
      {
        OverlayVariable initial = OverlayFormulaText.Compile(item.Initial);
        if (initial != null && OverlayVariableEvaluator.TryDatum(initial, _source, _next))
          Publish(storage, _next);
      }
      if (item.Rules == null)
        continue;
      foreach (OverlayStorageRule rule in item.Rules)
      {
        if (rule == null)
          continue;
        OverlayVariable when = OverlayFormulaText.Compile(rule.When);
        OverlayVariable put = OverlayFormulaText.Compile(rule.Value);
        if (when == null || put == null)
          continue;
        storage.Rules.Add(new Rule(when, put));
        CollectWatches(when, 0);
        CollectWatches(put, 0);
      }
    }
    // A value already held keeps its words, which may be in the language before.
    Relabel();
    Reset();
  }

  // A restart establishes a new baseline for changes but leaves saved data alone.
  public void Reset()
  {
    _settles = _values.Settles;
    foreach (Watch watch in _watches)
      watch.Look(_source);
    foreach (PreviousWatch previous in _previous)
      previous.Start(_source, _values.Settles);
    _seen = _values.Stamp;
  }

  /// <summary>Runs every rule once: after a game event, and once a frame.</summary>
  public void Step()
  {
    if (_storages.Count == 0)
      return;
    // A level started or started again, or the words written again: a fresh start, not a change.
    bool relabel = _korean != Locale.Korean;
    if (relabel)
      Relabel();
    if (relabel || _settles != _values.Settles)
    {
      Reset();
      return;
    }
    foreach (Watch watch in _watches)
      watch.See(_values, _seen, _source);
    foreach (PreviousWatch previous in _previous)
      previous.See(_source);
    _seen = _values.Stamp;
    foreach (Storage storage in _storages)
    foreach (Rule rule in storage.Rules)
      if (
        OverlayVariableEvaluator.TryBool(rule.When, _source, out bool holds)
        && holds
        && OverlayVariableEvaluator.TryDatum(rule.Value, _source, _next)
      )
        Publish(storage, _next);
    foreach (Watch watch in _watches)
      watch.Changed = false;
  }

  // A storage's words are kept with its value, so another language writes them again.
  private void Relabel()
  {
    _korean = Locale.Korean;
    foreach (Storage storage in _storages)
    {
      if (!_values.TryGetDatum(storage.Id, out OverlayDatum kept))
        continue;
      _next.CopyFrom(kept);
      _shown.Clear();
      Show(_shown, _next);
      _values.SetDatum(
        storage.Id,
        _next,
        _shown,
        _values.TryGetNumber(storage.Id, out double number) ? number : double.NaN
      );
    }
  }

  public bool JustChanged(OverlayPiece changed)
  {
    foreach (Watch watch in _watches)
      if (ReferenceEquals(watch.Piece, changed))
        return watch.Changed;
    return false;
  }

  // Seen once a step, before the rules: a rule reads it as it was when the step began.
  public OverlayVariable Previous(OverlayPiece previous)
  {
    for (int i = 0; i < _previousPieces.Count; i++)
      if (ReferenceEquals(_previousPieces[i], previous))
        return _previous[i].Answer;
    return previous.Slots.Length == 1 ? previous.Slots[0] : null;
  }

  private void Publish(Storage storage, OverlayDatum value, bool remember = true)
  {
    if (!OverlayVariableTypes.Fits(storage.Type, value.Type))
      return;
    if (storage.Type == OverlayValueType.Time && value.Type == OverlayValueType.Number)
      value.SetNumber(value.Number, true);
    if (_values.TryGetDatum(storage.Id, out OverlayDatum before) && before.SameAs(value))
      return;
    if (remember)
    {
      OverlayStorageValue.Write(storage.Settings.Current ??= new(), value);
      HasUnsavedValues = true;
    }
    _shown.Clear();
    Show(_shown, value);
    double number = value.Type switch
    {
      OverlayValueType.Number or OverlayValueType.Time => value.Number,
      OverlayValueType.Bool => value.Bool ? 1 : 0,
      _ => double.NaN,
    };
    _values.SetDatum(storage.Id, value, _shown, number);
  }

  /// <summary>How a kept value shows in a text: numbers up to two decimals, a time as the time of day, a list's items one after another.</summary>
  public static void Show(StringBuilder output, OverlayDatum value)
  {
    switch (value.Type)
    {
      case OverlayValueType.Number:
        OverlayFormulaText.AppendResult(output, value.Number, false);
        break;
      case OverlayValueType.Time:
        output.AppendClock(value.Number);
        break;
      case OverlayValueType.Bool:
        output.Append(value.Bool ? Strings.Common.TrueValue : Strings.Common.FalseValue);
        break;
      case OverlayValueType.Color:
        output.Append(value.Rgba.ToHex());
        break;
      case OverlayValueType.Key:
        output.Append(OverlayKeyLabels.Label(value.Text));
        break;
      case OverlayValueType.Point:
        output.Append(value.PointName);
        break;
      case OverlayValueType.List:
        for (int i = 0; i < value.Count; i++)
        {
          if (i > 0)
            output.Append(' ');
          Show(output, value.Item(i));
        }
        break;
      default:
        output.Append(value.Words);
        break;
    }
  }

  // Every "방금 바뀜" in a condition, however deep.
  private void CollectWatches(OverlayVariable variable, int depth)
  {
    if (variable == null || depth > 16)
      return;
    for (int i = 0; i < variable.Count; i++)
    {
      OverlayPiece piece = variable[i];
      foreach (OverlayVariable slot in piece.Slots)
        CollectWatches(slot, depth + 1);
      if (OverlayFunctions.Is(piece, OverlayFunctions.Changed) && piece.Slots.Length == 1)
        _watches.Add(new Watch(piece));
      else if (OverlayFunctions.Is(piece, OverlayFunctions.Previous) && piece.Slots.Length == 1)
      {
        _previousPieces.Add(piece);
        _previous.Add(new PreviousWatch(piece.Slots[0]));
      }
    }
  }

  /// <summary>The value kind a storage holding <paramref name="type"/> is kept as.</summary>
  public static OverlayValueKind KindOf(OverlayValueType type) =>
    type switch
    {
      OverlayValueType.Number => OverlayValueKind.Number,
      OverlayValueType.Time => OverlayValueKind.Time,
      OverlayValueType.Text => OverlayValueKind.Text,
      OverlayValueType.Color => OverlayValueKind.Color,
      OverlayValueType.Bool => OverlayValueKind.Bool,
      OverlayValueType.Point => OverlayValueKind.Point,
      OverlayValueType.Image => OverlayValueKind.Image,
      OverlayValueType.Font => OverlayValueKind.Font,
      OverlayValueType.Key => OverlayValueKind.Key,
      OverlayValueType.List => OverlayValueKind.List,
      _ => OverlayValueKind.Any,
    };

  private sealed class Storage
  {
    public readonly OverlayStorageSettings Settings;
    public readonly OverlayValueId Id;
    public readonly OverlayValueType Type;
    public readonly List<Rule> Rules = new();

    public Storage(OverlayStorageSettings settings, OverlayValueId id)
    {
      Settings = settings;
      Id = id;
      Type = OverlayStorageTypes.Of(settings);
    }
  }

  private sealed class Rule
  {
    public readonly OverlayVariable When;
    public readonly OverlayVariable Value;

    public Rule(OverlayVariable when, OverlayVariable value)
    {
      When = when;
      Value = value;
    }
  }

  // A "방금 바뀜" piece: one value by when it last changed, anything else by what it gave last time.
  private sealed class Watch
  {
    public readonly OverlayPiece Piece;
    private readonly OverlayVariable _watched;
    private readonly OverlayValueId? _single;
    private readonly OverlayDatum _last = new();
    private readonly OverlayDatum _now = new();
    public bool Changed;

    public Watch(OverlayPiece piece)
    {
      Piece = piece;
      _watched = piece.Slots[0];
      if (_watched.Count == 1 && _watched[0].Kind == OverlayPieceKind.Value && _watched[0].Digits < 0)
        _single = _watched[0].Value;
    }

    // What it watches now, as the start to compare with.
    public void Look(IOverlayNumberSource source)
    {
      Changed = false;
      if (!_single.HasValue && !OverlayVariableEvaluator.TryDatum(_watched, source, _last))
        _last.Clear();
    }

    public void See(OverlayValues values, long seen, IOverlayNumberSource source)
    {
      if (_single.HasValue)
      {
        Changed = values.StampOf(_single.Value) > seen;
        return;
      }
      if (!OverlayVariableEvaluator.TryDatum(_watched, source, _now))
        _now.Clear();
      Changed = !_now.SameAs(_last);
      _last.CopyFrom(_now);
    }
  }

  // The values, and what changed just now, for the conditions.
  private sealed class RuleSource : IOverlayNumberSource, IOverlayTextSource, IOverlayDatumSource, IOverlayChangeSource
  {
    private readonly OverlayValues _values;
    private readonly IOverlayChangeSource _changes;

    public RuleSource(OverlayValues values, IOverlayChangeSource changes)
    {
      _values = values;
      _changes = changes;
    }

    public bool TryGetNumber(OverlayValueId id, out double number) => _values.TryGetNumber(id, out number);

    public bool TryAppendText(OverlayValueId id, StringBuilder output) => _values.TryAppendText(id, output);

    public OverlayRgba Highlight => _values.Highlight;

    public bool TryGetDatum(OverlayValueId id, out OverlayDatum datum) => _values.TryGetDatum(id, out datum);

    public void AppendKey(string name, StringBuilder output) => _values.AppendKey(name, output);

    public bool JustChanged(OverlayPiece changed) => _changes.JustChanged(changed);

    public OverlayVariable Previous(OverlayPiece previous) => _changes.Previous(previous);
  }
}
