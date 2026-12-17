using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementUI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>An inset editor with the same outline, click target and focus treatment in the inspector and layout picker.</summary>
internal static class KeyViewerField
{
  private const float Height = 28,
    FontSize = 13;
  private static readonly UiColor Rest = new Color(.105f, .105f, .118f);
  private static readonly UiColor Line = new Color(1, 1, 1, .12f);

  public static View Make(View field, string name, float? width, bool selectAll = false, bool revealOnFocus = true)
  {
    var focused = new State<bool>(false);
    UiColor accent = UiPalette.SoftAccent;
    return field
      .TextFieldStyle(TextFieldStyle.Plain)
      .SelectAllOnFocus(selectAll)
      .OnFocusChanged(active =>
      {
        focused.Value = active;
        if (active && revealOnFocus)
          RevealSelection();
      })
      .Configure<TMP_InputField>(Prepare)
      .Named(name)
      .Font(Font.Body.Sized(FontSize))
      .Frame(width: width, maxWidth: width.HasValue ? null : float.PositiveInfinity, height: Height)
      .Background(Rest, 6)
      .Overlay(RoundedRectangle(6).Stroke(() => focused.Value ? accent : Line, 1).AllowsHitTesting(false));
  }

  // A row may be partly visible at the edge of the inspector. Keep the
  // whole input and its focus ring in view without moving any other rows.
  private static void RevealSelection()
  {
    var selected = EventSystem.current?.currentSelectedGameObject;
    if (selected == null || !selected.TryGetComponent<TMP_InputField>(out var field))
      return;
    var scroll = field.GetComponentInParent<ScrollRect>();
    if (scroll == null || scroll.viewport == null || scroll.content == null)
      return;
    var viewport = scroll.viewport;
    RectTransform rect = field.targetGraphic.rectTransform;
    float middle = viewport.InverseTransformPoint(rect.TransformPoint(rect.rect.center)).y;
    const float edge = Height / 2 + 4;
    float change = Mathf.Clamp(middle, viewport.rect.yMin + edge, viewport.rect.yMax - edge) - middle;
    scroll.StopMovement();
    if (Mathf.Abs(change) < .5f)
      return;
    Vector2 offset = scroll.content.anchoredPosition;
    float room = Mathf.Max(0, scroll.content.rect.height - viewport.rect.height);
    offset.y = Mathf.Clamp(offset.y + change, 0, room);
    scroll.content.anchoredPosition = offset;
  }

  private static void Prepare(TMP_InputField field)
  {
    UiCaret.Show(field);
    // The plain text control is 1.3 em tall, centered in a taller frame.
    // Inset the text while allowing a click anywhere in that frame.
    field.textViewport.offsetMin = new Vector2(9, 0);
    field.textViewport.offsetMax = new Vector2(-9, 0);
    const float inset = (FontSize * 1.3f - Height) * .5f;
    field.targetGraphic.raycastPadding = new Vector4(0, inset, 0, inset);
  }
}
