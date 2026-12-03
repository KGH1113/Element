using System;
using System.Collections.Generic;
using System.Text;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Text;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.OverlayEditor.Parts.Property;
using Element.Presentation.Ui.Graphics;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.Parts.Place;

/// <summary>
/// The edited element's storages, in the panel left of the preview: each a
/// name, a first value (what it holds when a level starts), what it holds
/// now, and its conditions, "만약 [참·거짓] → [새 값]". The first value and
/// each half of a condition are fields like any other, opened on the dock's
/// line; the first value, empty, asks what type it will hold, and a
/// condition takes "방금 바뀜". While the editor is open the storages run as
/// they are edited, so "지금" shows what they would hold; Done keeps them,
/// Cancel puts the element's back.
/// </summary>
internal sealed class ElementStorages
{
  private const string Prefix = "storage:";
  private const string NameField = "name",
    InitialField = "initial",
    WhenField = "when",
    ValueField = "value";

  private List<OverlayStorageSettings> _draft = new();
  private OverlayElementTarget _element;
  private OverlayStorages _runtime;
  private string _opened = "";
  private readonly Dictionary<string, FormulaSlot> _slots = new();
  private readonly List<PropertyButtonViewModel> _rows = new();
  private readonly Dictionary<string, PropertyButtonViewModel> _byKey = new();
  private readonly Dictionary<string, PropertyButtonViewModel> _now = new();
  // Each 지금 row's value and the change it last showed: followed each frame without building a key.
  private readonly List<Now> _following = new();
  private readonly StringBuilder _shown = new(64);

  private struct Now
  {
    public PropertyButtonViewModel Row;
    public OverlayValueId Id;
    public bool Known;
    public long Stamp;
  }

  /// <summary>Whether <paramref name="key"/> is one of a storage's fields.</summary>
  public static bool Owns(string key) => key != null && key.StartsWith(Prefix, StringComparison.Ordinal);

  /// <summary>The rows the panel shows, made by <see cref="BuildRows"/>.</summary>
  public IReadOnlyList<PropertyButtonViewModel> Rows => _rows;

  /// <summary>Advances whenever storages or conditions are added or taken away: the panel's rows are made again.</summary>
  public int Shape { get; private set; }

