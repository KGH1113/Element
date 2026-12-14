using System;
using System.Collections.Generic;
using Element.Domain.Overlay.Variables;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// The storage panel: its head with "+", the list of types "+" opens, and a
/// card for each storage of the edited element.
/// </summary>
internal sealed class StoragePanelViewModel : ViewModel
{
  private readonly IStorageActions _actions;

  public StoragePanelViewModel(IStorageActions actions)
  {
    _actions = actions;
    ToggleAdd = Command(() => AddMenuOpen.Value = !AddMenuOpen.Value);
  }

  public readonly State<StorageCardViewModel[]> Cards = new(Array.Empty<StorageCardViewModel>());

  /// <summary>The types for a new storage are listed under "+".</summary>
  public readonly State<bool> AddMenuOpen = new(false);

  public Command ToggleAdd { get; }

  /// <summary>A new storage of <paramref name="type"/>; the list closes.</summary>
  public void Add(OverlayValueType type)
  {
    AddMenuOpen.Value = false;
    _actions.Add(type);
  }

  public void Show(IReadOnlyList<StorageCardViewModel> cards)
  {
    StorageCardViewModel[] shown = new StorageCardViewModel[cards.Count];
    for (int i = 0; i < shown.Length; i++)
      shown[i] = cards[i];
    Cards.Value = shown;
  }
}
