using Element.Domain.Overlay.Functions;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using ElementUI;
using static ElementUI.UI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions
{

/// <summary>
/// The picked function's input method, in the keypad's place: each function
/// drawn the way it reads best. A slot clicked anywhere on it is gone into,
/// and the function folds into a strip over that slot's input method.
/// </summary>
internal sealed class FunctionFormView : View<FunctionFormViewModel>
{
  private readonly float _height;

  /// <param name="height">How tall a place it has; under a folded function's strip it is lower.</param>
  public FunctionFormView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => _height = height;

  public override View Body =>
    Switch(() => VM.Key.Value, key => Method(key))
      // "No" is a shake, not a sentence.
      .Offset(x: () => VM.Shake.X)
      .Frame(width: KeypadView.Width, height: _height, alignment: Alignment.Top);

  private View Method(string key) =>
    key switch
    {
      OverlayFunctions.If => new ConditionView(VM, _height),
      OverlayFunctions.All or OverlayFunctions.Any => new ListView(VM, _height),
      OverlayFunctions.Comparison => new ComparisonView(VM, _height),
      OverlayFunctions.Map => new MapView(VM, _height),
      OverlayFunctions.Clamp => new ClampView(VM, _height),
      OverlayFunctions.Min or OverlayFunctions.Max => new MinMaxView(VM, _height),
      OverlayFunctions.Round or OverlayFunctions.Floor or OverlayFunctions.Ceil => new RoundView(VM, _height),
      OverlayFunctions.Abs => new AbsView(VM, _height),
      OverlayFunctions.Mod => new ModView(VM, _height),
      OverlayFunctions.Mix => new MixView(VM, _height),
      OverlayFunctions.Tone => new ToneView(VM, _height),
      OverlayFunctions.NumText => new NumTextView(VM, _height),
      OverlayFunctions.Cut => new CutView(VM, _height),
      OverlayFunctions.Rep => new RepView(VM, _height),
      OverlayFunctions.Steps => new StepsView(VM, _height),
      OverlayFunctions.Pick => new PickView(VM, _height),
      _ => Spacer().Frame(width: KeypadView.Width, height: _height),
    };
}

}
