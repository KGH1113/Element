using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Element.Presentation.Ui.Widgets;

/// <summary>
/// Lets the mouse wheel scroll a scroll view that only scrolls sideways:
/// the wheel down goes right, up goes left; a trackpad's own sideways swipe
/// goes its way. The scroll view's own wheel is turned off, so the two never
/// both move it.
/// </summary>
internal sealed class UiSidewaysWheel : MonoBehaviour, IScrollHandler
{
  // How far one notch of the wheel moves it, as the editor's lists move.
  private const float Notch = 34;

  private ScrollRect _scroll;
  private System.Action _moved;
  private float _width = -1,
    _x = float.NaN,
    _view = -1;

  /// <summary>
  /// The wheel on <paramref name="scroll"/>, which then scrolls sideways
  /// only. <paramref name="moved"/> is told once its content is laid out
  /// wider or narrower, or stands elsewhere, as its cues need.
  /// </summary>
  public static void Add(ScrollRect scroll, System.Action moved = null)
  {
    if (scroll == null || scroll.GetComponent<UiSidewaysWheel>() != null)
      return;
    scroll.horizontal = true;
    scroll.vertical = false;
    scroll.scrollSensitivity = 0;
    UiSidewaysWheel wheel = scroll.gameObject.AddComponent<UiSidewaysWheel>();
    wheel._scroll = scroll;
    wheel._moved = moved;
  }

  // A sideways scroll view's content is laid out without telling its size: once a frame, only a size or a
  // place that changed is passed on, so nothing more is done while nothing moves.
  private void LateUpdate()
  {
    if (_moved == null || _scroll == null || _scroll.content == null)
      return;
    RectTransform content = _scroll.content;
    RectTransform viewport = _scroll.viewport != null ? _scroll.viewport : (RectTransform)_scroll.transform;
    float width = content.rect.width,
      x = content.anchoredPosition.x,
      view = viewport.rect.width;
    if (width == _width && x == _x && view == _view)
      return;
    _width = width;
    _x = x;
    _view = view;
    _moved();
  }

  public void OnScroll(PointerEventData data)
  {
    if (_scroll == null || _scroll.content == null)
      return;
    RectTransform viewport = _scroll.viewport != null ? _scroll.viewport : (RectTransform)_scroll.transform;
    float range = _scroll.content.rect.width - viewport.rect.width;
    if (range <= .5f)
      return;
    Vector2 delta = data.scrollDelta;
    // The wheel's up and down, or a sideways swipe where that is the larger.
    float notches = Mathf.Abs(delta.y) >= Mathf.Abs(delta.x) ? -delta.y : delta.x;
    if (notches == 0)
      return;
    _scroll.StopMovement();
    _scroll.horizontalNormalizedPosition = Mathf.Clamp01(_scroll.horizontalNormalizedPosition + notches * Notch / range);
  }
}
