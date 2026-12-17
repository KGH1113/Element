using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Dock.Functions;
using Element.Presentation.Ui.Theme;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.ValueBrowser;

/// <summary>
/// One function in the dock's values, as a card: its own input method, small,
/// with its slots empty, just as a click puts it in where values go now.
/// </summary>
internal sealed class FunctionCardViewModel : ViewModel
{
  private readonly OverlayFunction _function;
  private readonly IOverlayNumberSource _samples;
  private OverlayValueType _shownFor = OverlayValueType.Compare;

  /// <param name="chip">The function's value in the list: what is picked, and whether it fits.</param>
  /// <param name="samples">What the game reads now, or each value's example: what the card shows.</param>
  /// <param name="still">The player asked for less motion: what moves on a card stands still.</param>
  public FunctionCardViewModel(ValueChipViewModel chip, IOverlayNumberSource samples, bool still)
  {
    Chip = chip;
    _samples = samples;
    _function = OverlayFunctions.MadeBy(chip.Value.Id);
    // Only drawn: nothing on the card goes anywhere.
    Form = Own(new FunctionFormViewModel(_ => { }));
    Form.Still.Value = still;
  }

  public readonly ValueChipViewModel Chip;

  /// <summary>The function's input method as the card draws it.</summary>
  public readonly FunctionFormViewModel Form;

  /// <summary>
  /// Values go where <paramref name="place"/> is asked for now: the card
  /// shows the function as it comes in there. Only when what goes there changed.
  /// </summary>
  public void Refit(OverlayValueType place)
  {
    if (_function == null || place == _shownFor)
      return;
    _shownFor = place;
    OverlayPiece blank = OverlayFunctions.Blank(_function.Key);
    OverlayValueType gives = _function.FollowsPlace ? place : _function.Gives;
    Form.Show(blank, gives, null, false, _samples, UiTheme.Accent, false, false);
  }
}
