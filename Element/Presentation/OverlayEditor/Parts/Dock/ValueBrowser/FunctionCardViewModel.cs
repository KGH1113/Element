using System;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Dock.Functions;
using Element.Presentation.Ui.Theme;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.ValueBrowser;

/// <summary>
/// One function in the dock's values, as a card: its own input method, small,
/// filled with an example for where values go now, so what it does is seen
/// before it is picked. A click puts it in with its slots empty, to be filled.
/// Another element's storage has no function form: its card draws the list
/// of storages it picks from.
/// </summary>
internal sealed class FunctionCardViewModel : ViewModel
{
  private readonly OverlayFunction _function;
  private readonly IOverlayNumberSource _samples;
  private readonly Func<StorageGroup[]> _storages;
  private OverlayValueType _shownFor = OverlayValueType.Compare;

  /// <param name="chip">The function's value in the list: what is picked, and whether it fits.</param>
  /// <param name="samples">What the game reads now, or each value's example: what the card shows.</param>
  /// <param name="storages">The other elements' storages, for the card of another element's storage.</param>
  /// <param name="still">The player asked for less motion: what moves on a card stands still.</param>
  public FunctionCardViewModel(ValueChipViewModel chip, IOverlayNumberSource samples, Func<StorageGroup[]> storages, bool still)
  {
    Chip = chip;
    _samples = samples;
    _storages = storages;
    _function = OverlayFunctions.MadeBy(chip.Value.Id);
    // Only drawn: nothing on the card goes anywhere.
    Form = Own(new FunctionFormViewModel(_ => { }));
    Form.Still.Value = still;
  }

  public readonly ValueChipViewModel Chip;

  /// <summary>The function's input method as the card draws it.</summary>
  public readonly FunctionFormViewModel Form;

  /// <summary>The card of another element's storage: it draws <see cref="Storages"/> instead of a form.</summary>
  public bool PicksStorage => Chip.Value.Id == OverlayValueId.MakeStorageRef;

  /// <summary>The other elements' storages, as the card of another element's storage draws them.</summary>
  public readonly State<StorageGroup[]> Storages = new(Array.Empty<StorageGroup>());

  /// <summary>
  /// Values go where <paramref name="place"/> is asked for now: the card
  /// shows the example that works there. Only when what goes there changed.
  /// </summary>
  public void Refit(OverlayValueType place)
  {
    if (PicksStorage && _storages != null)
      Storages.Value = _storages();
    if (_function == null || place == _shownFor)
      return;
    _shownFor = place;
    OverlayPiece example = OverlayFunctions.Example(_function.Key, place);
    OverlayValueType gives = _function.FollowsPlace ? place : _function.Gives;
    Form.Show(example, gives, null, false, _samples, UiTheme.Accent, false, false);
  }
}
