using ElementUI;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// One condition of a storage: its number (the order they run in, top to
/// bottom), its 만약 and its →. Pointed at, it shows its ✕; its number
/// carries it to another place among its storage's.
/// </summary>
internal sealed class StorageRuleViewModel : ViewModel
{
  private readonly IStorageActions _actions;

  public StorageRuleViewModel(
    string storage,
    int index,
    StorageFieldViewModel when,
    StorageFieldViewModel value,
    IStorageActions actions
  )
  {
    _actions = actions;
    Storage = storage;
    Index = index;
    Id = storage + ":" + index;
    Number = (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
    When = Own(when);
    Value = Own(value);
    Remove = Command(() => actions.RemoveRule(storage, index));
  }

  public readonly string Storage;
  public readonly int Index;

  /// <summary>Tells the conditions apart in the card's list.</summary>
  public readonly string Id;

  public readonly string Number;
  public readonly StorageFieldViewModel When;
  public readonly StorageFieldViewModel Value;
  public Command Remove { get; }

  /// <summary>The pointer is on it: its ✕ shows and its number lights.</summary>
  public readonly State<bool> Hovered = new(false);

  /// <summary>Another condition of its storage is carried over it.</summary>
  public readonly State<bool> Targeted = new(false);

  public StorageRuleDrag Drag() => new(Storage, Index);

  public DropState Over(StorageRuleDrag drag) =>
    drag == null || drag.Storage != Storage ? DropState.None
    : drag.Rule == Index ? DropState.Refuses
    : DropState.Accepts;

  public void Drop(StorageRuleDrag drag) => _actions.MoveRule(Storage, drag.Rule, Index);
}
