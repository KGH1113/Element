using Element.Presentation.OverlayEditor.Parts.Dock.Functions;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Keypad;

/// <summary>One key: a capsule that fills its cell, faint and with its label dimmed while it can't be pressed.</summary>
internal sealed class KeypadKeyView : View<KeypadKeyViewModel>
{
  private readonly FunctionFormViewModel _function;
  private readonly int _row;
  private readonly float _size;
  private readonly float _height;
  private readonly float _radius;
  private readonly UiColor _fill,
    _offFill,
    _ink,
    _offInk;

  /// <param name="size">The label's size.</param>
  /// <param name="height">How tall it is: a key of the pad, or of a shorter row.</param>
  /// <param name="radius">How round its corners are; a capsule for none.</param>
  public KeypadKeyView(
    KeypadKeyViewModel vm,
    float size,
    float height = KeypadView.PadKeyHeight,
    float radius = -1,
    FunctionFormViewModel function = null,
    int row = -1
  )
    : base(vm)
  {
    _function = function;
    _row = row;
    _size = size;
    _height = height;
    _radius = radius < 0 ? height / 2 : radius;
    Color accent = UiPalette.SoftAccent;
    // Opaque, so the overlay behind never shows through a key.
    _fill = UiPalette.EditorControl;
    _offFill = UiPalette.EditorControlOff;
    Color ink = vm.Symbol ? accent : UiPalette.Foreground;
    _ink = ink;
    _offInk = new Color(ink.r, ink.g, ink.b, .3f);
  }

  public override View Body => Key().Frame(height: _height);

  private View Key()
  {
    View key = Surface();
    if (_function?.Shapes is { } motion)
    {
      key = FunctionMotionView.Move(key, _function.Slot(0), FunctionMotion.Key(VM.Character));
      if (_row >= 0)
      {
        bool arithmetic = VM.Character is '/' or '*' or '-' or '+';
        // On the way back, the full function takes over its four operators.
        if (arithmetic)
          key = key.Hidden(() => motion.Closing.Value && motion.HasOperatorRow.Value);
        State<float> visibility = motion.KeyRows[_row];
        key = key.Opacity(() =>
            visibility.Value * (arithmetic && motion.HasOperatorRow.Value ? 1 : motion.KeyOpacity.Value)
          )
          .AllowsHitTesting(() =>
            visibility.Value > .5f && ((arithmetic && motion.HasOperatorRow.Value) || motion.KeyOpacity.Value > .4f)
          );
      }
    }
    return key;
  }

  private View Surface() =>
    Button(
        Label().Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity),
        () => VM.Press,
        ButtonStyle.Plain
      )
      .Background(() => VM.Enabled.Value ? _fill : _offFill, _radius)
      .Named(VM.Name);

  private View Label() =>
    VM.Character == '\b'
      ? Image(ElementIcons.Of(UiIconKind.Backspace), 24).Foreground(() => VM.Enabled.Value ? _ink : _offInk)
    // An operator's icon is as large as a comparison's; other icons a little smaller.
    : VM.Icon is { } icon
      ? Image(ElementIcons.Of(icon), VM.Symbol ? 24 : 20).Foreground(() => VM.Enabled.Value ? _ink : _offInk)
    : VM.Saying != null
      ? UI.Text(() => VM.Saying.Value)
        .Font(Font.Body.Sized(_size))
        .Foreground(() => VM.Enabled.Value ? _ink : _offInk)
        .LineLimit(1)
    : UI.Text(VM.Label).Font(Font.Body.Sized(_size)).Foreground(() => VM.Enabled.Value ? _ink : _offInk).LineLimit(1);
}