  /// <summary>Starts from what <paramref name="element"/> keeps; <paramref name="runtime"/> runs them while they are edited.</summary>
  public void Open(OverlayElementTarget element, OverlayStorages runtime)
  {
    _element = element;
    _runtime = runtime;
    _draft = OverlayLayoutSettings.CopyStorages(element?.Settings?.Storages);
    _opened = Signature();
    _slots.Clear();
    Shape++;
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
      NameField => new FormulaSlot(
        key,
        OverlayValueType.Text,
        () => new OverlayVariable(OverlayPiece.TextPiece(storage.Name ?? "")),
        held => Write(() => storage.Name = Words(held))
      ),
      InitialField => new FormulaSlot(
        key,
        OverlayValueType.Comparable,
        () => OverlayVariable.Parse(storage.Initial ?? ""),
        held => Write(() => storage.Initial = held.IsEmpty ? "" : held.Serialize())
      )
      {
        ChoosesType = true,
      },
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
        () => TypeOf(storage),
        () => OverlayVariable.Parse(storage.Rules[rule].Value ?? ""),
        held => Write(() => storage.Rules[rule].Value = held.IsEmpty ? "" : held.Serialize())
      ),
    };
    _slots[key] = slot;
    return slot;
  }

  /// <summary>What the dock's line calls the field <paramref name="key"/>: "XP 콤보 › 처음"; null for another.</summary>
  public string Name(string key)
  {
    if (!Owns(key) || !Parse(key, out OverlayStorageSettings storage, out string field, out int rule))
      return null;
    string whose = NameOf(storage) + " › ";
    return field switch
    {
      NameField => whose + L("이름", "Name"),
      InitialField => whose + L("처음", "First"),
      WhenField => whose + L("만약", "If") + " " + (rule + 1),
      _ => whose + (rule + 1) + " " + L("→ 값", "→ value"),
    };
  }

  /// <summary>What the field <paramref name="key"/> holding <paramref name="held"/> works out to, as the line says it.</summary>
  public string Result(string key, OverlayVariable held, OverlayValues values)
  {
    if (held == null || held.IsEmpty || !Parse(key, out _, out string field, out _) || field == NameField)
      return "";
    OverlayDatum worked = new();
    if (!OverlayVariableEvaluator.TryDatum(held, values?.WithSamples, worked))
      return "";
    _shown.Clear();
    OverlayStorages.Show(_shown, worked);
    return _shown.ToString();
  }

  /// <summary>
  /// The panel's rows: a group for each storage (its name, first value, what
  /// it holds now, a row for each condition with its two halves, one to add a
  /// condition, one to take the storage away), then one to add a storage.
  /// <paramref name="activate"/> opens a field in the dock;
  /// <paramref name="reshaped"/> is told when the rows must be made again.
  /// </summary>
  public IReadOnlyList<PropertyButtonViewModel> BuildRows(Action<string> activate, Action reshaped)
  {
    _rows.Clear();
    _byKey.Clear();
    _now.Clear();
    foreach (OverlayStorageSettings storage in _draft)
    {
      string key = storage.Key;
      PropertyButtonViewModel name = Field(Key(key, NameField), L("이름", "Name"), OverlayValueType.Text, activate);
      name.Section.Value = NameOf(storage);
      _rows.Add(name);
      _rows.Add(Field(Key(key, InitialField), L("처음", "First"), OverlayValueType.Comparable, activate));
      PropertyButtonViewModel now = new("Storage " + key + " now", L("지금", "Now"), () => { }, value: true);
      _now[key] = now;
      _rows.Add(now);
      for (int i = 0; i < storage.Rules.Count; i++)
      {
        string when = Key(key, WhenField, i),
          put = Key(key, ValueField, i);
        // The row says 만약; its first part is the condition itself, the second → what the storage becomes.
        PropertyButtonViewModel whenPart = new("Storage " + when, "", () => activate(when), field: OverlayValueType.Bool);
        PropertyButtonViewModel putPart = new("Storage " + put, "→", () => activate(put), field: TypeOf(storage));
        _byKey[when] = whenPart;
        _byKey[put] = putPart;
        _rows.Add(
          new PropertyButtonViewModel(
            "Storage " + key + " rule " + i,
            L("만약", "If"),
            () => activate(when),
            field: OverlayValueType.Bool,
            parts: new[] { whenPart, putPart }
          )
        );
      }
      string owner = key;
      _rows.Add(
        new PropertyButtonViewModel(
          "Storage " + key + " add rule",
          L("조건 추가", "Add condition"),
          () =>
          {
            activate(AddRule(owner));
            reshaped();
          },
          icon: UiIconKind.Add
        )
      );
      _rows.Add(
        new PropertyButtonViewModel(
          "Storage " + key + " remove",
          L("저장공간 지우기", "Remove storage"),
          () =>
          {
            Remove(owner);
            reshaped();
          },
          icon: UiIconKind.Delete
        )
      );
    }
    PropertyButtonViewModel add = new(
      "Storage add",
      L("저장공간 추가", "Add storage"),
      () =>
      {
        activate(AddStorage());
        reshaped();
      },
      icon: UiIconKind.Add
    );
    if (_draft.Count == 0)
      add.Section.Value = L("저장공간", "Storage");
    _rows.Add(add);
    return _rows;
  }

  /// <summary>
  /// The rows show what the fields hold (<paramref name="typed"/> for the one
  /// the dock has open, <paramref name="open"/>) and what each storage holds now.
  /// </summary>
  public void ShowRows(string open, OverlayVariable typed, OverlayValues values)
  {
    foreach (PropertyButtonViewModel row in _rows)
    {
      if (!row.IsField || row.Parts.Length > 0)
        continue;
      string key = row.Name.Substring("Storage ".Length);
      Show(row, key, open, typed, values);
    }
    foreach (KeyValuePair<string, PropertyButtonViewModel> part in _byKey)
      Show(part.Value, part.Key, open, typed, values);
    _following.Clear();
    foreach (KeyValuePair<string, PropertyButtonViewModel> now in _now)
      _following.Add(
        _element != null
        && OverlayValueCatalog.TryGet(OverlayValueCatalog.StorageKey(_element.Id, now.Key), out OverlayValueDefinition value)
          ? new Now { Row = now.Value, Id = value.Id, Known = true }
          : new Now { Row = now.Value }
      );
    FollowNow(values, true);
  }

  /// <summary>
  /// The 지금 rows follow what their storages hold as the preview runs; a row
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
      if (now.Known && values != null && values.TryAppendText(now.Id, _shown))
        now.Row.Set(_shown.ToString(), true, false);
      else
        now.Row.Set("", false, false);
    }
  }

  private void Show(PropertyButtonViewModel row, string key, string open, OverlayVariable typed, OverlayValues values)
  {
    FormulaSlot slot = Slot(key);
    if (slot == null)
      return;
    bool active = open == key;
    OverlayVariable held = active && typed != null ? typed : slot.Read();
    row.ShowField(held, Result(key, held, values), active);
  }

  // ---- Adding and taking away ----

  private string AddStorage()
  {
    OverlayStorageSettings storage = new() { Key = NewKey(), Name = L("저장공간", "Storage") + " " + (_draft.Count + 1) };
    _draft.Add(storage);
    Reshape();
    return Key(storage.Key, InitialField);
  }

  private string AddRule(string storageKey)
  {
    OverlayStorageSettings storage = Find(storageKey);
    if (storage == null)
      return null;
    storage.Rules.Add(new OverlayStorageRule());
    Reshape();
    return Key(storageKey, WhenField, storage.Rules.Count - 1);
  }

  private void Remove(string storageKey)
  {
    _draft.RemoveAll(storage => storage.Key == storageKey);
    Reshape();
  }

  private void Reshape()
  {
    _slots.Clear();
    Shape++;
    Run();
  }

  private void Write(Action change)
  {
    change();
    Run();
  }

  // The storages run as they are now, so "지금" and the values list follow the edit.
  private void Run()
  {
    if (_element != null)
      _runtime?.Preview(_element.Id, _draft);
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
    return field == NameField || field == InitialField;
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

  // ---- What they hold ----

  // A condition's new value takes the type of the storage's first value; anything that can be kept until there is one.
  private static OverlayValueType TypeOf(OverlayStorageSettings storage)
  {
    OverlayValueType type = OverlayVariableTypes.TypeOf(OverlayVariable.Parse(storage.Initial ?? ""));
    return type == OverlayValueType.Any ? OverlayValueType.Comparable : type;
  }

  private static string NameOf(OverlayStorageSettings storage) =>
    string.IsNullOrWhiteSpace(storage.Name) ? L("이름 없는 저장공간", "Unnamed storage") : storage.Name.Trim();

  private static string Words(OverlayVariable held)
  {
    StringBuilder words = new();
    for (int i = 0; i < held.Count; i++)
      if (held[i].Kind == OverlayPieceKind.Text)
        words.Append(held[i].Text);
    return words.ToString();
  }

  // A condition with nothing in either half does nothing: it isn't kept.
  private static List<OverlayStorageSettings> Tidy(List<OverlayStorageSettings> storages)
  {
    List<OverlayStorageSettings> kept = OverlayLayoutSettings.CopyStorages(storages);
    foreach (OverlayStorageSettings storage in kept)
      storage.Rules.RemoveAll(rule => string.IsNullOrEmpty(rule.When) && string.IsNullOrEmpty(rule.Value));
    return kept;
  }

  private PropertyButtonViewModel Field(string key, string label, OverlayValueType type, Action<string> activate)
  {
    PropertyButtonViewModel row = new("Storage " + key, label, () => activate(key), field: type);
    return row;
  }

  private string Signature()
  {
    StringBuilder all = new();
    foreach (OverlayStorageSettings storage in _draft)
    {
      all.Append(storage.Key).Append('|').Append(storage.Name).Append('|').Append(storage.Initial);
      foreach (OverlayStorageRule rule in storage.Rules)
        all.Append('|').Append(rule.When).Append('>').Append(rule.Value);
      all.Append(';');
    }
    return all.ToString();
  }
}
