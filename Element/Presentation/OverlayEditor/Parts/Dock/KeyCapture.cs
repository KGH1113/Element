using System;
using System.Collections.Generic;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Parts.Dock;

/// <summary>
/// The key input method takes the next key pressed, whatever it is: Shift,
/// Enter and Backspace too, which the editor's own keys would otherwise
/// act on. Esc alone is the editor's, closing without a key. Read from the
/// keyboard once a frame while a key is open.
/// </summary>
internal static class KeyCapture
{
  private static readonly KeyCode[] Keyboard = KeyboardKeys();

  /// <summary>The key pressed this frame, by Unity's name; false for none (or for Esc).</summary>
  public static bool TryPressed(out string name)
  {
    name = null;
    if (!Input.anyKeyDown)
      return false;
    foreach (KeyCode key in Keyboard)
      if (Input.GetKeyDown(key))
      {
        name = key.ToString();
        return true;
      }
    return false;
  }

  // The keyboard's keys, Esc left out: everything before the mouse buttons.
  private static KeyCode[] KeyboardKeys()
  {
    List<KeyCode> keys = new();
    foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
      if (key > KeyCode.None && key < KeyCode.Mouse0 && key != KeyCode.Escape && !keys.Contains(key))
        keys.Add(key);
    return keys.ToArray();
  }
}
