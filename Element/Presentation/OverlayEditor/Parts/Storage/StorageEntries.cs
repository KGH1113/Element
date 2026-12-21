using System;
using System.Collections.Generic;
using System.Text;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts.Formula;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>Shared entries edited by the floating storage list and its formula dock.</summary>
internal sealed class StorageEntries : IStorageActions
{
  private const string Prefix = "storage:";
  private const string InitialField = "initial",
    NewRuleField = "new-rule",
    WhenField = "when",
    ValueField = "value";

  private readonly OverlayStorages _runtime;
  private readonly Func<IEnumerable<OverlayLayoutSettings>> _layouts;
  private readonly Func<string, string> _label;
  private readonly Action<string> _notice;
  private readonly Action<string> _reveal;
  private readonly Action _beforeEdit;
  private List<OverlayStorageSettings> Entries => _runtime.Settings;
  private readonly Dictionary<string, FormulaSlot> _slots = new();
  private readonly List<StorageCardViewModel> _cards = new();
  private readonly Dictionary<string, StorageFieldViewModel> _fields = new();

  // Each card's value and the change it last showed: followed each frame without building a key.
  private readonly List<Now> _following = new();
  private readonly StringBuilder _shown = new(64);
  private Action<string> _activate;
  private Action _reshaped;

  private struct Now
  {
    public StorageCardViewModel Card;
    public OverlayValueId Id;
    public bool Known;
    public long Stamp;
  }

  /// <summary>Whether <paramref name="key"/> is one of a storage's fields.</summary>
  public static bool Owns(string key) => key != null && key.StartsWith(Prefix, StringComparison.Ordinal);

  /// <summary>The cards the panel shows, made by <see cref="BuildCards"/>.</summary>
  public IReadOnlyList<StorageCardViewModel> Cards => _cards;

  public StorageEntries(
    OverlayStorages runtime,
    Func<IEnumerable<OverlayLayoutSettings>> layouts,
    Func<string, string> label,
    Action<string> notice,
    Action<string> reveal,
    Action beforeEdit
  )
  {
    _runtime = runtime;
    _layouts = layouts;
    _label = label;
    _notice = notice;
    _reveal = reveal;
    _beforeEdit = beforeEdit;
  }

  /// <summary>The dock's way to read and write the field <paramref name="key"/>; null for another.</summary>
  public FormulaSlot Slot(string key)
  {
    if (!Owns(key) || !Parse(key, out OverlayStorageSettings storage, out string field, out int rule))
      return null;
    if (_slots.TryGetValue(key, out FormulaSlot slot))
      return slot;
    slot = field switch
    {
      InitialField => new FormulaSlot(
        key,
        () => OverlayStorageTypes.Of(storage),
        () => OverlayVariable.Parse(storage.Initial ?? ""),
        held =>
          Write(() =>
          {
            storage.Initial = held.Serialize();
            storage.Current = null;
          })
      ),
      NewRuleField => new FormulaSlot(
        key,
        OverlayValueType.Bool,
        () => new OverlayVariable(),
        held =>
        {
          if (held.IsEmpty)
            return;
          Write(() => storage.Rules.Add(new OverlayStorageRule { When = held.Serialize() }));
          Reveal("Storage " + Key(storage.Key, ValueField, storage.Rules.Count - 1));
        }
      ),
      WhenField => new FormulaSlot(
        key,
        OverlayValueType.Bool,
        () => OverlayVariable.Parse(storage.Rules[rule].When ?? ""),
        held => Write(() => storage.Rules[rule].When = held.IsEmpty ? "" : held.Serialize())
      ),
      _ => new FormulaSlot(
        key,
        () => OverlayStorageTypes.Of(storage),
        () => OverlayVariable.Parse(storage.Rules[rule].Value ?? ""),
        held => Write(() => storage.Rules[rule].Value = held.IsEmpty ? "" : held.Serialize())
      ),
    };
    _slots[key] = slot;
    return slot;
  }

  /// <summary>What the dock's line calls the field <paramref name="key"/>: "XP 콤보 › 처음", "XP 콤보 › 1 만약"; null for another.</summary>
  public string Name(string key)
  {
    if (!Owns(key) || !Parse(key, out OverlayStorageSettings storage, out string field, out int rule))
      return null;
    string whose = NameOf(storage) + " › ";
    return field switch
    {
      InitialField => whose + L("처음", "First"),
      NewRuleField => whose + (storage.Rules.Count + 1) + " " + L("만약", "If"),
      WhenField => whose + (rule + 1) + " " + L("만약", "If"),
      _ => whose + (rule + 1) + " →",
    };
  }

