using System;
using System.Collections.Generic;
using Element.Presentation.Ui.Input;
using UnityEngine;

namespace Element.Presentation.Overlay.Values;

/// <summary>
/// How a key shows in a text, by its Unity key name: "K", ";", "Shift". The
/// same labels the settings' shortcut fields use; each name is worked out
/// once, so texts redrawn every frame allocate nothing for their keys.
/// </summary>
internal static class OverlayKeyLabels
{
  private static readonly Dictionary<string, string> Labels = new(StringComparer.Ordinal);

  public static string Label(string name)
  {
    if (string.IsNullOrEmpty(name))
      return string.Empty;
    if (Labels.TryGetValue(name, out string label))
      return label;
    label = Enum.TryParse(name, false, out KeyCode key) ? ShortcutKeys.KeyLabel(key) : name;
    Labels[name] = label;
    return label;
  }
}
