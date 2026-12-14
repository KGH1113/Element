using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts.Formula;

namespace Element.Presentation.OverlayEditor.Parts.Dock;

/// <summary>
/// Everything the input dock asks for, and the only way out of it: a key
/// typed, a piece picked on the line, a piece's ×, a value clicked, and a
/// value let go on its line. The
/// editor that shows the dock answers each one; the dock never changes what
/// is edited itself, it shows what the editor tells it
/// (<see cref="InputDockViewModel.Show"/>).
/// </summary>
internal interface IInputDockActions
{
  /// <summary>A key typed on the keypad: a digit, the point, an operator, a comparison, or '\b' for backspace.</summary>
  void Press(char key);

  /// <summary>
  /// Something on the line clicked: piece <paramref name="index"/> of the
  /// variable <paramref name="route"/> leads to, or with -1 that variable
  /// itself (an empty slot, where a value then goes).
  /// </summary>
  void SelectAt(IReadOnlyList<FormulaStep> route, int index);

  /// <summary>The keyboard input method typed: the picked words become <paramref name="words"/>.</summary>
  void Words(string words);

  /// <summary>The switch input method: the picked true or false becomes <paramref name="value"/>.</summary>
  void Switch(bool value);

  /// <summary>The nine points: the picked point becomes <paramref name="point"/>.</summary>
  void Point(OverlayGrowth point);

  /// <summary>A key pressed on the keyboard, by Unity's name for it, goes into the key open.</summary>
  void Key(string name);

  /// <summary>Another element's storage, picked from their list, takes the place of the one to pick.</summary>
  void PickStorage(OverlayValueDefinition storage);

  /// <summary>Slot <paramref name="slot"/> of the picked function now holds <paramref name="number"/>: digits' decimals and whole digits, pressed on its number.</summary>
  void SetSlot(int slot, double number);

  /// <summary>
  /// A slot of the picked function clicked in its input method: the dock
  /// goes into it, its line and input method that slot's from then on.
  /// </summary>
  void Enter(int slot);

  /// <summary>
  /// A part of a comparison list's row clicked: the dock goes into row
  /// <paramref name="slot"/>, then into slot <paramref name="inner"/> of the comparison it holds.
  /// </summary>
  void EnterInner(int slot, int inner);

  /// <summary>
  /// Another slot of the function the dock is inside, clicked on its folded
  /// strip: the dock goes straight there, without coming out in between.
  /// </summary>
  void Hop(int slot);

  /// <summary>The strip's back: out of the function folded over the input method, which is picked again.</summary>
  void Leave();

  /// <summary>Another slot of the function opened up around the dock's input method, pressed in it.</summary>
  void HopInside(int slot);

  /// <summary>The opened-up function's back: out of its slot, the function picked again.</summary>
  void LeaveInside();

  /// <summary>The picked function becomes <paramref name="key"/>, one of its family.</summary>
  void SetFunction(string key);

  /// <summary>One more of what repeats in the picked function.</summary>
  void Grow();

  /// <summary>The group of repeating slots slot <paramref name="slot"/> of the picked function is in goes.</summary>
  void Shrink(int slot);

  /// <summary>The × on the picked piece: it is taken out.</summary>
  void Remove();

  /// <summary>A value clicked, or found by the search and picked with Enter.</summary>
  void Pick(OverlayValueDefinition value);
}