  /// <summary>What the field <paramref name="key"/> holding <paramref name="held"/> works out to, as the line says it.</summary>
  public string Result(string key, OverlayVariable held, OverlayValues values)
  {
    if (held == null || held.IsEmpty || !Parse(key, out _, out _, out _))
      return "";
    OverlayDatum worked = new();
    if (!OverlayVariableEvaluator.TryDatum(held, values?.WithSamples, worked))
      return "";
    _shown.Clear();
    OverlayStorages.Show(_shown, worked);
    return _shown.ToString();
  }

  /// <summary>
  /// The panel's cards, one for each storage. <paramref name="activate"/>
  /// opens a field in the dock; <paramref name="reshaped"/> is told when the
  /// cards must be made again (a storage or a condition came, went or
  /// moved, or a storage was renamed or changed type), before a field the
  /// change opens.
  /// </summary>
  public IReadOnlyList<StorageCardViewModel> BuildCards(Action<string> activate, Action reshaped)
  {
    _activate = activate;
    _reshaped = reshaped;
    // The cards before are let go, not disposed: one of them may be running the press that asked for new ones.
    _slots.Clear();
    _cards.Clear();
    _fields.Clear();
    foreach (OverlayStorageSettings storage in Entries)
    {
      string key = storage.Key;
      OverlayValueType type = OverlayStorageTypes.Of(storage);
      StorageRuleViewModel[] rules = new StorageRuleViewModel[storage.Rules.Count];
      for (int i = 0; i < rules.Length; i++)
        rules[i] = new StorageRuleViewModel(
          key,
          i,
          Field(Key(key, WhenField, i), OverlayValueType.Bool),
          Field(Key(key, ValueField, i), type),
          this
        );
      _cards.Add(
        new StorageCardViewModel(key, NameOf(storage), type, Field(Key(key, InitialField), type), rules, this)
      );
    }
    return _cards;
  }

  /// <summary>
  /// The fields show what they hold (<paramref name="typed"/> for the one
  /// the dock has open, <paramref name="open"/>), and each card what its
  /// storage holds now.
  /// </summary>
  public void ShowFields(string open, OverlayVariable typed, OverlayValues values)
  {
    foreach (KeyValuePair<string, StorageFieldViewModel> field in _fields)
    {
      FormulaSlot slot = Slot(field.Key);
      if (slot == null)
        continue;
      bool active = open == field.Key;
      OverlayVariable held = active && typed != null ? typed : slot.Read();
      bool fits = held.IsEmpty || OverlayVariableTypes.Check(held, slot.Type, true) == null;
      field.Value.Show(held, Result(field.Key, held, values), active, fits);
    }
    _following.Clear();
    foreach (StorageCardViewModel card in _cards)
      _following.Add(
        OverlayValueCatalog.TryGet(card.Key, out OverlayValueDefinition value)
          ? new Now
          {
            Card = card,
            Id = value.Id,
            Known = true,
          }
          : new Now { Card = card }
      );
    FollowNow(values, true);
  }

  /// <summary>
  /// The cards follow what their storages hold as the preview runs; a card
  /// is written again only when its storage changed. Once a frame.
  /// </summary>
  public void FollowNow(OverlayValues values, bool always = false)
  {
    for (int i = 0; i < _following.Count; i++)
    {
      Now now = _following[i];
      long stamp = now.Known && values != null ? values.StampOf(now.Id) : 0;
      if (!always && stamp == now.Stamp)
        continue;
      now.Stamp = stamp;
      _following[i] = now;
      _shown.Clear();
      bool set = now.Known && values != null && values.TryAppendText(now.Id, _shown);
      now.Card.Now.Value =
        !set ? "—"
        : _shown.Length > 0 ? _shown.ToString()
        : now.Card.Type == OverlayValueType.List ? "[]"
        : "\"\"";
    }
  }

  // ---- What the panel's presses do ----

  public void Add(OverlayValueType type)
  {
    if (OverlayValueCatalog.Count >= OverlayValueCatalog.Capacity)
    {
      _notice(
        L(
          "값 목록이 가득 찼어요. 사용하지 않는 값을 정리한 뒤 게임을 다시 시작해 주세요.",
          "The value list is full. Remove unused values and restart the game."
        )
      );
      return;
    }
    OverlayStorageSettings storage = new()
    {
      Key = NewKey(),
      Name = NewName(),
      Type = OverlayStorageTypes.Name(type),
      Initial = OverlayStorageTypes.Initial(type),
    };
    Write(() => Entries.Add(storage));
    Reveal("Storage card " + storage.Key);
    _activate?.Invoke(Key(storage.Key, InitialField));
  }

