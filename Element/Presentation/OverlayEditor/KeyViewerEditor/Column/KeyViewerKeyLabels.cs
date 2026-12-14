using Element.Presentation.Ui.Input;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>What a key shows on it when it is bound to a key just pressed: "K", ";", "Shift", "M1".</summary>
internal static class KeyViewerKeyLabels
{
  public static string Of(KeyCode key) =>
    key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6 ? "M" + (key - KeyCode.Mouse0 + 1) : ShortcutKeys.KeyLabel(key);
}
