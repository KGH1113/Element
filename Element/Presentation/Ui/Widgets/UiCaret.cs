using Element.Presentation.Ui.Theme;
using TMPro;
using UnityEngine;

namespace Element.Presentation.Ui.Widgets;

/// <summary>
/// The caret of a field typed into in the editors: in the highlight color
/// and two units wide, so where the typing goes is plain on the dark, with
/// the selection a wash of the same color.
/// </summary>
internal static class UiCaret
{
  public static void Show(TMP_InputField field)
  {
    if (field == null)
      return;
    // ElementUI attaches TMP_InputField before wiring the text and viewport.
    // TMP creates its caret renderer only in OnEnable with both already set.
    if (
      field.isActiveAndEnabled
      && !field.isFocused
      && field.textComponent != null
      && field.textViewport != null
      && field.textViewport.GetComponentInChildren<TMP_SelectionCaret>(true) == null
    )
    {
      field.enabled = false;
      field.enabled = true;
    }
    Color accent = UiPalette.SoftAccent;
    field.customCaretColor = true;
    field.caretColor = accent;
    field.caretWidth = 2;
    field.caretBlinkRate = .9f;
    accent.a = .35f;
    field.selectionColor = accent;
    // A newly mounted, empty input hasn't received a value change yet.
    // Ask TMP to create its terminal character for the first click.
    if (field.textComponent != null && string.IsNullOrEmpty(field.textComponent.text))
      field.ForceLabelUpdate();
  }
}
