using System.Collections.Generic;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.Ui.Graphics;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Keypad;

/// <summary>
/// Large keys for a number: 0–9, a point, + − × ÷ and backspace. A key that
/// would do nothing can't be pressed and reads dimmed;
/// each key follows the variable by itself. A pressed key goes up as the
/// dock's <see cref="IInputDockActions"/>. <see cref="KeypadView"/> draws it.
/// </summary>
internal sealed class KeypadViewModel : ViewModel
{
  // Display symbols and the characters they type, row by row; backspace is '\b'.
  private static readonly (string Label, char Key)[] Layout =
  {
    ("7", '7'),
    ("8", '8'),
    ("9", '9'),
    ("÷", '/'),
    ("4", '4'),
    ("5", '5'),
    ("6", '6'),
    ("×", '*'),
    ("1", '1'),
    ("2", '2'),
    ("3", '3'),
    ("−", '-'),
    (".", '.'),
    ("0", '0'),
    ("", '\b'),
    ("+", '+'),
  };

  /// <param name="actions">Where a pressed key goes.</param>
  /// <param name="editing">The variable open: what it can take next lets a key be pressed.</param>
  /// <param name="time">The keypad of a time: over the grid, the colon between hours, minutes and seconds.</param>
  public KeypadViewModel(IInputDockActions actions, FormulaEditing editing, bool time = false)
  {
    KeypadKeyViewModel[] keys = new KeypadKeyViewModel[Layout.Length];
    for (int i = 0; i < keys.Length; i++)
    {
      (string label, char key) = Layout[i];
      keys[i] = Own(
        new KeypadKeyViewModel(
          "Key " + (key == '\b' ? "backspace" : label),
          label,
          key,
          // The last column, the operators, reads as a group.
          i % 4
            == 3,
          () => actions.Press(key),
          () => CanPress(editing, key),
          icon: OperatorIcon(key)
        )
      );
    }
    Keys = keys;
    if (time)
    {
      Short = new[]
      {
        Own(
          new KeypadKeyViewModel("Key colon", ":", ':', true, () => actions.Press(':'), () => CanPress(editing, ':'))
        ),
      };
      return;
    }
    // Over the grid, a short row: a group opens and closes, remainder and power.
    Short = new[]
    {
      Own(new KeypadKeyViewModel("Key (", "(", '(', true, () => actions.Press('('), () => CanPress(editing, '('))),
      Own(new KeypadKeyViewModel("Key )", ")", ')', true, () => actions.Press(')'), () => CanPress(editing, ')'))),
      Own(new KeypadKeyViewModel("Key %", "%", '%', true, () => actions.Press('%'), () => CanPress(editing, '%'))),
      Own(
        new KeypadKeyViewModel(
          "Key power",
          "^",
          '^',
          true,
          () => actions.Press('^'),
          () => CanPress(editing, '^'),
          icon: UiIconKind.Power
        )
      ),
    };
  }

  /// <summary>The sixteen keys of the grid, row by row: digits, the point, backspace and the operators.</summary>
  public readonly IReadOnlyList<KeypadKeyViewModel> Keys;

  /// <summary>The short row over the grid: ( ) remainder and power.</summary>
  public readonly IReadOnlyList<KeypadKeyViewModel> Short;

  // The operators are drawn, all four alike; the digits are the font's.
  private static UiIconKind? OperatorIcon(char key) =>
    key switch
    {
      '+' => UiIconKind.Add,
      '-' => UiIconKind.Subtract,
      '*' => UiIconKind.Multiply,
      '/' => UiIconKind.Divide,
      _ => null,
    };

  // A key can be pressed while it would do something: backspace while there
  // is something to take back, the rest while the variable takes them.
  [Pure]
  private static bool CanPress(FormulaEditing editing, char key) =>
    key == '\b' ? editing.CanErase : editing.CanPress(key);

  /// <summary>
  /// Keyboard keys that act like the keypad: digits, point, + - * /,
  /// backspace, and in the operator slot &lt; &gt; = ! (&lt; or &gt; then =
  /// make ≤ or ≥).
  /// </summary>
  public static bool TryKeyboard(Event e, FormulaEditing editing, out char key)
  {
    key = '\0';
    if (e.keyCode == KeyCode.Backspace || e.keyCode == KeyCode.Delete)
    {
      key = '\b';
      return true;
    }
    char c = e.character;
    if (char.IsDigit(c) || c == '.' || c == ',')
    {
      key = c == ',' ? '.' : c;
      return true;
    }
    if (c == '(' || c == ')' || c == ':')
    {
      key = c;
      return true;
    }
    if (editing != null && editing.Active && editing.Kind == OverlayValueType.Compare)
    {
      OverlayPiece current = editing.Working.Count == 1 ? editing.Working[0] : null;
      key = c switch
      {
        '<' or '>' => c,
        '!' => '≠',
        '=' when current?.Op == '<' => '≤',
        '=' when current?.Op == '>' => '≥',
        '=' => '=',
        _ => '\0',
      };
      return key != '\0';
    }
    char op = OverlayVariable.NormalizeOperator(c);
    if (op == '\0')
      return false;
    key = op;
    return true;
  }
}