  private string NewName()
  {
    string prefix = L("저장공간", "Storage") + " ";
    int suffix = Entries.Count + 1;
    while (Entries.Exists(item => item.Name == prefix + suffix))
      suffix++;
    return prefix + suffix;
  }

  public void ChangeType(string storage, OverlayValueType type)
  {
    OverlayStorageSettings changed = Find(storage);
    if (changed == null || OverlayStorageTypes.Of(changed) == type)
      return;
    Write(() =>
    {
      changed.Current = null;
      changed.Type = OverlayStorageTypes.Name(type);
      // It starts from the new type's first value; a → that no longer fits stays, edged in red.
      changed.Initial = OverlayStorageTypes.Initial(type);
    });
  }

  public void Rename(string storage, string name)
  {
    OverlayStorageSettings renamed = Find(storage);
    if (renamed == null || string.IsNullOrWhiteSpace(name))
      return;
    Write(() => renamed.Name = name.Trim());
  }

  public void Remove(string storage)
  {
    List<string> users = OverlayStorageUse.Elements(_layouts(), storage);
    for (int i = 0; i < users.Count; i++)
    {
      string name = _label?.Invoke(users[i]);
      if (!string.IsNullOrWhiteSpace(name))
        users[i] = name;
    }
    foreach (OverlayStorageSettings other in Entries)
      if (OverlayStorageUse.Reads(other, storage))
        users.Add(L("저장공간 ", "Storage ") + NameOf(other));
    if (users.Count > 0)
    {
      string names = string.Join(", ", users);
      _notice(
        L(
          names + "에서 사용 중이에요. 먼저 해당 수식에서 이 저장공간을 빼 주세요.",
          "Used by " + names + ". Remove this storage from those formulas first."
        )
      );
      return;
    }
    OverlayStorageSettings entry = Find(storage);
    if (entry != null)
      Write(() => Entries.Remove(entry));
  }

  public void AddRule(string storage)
  {
    // The condition only enters the layout and its undo history once its first formula is accepted.
    if (Find(storage) != null)
      _activate?.Invoke(Key(storage, NewRuleField));
  }

  public void RemoveRule(string storage, int rule)
  {
    OverlayStorageSettings owner = Find(storage);
    if (owner == null || rule < 0 || rule >= owner.Rules.Count)
      return;
    Write(() => owner.Rules.RemoveAt(rule));
  }

  public void MoveRule(string storage, int from, int to)
  {
    OverlayStorageSettings owner = Find(storage);
    if (owner == null || from == to || from < 0 || to < 0 || from >= owner.Rules.Count || to >= owner.Rules.Count)
      return;
    Write(() =>
    {
      OverlayStorageRule moved = owner.Rules[from];
      owner.Rules.RemoveAt(from);
      owner.Rules.Insert(to, moved);
    });
  }

  public void Open(string key) => _activate?.Invoke(key);

  public void Reveal(string control) => _reveal(control);

  // Fields read their storage and condition by place, so the slots are made again; the panel too.
  private void Write(Action change)
  {
    _beforeEdit();
    change();
    _slots.Clear();
    _runtime.Configure(Entries);
    _reshaped?.Invoke();
  }

  private StorageFieldViewModel Field(string key, OverlayValueType type)
  {
    StorageFieldViewModel field = new(key, type, () => Open(key));
    _fields[key] = field;
    return field;
  }

  // ---- Keys ----

  private static string Key(string storage, string field, int rule = -1) =>
    Prefix + storage + ";" + field + (rule >= 0 ? ";" + rule : "");

  private bool Parse(string key, out OverlayStorageSettings storage, out string field, out int rule)
  {
    storage = null;
    field = null;
    rule = -1;
    string[] parts = key.Substring(Prefix.Length).Split(';');
    if (parts.Length < 2)
      return false;
    storage = Find(parts[0]);
    field = parts[1];
    if (storage == null)
      return false;
    if (field == WhenField || field == ValueField)
      return parts.Length == 3 && int.TryParse(parts[2], out rule) && rule >= 0 && rule < storage.Rules.Count;
    return field == InitialField || field == NewRuleField;
  }

  private OverlayStorageSettings Find(string key)
  {
    foreach (OverlayStorageSettings storage in Entries)
      if (storage.Key == key)
        return storage;
    return null;
  }

  private static string NewKey() => OverlayValueCatalog.StorageKey("global", Guid.NewGuid().ToString("N"));

  private static string NameOf(OverlayStorageSettings storage) =>
    string.IsNullOrWhiteSpace(storage.Name) ? L("이름 없는 저장공간", "Unnamed storage") : storage.Name.Trim();
}
