using System;
using System.Collections.Generic;
using System.Text;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts.Formula;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// The edited element's storages, a card each in the panel left of the
/// preview: what it holds (its type), a name, its first value (what it holds
/// when a level starts), what it holds now, and its conditions, "만약
/// [참·거짓] → [새 값]", run top to bottom. The first value and each half of
/// a condition are fields like any other, opened on the dock's line; a
/// condition's 만약 takes "방금 바뀜". While the editor is open the storages
/// run as they are edited, so each card shows what they would hold; Done
/// keeps them, Cancel puts the element's back.
/// </summary>
internal sealed class ElementStorages : IStorageActions
{
  private const string Prefix = "storage:";
  private const string InitialField = "initial",
    WhenField = "when",
    ValueField = "value";

  private List<OverlayStorageSettings> _draft = new();
  private OverlayElementTarget _element;
  private OverlayStorages _runtime;
  private string _opened = "";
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

  /// <summary>Starts from what <paramref name="element"/> keeps; <paramref name="runtime"/> runs them while they are edited.</summary>
  public void Open(OverlayElementTarget element, OverlayStorages runtime)
  {
    _element = element;
    _runtime = runtime;
    _draft = OverlayLayoutSettings.CopyStorages(element?.Settings?.Storages);
    _opened = Signature();
    _slots.Clear();
  }

  /// <summary>They hold something else than the element had when it opened.</summary>
  public bool Changed => Signature() != _opened;

  /// <summary>Done: the element keeps them, and runs them from now on.</summary>
  public void Save(OverlayElementTarget element)
  {
    if (element?.Settings == null)
      return;
    element.Settings.Storages = Tidy(_draft);
    _runtime?.Preview(element.Id, null);
    _element = null;
  }

