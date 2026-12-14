using System.Linq;
using Element.Domain.Overlay.Functions;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using ElementUI;
using static ElementUI.UI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// The picked function's input method, in the keypad's place: each function
/// drawn the way it reads best. A slot clicked anywhere on it is gone into,
/// and the function folds into a strip over that slot's input method. Under
/// a function that gives a number to calculate with, the keypad's four
/// operators stand small: one goes after the function, as the keyboard's
/// operators do.
/// </summary>
internal sealed class FunctionFormView : View<FunctionFormViewModel>
{
  private readonly float _height;
  private readonly KeypadKeyViewModel[] _operators;

  /// <param name="height">How tall a place it has; under a folded function's strip it is lower.</param>
  /// <param name="keypad">The keypad whose operators stand small under a function that gives a number; none on a card.</param>
  public FunctionFormView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight, KeypadViewModel keypad = null)
    : base(vm)
  {
    _height = height;
    _operators =
      keypad == null
        ? System.Array.Empty<KeypadKeyViewModel>()
        : new[] { '/', '*', '-', '+' }.Select(op => keypad.Keys.First(key => key.Character == op)).ToArray();
  }

  public override View Body =>
    Switch(
        () => _operators.Length > 0 && VM.Calculates.Value,
        calculates =>
          calculates
            ? VStack(spacing: KeypadView.Gap, Forms(_height - KeypadView.ShortHeight - KeypadView.Gap), Operators())
            : Forms(_height)
      )
      // "No" is a shake, not a sentence.
      .Offset(x: () => VM.Shake.X)
      .Frame(width: KeypadView.Width, height: _height, alignment: Alignment.Top);

  private View Forms(float height) => Switch(() => VM.Key.Value, key => Method(key, height));

  // The keypad's four operators, small, as a row under the function: one goes after it, and the keypad takes over.
  private View Operators() =>
    HStack(
        spacing: KeypadView.Gap,
        _operators
          .Select(key => (View)new KeypadKeyView(key, 18, KeypadView.ShortHeight).Frame(maxWidth: float.PositiveInfinity))
          .ToArray()
      )
      .Frame(width: KeypadView.Width, height: KeypadView.ShortHeight);

  private View Method(string key, float height) =>
    key switch
    {
      OverlayFunctions.If => new ConditionView(VM, height),
      OverlayFunctions.All or OverlayFunctions.Any => new ListView(VM, height),
      OverlayFunctions.Comparison => new ComparisonView(VM, height),
      OverlayFunctions.Map => new MapView(VM, height),
      OverlayFunctions.Round or OverlayFunctions.Floor or OverlayFunctions.Ceil => new RoundView(VM, height),
      OverlayFunctions.Mod => new ModView(VM, height),
      OverlayFunctions.Mix => new MixView(VM, height),
      OverlayFunctions.Tone => new ToneView(VM, height),
      OverlayFunctions.Cut => new CutView(VM, height),
      OverlayFunctions.Steps => new StepsView(VM, height),
      OverlayFunctions.TimeText => new TimeTextView(VM, height),
      OverlayFunctions.Has => new HasView(VM, height),
      OverlayFunctions.Count => new CountView(VM, height),
      OverlayFunctions.Changed => new ChangedView(VM, height),
      OverlayFunctions.Items => new ItemsView(VM, height),
      _ => Spacer().Frame(width: KeypadView.Width, height: height),
    };
}
