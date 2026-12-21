using Element.Domain.Overlay.Variables;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// One storage as its card: what it holds (its mark), its name and what it
/// holds now in the head; its first value; its conditions, numbered in the
/// order they run; a key to add one. A press on the name renames it where it
/// is; a press on the mark lists the types to change it to. Pointed at, the
/// head shows the ✕ that takes the storage away.
/// </summary>
internal sealed class StorageCardViewModel : ViewModel
{
  private readonly IStorageActions _actions;

  public StorageCardViewModel(
    string key,
    string name,
    OverlayValueType type,
    StorageFieldViewModel initial,
    StorageRuleViewModel[] rules,
    IStorageActions actions
  )
  {
    _actions = actions;
    Key = key;
    Name = name;
    Type = type;
    Initial = Own(initial);
    Rules = rules;
    foreach (StorageRuleViewModel rule in rules)
      Own(rule);
    Remove = Command(() => actions.Remove(key));
    AddRule = Command(() => actions.AddRule(key));
    StartRename = Command(() =>
    {
      TypeMenuOpen.Value = false;
      RenameText = Name;
      Renaming.Value = true;
    });
    ToggleTypes = Command(() =>
    {
      TypeMenuOpen.Value = !TypeMenuOpen.Value;
      if (TypeMenuOpen.Value)
        _actions.Reveal("Storage " + Key + " types");
    });
  }

  public readonly string Key;
  public readonly string Name;
  public readonly OverlayValueType Type;
  public readonly StorageFieldViewModel Initial;
  public readonly StorageRuleViewModel[] Rules;

  /// <summary>What the storage holds, including markers for an empty list, empty text or no value.</summary>
  public readonly State<string> Now = new("");

  /// <summary>The pointer is on the card: its ✕ shows.</summary>
  public readonly State<bool> Hovered = new(false);

  /// <summary>The name is a field being typed in.</summary>
  public readonly State<bool> Renaming = new(false);

  /// <summary>What the name field holds while it is typed in.</summary>
  public string RenameText = "";

  /// <summary>The types to change it to are listed under the head.</summary>
  public readonly State<bool> TypeMenuOpen = new(false);

  public Command Remove { get; }
  public Command AddRule { get; }
  public Command StartRename { get; }
  public Command ToggleTypes { get; }

  /// <summary>The name field was left: Enter or a click elsewhere keeps the new name, Escape the old one.</summary>
  public void EndRename(bool cancelled)
  {
    if (!Renaming.Value)
      return;
    Renaming.Value = false;
    string name = (RenameText ?? "").Trim();
    if (!cancelled && name.Length > 0 && name != Name)
      _actions.Rename(Key, name);
  }

  public void PickType(OverlayValueType type)
  {
    TypeMenuOpen.Value = false;
    if (type != Type)
      _actions.ChangeType(Key, type);
  }
}