  /// <summary>The editor closes: what runs is what the element keeps again.</summary>
  public void Close()
  {
    if (_element != null)
      _runtime?.Preview(_element.Id, null);
    _element = null;
    _following.Clear();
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
        held => Write(() => storage.Initial = held.IsEmpty ? "" : held.Serialize())
      ),
      WhenField => new FormulaSlot(
        key,
        OverlayValueType.Bool,
        () => OverlayVariable.Parse(storage.Rules[rule].When ?? ""),
        held => Write(() => storage.Rules[rule].When = held.IsEmpty ? "" : held.Serialize())
      )
      {
        Watches = true,
      },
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
    _cards.Clear();
    _fields.Clear();
    foreach (OverlayStorageSettings storage in _draft)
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
      _cards.Add(new StorageCardViewModel(key, NameOf(storage), type, Field(Key(key, InitialField), type), rules, this));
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
        _element != null
        && OverlayValueCatalog.TryGet(OverlayValueCatalog.StorageKey(_element.Id, card.Key), out OverlayValueDefinition value)
          ? new Now { Card = card, Id = value.Id, Known = true }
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
      now.Card.Now.Value = now.Known && values != null && values.TryAppendText(now.Id, _shown) ? _shown.ToString() : "";
    }
  }

  // ---- What the panel's presses do ----

  public void Add(OverlayValueType type)
  {
    OverlayStorageSettings storage = new()
    {
      Key = NewKey(),
      Name = L("저장공간", "Storage") + " " + (_draft.Count + 1),
      Type = OverlayStorageTypes.Name(type),
      Initial = OverlayStorageTypes.Initial(type),
    };
    _draft.Add(storage);
    Reshape();
    _activate?.Invoke(Key(storage.Key, InitialField));
  }

  public void ChangeType(string storage, OverlayValueType type)
  {
    OverlayStorageSettings changed = Find(storage);
    if (changed == null || OverlayStorageTypes.Of(changed) == type)
      return;
    changed.Type = OverlayStorageTypes.Name(type);
    // It starts from the new type's first value; a → that no longer fits stays, edged in red.
    changed.Initial = OverlayStorageTypes.Initial(type);
    Reshape();
  }

  public void Rename(string storage, string name)
  {
    OverlayStorageSettings renamed = Find(storage);
    if (renamed == null || string.IsNullOrWhiteSpace(name))
      return;
    renamed.Name = name.Trim();
    Reshape();
  }

  public void Remove(string storage)
  {
    if (_draft.RemoveAll(each => each.Key == storage) > 0)
      Reshape();
  }

  public void AddRule(string storage)
  {
    OverlayStorageSettings owner = Find(storage);
    if (owner == null)
      return;
    owner.Rules.Add(new OverlayStorageRule());
    Reshape();
    _activate?.Invoke(Key(storage, WhenField, owner.Rules.Count - 1));
  }

  public void RemoveRule(string storage, int rule)
  {
    OverlayStorageSettings owner = Find(storage);
    if (owner == null || rule < 0 || rule >= owner.Rules.Count)
      return;
    owner.Rules.RemoveAt(rule);
    Reshape();
  }

  public void MoveRule(string storage, int from, int to)
  {
    OverlayStorageSettings owner = Find(storage);
    if (owner == null || from == to || from < 0 || to < 0 || from >= owner.Rules.Count || to >= owner.Rules.Count)
      return;
    OverlayStorageRule moved = owner.Rules[from];
    owner.Rules.RemoveAt(from);
    owner.Rules.Insert(to, moved);
    Reshape();
  }

  public void Open(string key) => _activate?.Invoke(key);

  // Fields read their storage and condition by place, so the slots are made again; the panel too.
  private void Reshape()
  {
    _slots.Clear();
    Run();
    _reshaped?.Invoke();
  }

  private void Write(Action change)
  {
    change();
    Run();
  }

  // The storages run as they are now, so the cards and the values list follow the edit.
  private void Run()
  {
    if (_element != null)
      _runtime?.Preview(_element.Id, _draft);
  }

  private StorageFieldViewModel Field(string key, OverlayValueType type)
  {
    StorageFieldViewModel field = new(key, type, () => Open(key));
    _fields[key] = field;
    return field;
  }

  // ---- Keys ----

  private static string Key(string storage, string field, int rule = -1) =>
    Prefix + storage + ":" + field + (rule >= 0 ? ":" + rule : "");

  private bool Parse(string key, out OverlayStorageSettings storage, out string field, out int rule)
  {
    storage = null;
    field = null;
    rule = -1;
    string[] parts = key.Substring(Prefix.Length).Split(':');
    if (parts.Length < 2)
      return false;
    storage = Find(parts[0]);
    field = parts[1];
    if (storage == null)
      return false;
    if (field == WhenField || field == ValueField)
      return parts.Length == 3 && int.TryParse(parts[2], out rule) && rule >= 0 && rule < storage.Rules.Count;
    return field == InitialField;
  }

  private OverlayStorageSettings Find(string key)
  {
    foreach (OverlayStorageSettings storage in _draft)
      if (storage.Key == key)
        return storage;
    return null;
  }

  // A key no storage of the element has yet: a letter and a few more.
  private string NewKey()
  {
    const string letters = "abcdefghijklmnopqrstuvwxyz0123456789";
    System.Random random = new();
    while (true)
    {
      char[] key = new char[5];
      key[0] = letters[random.Next(26)];
      for (int i = 1; i < key.Length; i++)
        key[i] = letters[random.Next(letters.Length)];
      string made = new(key);
      if (Find(made) == null)
        return made;
    }
  }

  private static string NameOf(OverlayStorageSettings storage) =>
    string.IsNullOrWhiteSpace(storage.Name) ? L("이름 없는 저장공간", "Unnamed storage") : storage.Name.Trim();

  // A condition with nothing in either half does nothing: it isn't kept. Each storage keeps its type by name.
  private static List<OverlayStorageSettings> Tidy(List<OverlayStorageSettings> storages)
  {
    List<OverlayStorageSettings> kept = OverlayLayoutSettings.CopyStorages(storages);
    foreach (OverlayStorageSettings storage in kept)
    {
      storage.Rules.RemoveAll(rule => string.IsNullOrEmpty(rule.When) && string.IsNullOrEmpty(rule.Value));
      storage.Type = OverlayStorageTypes.Name(OverlayStorageTypes.Of(storage));
    }
    return kept;
  }

  private string Signature()
  {
    StringBuilder all = new();
    foreach (OverlayStorageSettings storage in _draft)
    {
      all.Append(storage.Key).Append('|').Append(storage.Name).Append('|').Append(storage.Type).Append('|').Append(storage.Initial);
      foreach (OverlayStorageRule rule in storage.Rules)
        all.Append('|').Append(rule.When).Append('>').Append(rule.Value);
      all.Append(';');
    }
    return all.ToString();
  }
}
