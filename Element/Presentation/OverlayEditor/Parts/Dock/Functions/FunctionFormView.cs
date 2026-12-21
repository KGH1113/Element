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

  /// <param name="height">The height available to the form and its optional operator row.</param>
  public FunctionFormView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => _height = height;

  // The dock keeps its operator row in place while nested forms change above it.
  public override View Body =>
    Switch(
        () => VM.Calculates.Value,
        calculates => Forms(calculates ? _height - KeypadView.ShortHeight - KeypadView.Gap : _height)
      )
      // "No" is a shake, not a sentence.
      .Offset(x: () => VM.Shake.X)
      .Frame(width: KeypadView.Width, height: _height, alignment: Alignment.Top);

  private View Forms(float height) => Switch(() => VM.Key.Value, key => Method(key, height));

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
      OverlayFunctions.Previous => new PreviousView(VM, height),
      OverlayFunctions.Items => new ItemsView(VM, height),
      _ => Spacer().Frame(width: KeypadView.Width, height: height),
    };
}
