using System.Collections.Generic;
using System.Text;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Gradient;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Text;

namespace Element.Presentation.Overlay.Values;

/// <summary>
/// Every element's storages, run. Each is a value in <see cref="OverlayValues"/>
/// (key <c>@element|storage</c>), so texts and shapes read it like a game
/// value and redraw when it changes. A level start puts each back to its
/// first value; after each game event (a hit, a key) and once a frame every
/// rule whose condition gives true puts its value in, storages and rules
/// top to bottom, each seeing what the ones before it did. "방금 바뀜" in a
/// condition is true when what it watches changed since the last run, so
/// two hits in one frame are two changes.
/// </summary>
internal sealed class OverlayStorages : IOverlayChangeSource
{
  private readonly OverlayValues _values;
  private readonly RuleSource _source;
  private readonly List<Storage> _storages = new();
  private readonly List<Watch> _watches = new();
  private readonly HashSet<string> _registered = new();
  private readonly OverlayDatum _next = new();
  private readonly StringBuilder _shown = new(64);
  private long _seen;
  private int _settles = int.MinValue;
  private IReadOnlyList<OverlayLayoutSettings> _layouts;

  // An editor's storages while it is open, run in place of what that element keeps.
  private string _previewElement;
  private List<OverlayStorageSettings> _preview;

  public OverlayStorages(OverlayValues values)
  {
    _values = values;
    _source = new RuleSource(values, this);
  }

  /// <summary>How many storages run now.</summary>
  public int Count => _storages.Count;

  /// <summary>
  /// Reads every storage of <paramref name="layouts"/> (deleted elements'
  /// too stay out). A storage that stays as it was keeps its value; a new one,
  /// or one whose first value changed, starts at its first value.
  /// </summary>
  public void Configure(IReadOnlyList<OverlayLayoutSettings> layouts)
  {
    _layouts = layouts;
    Dictionary<string, Storage> before = new();
    foreach (Storage storage in _storages)
      before[storage.Key] = storage;
    _storages.Clear();
    _watches.Clear();
    HashSet<string> now = new();
    if (layouts != null)
      foreach (OverlayLayoutSettings layout in layouts)
      {
        if (layout == null || !layout.Enabled || string.IsNullOrEmpty(layout.Id))
          continue;
        List<OverlayStorageSettings> kept = layout.Id == _previewElement ? _preview : layout.Storages;
        if (kept == null)
          continue;
        foreach (OverlayStorageSettings settings in kept)
        {
          if (settings == null || string.IsNullOrEmpty(settings.Key))
            continue;
          string key = OverlayValueCatalog.StorageKey(layout.Id, settings.Key);
          if (!now.Add(key))
            continue;
          OverlayVariable initial = OverlayFormulaText.Compile(settings.Initial);
          OverlayValueDefinition value = OverlayValueCatalog.RegisterStorage(
            layout.Id,
            layout.Id,
            settings.Key,
            string.IsNullOrWhiteSpace(settings.Name) ? settings.Key : settings.Name.Trim(),
            KindOf(OverlayVariableTypes.TypeOf(initial))
          );
          if (value == null)
            continue;
          _registered.Add(key);
          Storage storage = new(key, value.Id, settings.Initial ?? string.Empty, initial);
          foreach (OverlayStorageRule rule in settings.Rules ?? new List<OverlayStorageRule>())
          {
            if (rule == null)
              continue;
            OverlayVariable when = OverlayFormulaText.Compile(rule.When);
            OverlayVariable put = OverlayFormulaText.Compile(rule.Value);
            if (when == null || put == null)
              continue;
            storage.Rules.Add(new Rule(when, put));
            CollectWatches(when, 0);
          }
          _storages.Add(storage);
          // One that stays as it was keeps going from where it is.
          if (!before.TryGetValue(key, out Storage old) || old.InitialText != storage.InitialText)
            Start(storage);
        }
      }
    // Storages gone (or of elements deleted) keep their place, showing nothing.
    _registered.RemoveWhere(key =>
    {
      if (now.Contains(key))
        return false;
      if (OverlayValueCatalog.TryGet(key, out OverlayValueDefinition gone))
        _values.Clear(gone.Id);
      OverlayValueCatalog.WithdrawStorage(key);
      return true;
    });
    foreach (Watch watch in _watches)
      watch.Look(_source);
    _seen = _values.Stamp;
    _settles = _values.Settles;
  }

  /// <summary>
  /// While an editor is open: <paramref name="element"/>'s storages run as
  /// <paramref name="storages"/>, as they are being edited; null runs what
  /// the element keeps again.
  /// </summary>
  public void Preview(string element, List<OverlayStorageSettings> storages)
  {
    _previewElement = storages == null ? null : element;
    _preview = storages;
    Configure(_layouts);
  }

  /// <summary>Everything back to its first value, as when a level starts.</summary>
  public void Reset()
  {
    _settles = _values.Settles;
    foreach (Storage storage in _storages)
      Start(storage);
    foreach (Watch watch in _watches)
      watch.Look(_source);
    _seen = _values.Stamp;
  }

  /// <summary>Runs every rule once: after a game event, and once a frame.</summary>
  public void Step()
  {
    if (_storages.Count == 0)
      return;
    // A level started or started again: a fresh start, not a change.
    if (_settles != _values.Settles)
    {
      Reset();
      return;
    }
    foreach (Watch watch in _watches)
      watch.See(_values, _seen, _source);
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

  public bool JustChanged(OverlayPiece changed)
  {
    foreach (Watch watch in _watches)
      if (ReferenceEquals(watch.Piece, changed))
        return watch.Changed;
    return false;
  }

  private void Start(Storage storage)
  {
    if (storage.Initial != null && OverlayVariableEvaluator.TryDatum(storage.Initial, _source, _next))
      Publish(storage, _next);
    else
      _values.Clear(storage.Id);
  }

  private void Publish(Storage storage, OverlayDatum value)
  {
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
        output.Append(value.Bool ? Ui.Theme.UiLocale.L("참", "true") : Ui.Theme.UiLocale.L("거짓", "false"));
        break;
      case OverlayValueType.Color:
        output.Append(value.Rgba.ToHex());
        break;
      case OverlayValueType.Key:
        output.Append(OverlayKeyLabels.Label(value.Words.ToString()));
        break;
      case OverlayValueType.Point:
        output.Append(value.Point.ToString());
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
      if (OverlayFunctions.Is(piece, OverlayFunctions.Changed) && piece.Slots.Length == 1)
        _watches.Add(new Watch(piece));
      foreach (OverlayVariable slot in piece.Slots)
        CollectWatches(slot, depth + 1);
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
    public readonly string Key;
    public readonly OverlayValueId Id;
    public readonly string InitialText;
    public readonly OverlayVariable Initial;
    public readonly List<Rule> Rules = new();

    public Storage(string key, OverlayValueId id, string initialText, OverlayVariable initial)
    {
      Key = key;
      Id = id;
      InitialText = initialText;
      Initial = initial;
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
      if (_watched.Count == 1 && _watched[0].Kind == OverlayPieceKind.Value)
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
  }
}
