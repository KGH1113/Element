using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Element.Presentation.Settings.JudgmentLimit;

/// <summary>
/// The pointer and the keyboard on one band of the judgment meter. It answers as the pointer
/// goes down, and hears a press held on another band come over it.
/// </summary>
internal sealed class JudgmentBandInput : Selectable, IInitializePotentialDragHandler, IDragHandler, ISubmitHandler
{
  public Action Pressed,
    Entered,
    Released,
    Submitted;
  public Action<bool> Hovered;

  public override void OnPointerDown(PointerEventData data)
  {
    base.OnPointerDown(data);
    if (data.button == PointerEventData.InputButton.Left && IsInteractable())
      Pressed?.Invoke();
  }

  public override void OnPointerUp(PointerEventData data)
  {
    base.OnPointerUp(data);
    if (data.button == PointerEventData.InputButton.Left)
      Released?.Invoke();
  }

  public override void OnPointerEnter(PointerEventData data)
  {
    base.OnPointerEnter(data);
    Hovered?.Invoke(true);
    if (IsInteractable())
      Entered?.Invoke();
  }

  public override void OnPointerExit(PointerEventData data)
  {
    base.OnPointerExit(data);
    Hovered?.Invoke(false);
  }

  // The drag is this band's, or the page behind it would scroll and end the press.
  public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;

  public void OnDrag(PointerEventData data) { }

  public void OnSubmit(BaseEventData data)
  {
    if (IsInteractable())
      Submitted?.Invoke();
  }

  // Hidden, it hears neither the pointer leave nor the press end.
  protected override void OnDisable()
  {
    Hovered?.Invoke(false);
    Released?.Invoke();
    base.OnDisable();
  }
}
