using System.Linq;
using Element.Presentation.OverlayEditor.Parts.Dock.Functions;
using ElementUI;
using static ElementUI.UI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Keypad;

/// <summary>
/// The keypad: four columns of capsule keys, the operators in the accent.
/// Its sizes are the right column's and every input method's: they all take
/// its place (<see cref="InputMethodView"/>), the whole of it. Nothing is
/// under it: a value is taken out with the × on its pill, and the field is
/// done with Enter, Esc or a click elsewhere.
/// </summary>
internal sealed class KeypadView : View<KeypadViewModel>
{
  public const float Key = 80,
    Gap = 8,
    Width = 4 * Key + 3 * Gap,
    // The place every input method has.
    Height = 356,
    MethodHeight = Height,
    // A key of the pad: four rows fill the place.
    PadKeyHeight = (MethodHeight - 3 * Gap) / 4,
    // The short row over the grid: ( ), remainder and power.
    ShortHeight = 32;

  private readonly float _keyHeight;

  private readonly FunctionFormViewModel _function;

  /// <param name="keyHeight">How tall a key is: lower where a folded condition has the top of the place.</param>
  public KeypadView(KeypadViewModel vm, float keyHeight = PadKeyHeight, FunctionFormViewModel function = null)
    : base(vm)
  {
    _keyHeight = keyHeight;
    _function = function;
  }

  /// <summary>How tall a key is when the pad has <paramref name="height"/> for its four rows.</summary>
  public static float KeyHeightIn(float height) => (height - 3 * Gap) / 4;

  /// <summary>How tall a key of the grid is when the keypad, its short row too, has <paramref name="height"/>.</summary>
  public static float GridKeyHeightIn(float height) => KeyHeightIn(height - ShortHeight - Gap);

  public override View Body =>
    VStack(
        spacing: Gap,
        Grid(VM.Short.Count, Gap, ShortKeys()).Frame(width: Width, height: ShortHeight),
        Grid(4, Gap, Keys()).Frame(width: Width, height: 4 * _keyHeight + 3 * Gap)
      )
      .Frame(width: Width, height: ShortHeight + Gap + 4 * _keyHeight + 3 * Gap);

  // The same keys as the keypad's last column, laid out below a numeric function.
  public static View Operators(KeypadViewModel keypad, FunctionFormViewModel form) =>
    HStack(
        spacing: Gap,
        keypad
          .Keys.Where(key => key.Symbol)
          .Select(key =>
            new KeypadKeyView(key, 18, ShortHeight, function: form).Frame(maxWidth: float.PositiveInfinity)
          )
          .ToArray()
      )
      .Frame(width: Width, height: ShortHeight)
      .Offset(x: () => form.Shake.X);

  private View[] ShortKeys()
  {
    View[] keys = new View[VM.Short.Count];
    for (int i = 0; i < keys.Length; i++)
      keys[i] = new KeypadKeyView(VM.Short[i], 18, ShortHeight, function: _function, row: 0);
    return keys;
  }

  private View[] Keys()
  {
    View[] keys = new View[VM.Keys.Count];
    for (int i = 0; i < keys.Length; i++)
    {
      KeypadKeyViewModel key = VM.Keys[i];
      keys[i] = new KeypadKeyView(key, key.Symbol ? 24 : 22, _keyHeight, function: _function, row: i / 4 + 1);
    }
    return keys;
  }
}
