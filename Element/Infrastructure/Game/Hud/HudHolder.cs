using UnityEngine;

namespace Element.Infrastructure.Game.Hud;

/// <summary>
/// The object Element puts around one of the game's HUD pieces: as large as
/// the piece's old parent, so the piece keeps its place inside it, and moved
/// and faded in its stead. The game goes on placing, animating and switching
/// the piece itself; none of that touches the holder.
/// </summary>
internal sealed class HudHolder : MonoBehaviour
{
  private RectTransform _rect;
  private CanvasGroup _group;

  public RectTransform Rect => _rect;

  /// <summary>Puts a holder around <paramref name="piece"/>, where it was in its parent; its own when it has one.</summary>
  public static HudHolder Around(RectTransform piece)
  {
    if (piece == null || piece.parent is not RectTransform parent)
      return null;
    HudHolder existing = parent.GetComponent<HudHolder>();
    if (existing != null)
      return existing;
    GameObject made = new("Element " + piece.name, typeof(RectTransform), typeof(CanvasGroup));
    made.layer = piece.gameObject.layer;
    HudHolder holder = made.AddComponent<HudHolder>();
    holder._rect = (RectTransform)made.transform;
    holder._group = made.GetComponent<CanvasGroup>();
    RectTransform rect = holder._rect;
    rect.SetParent(parent, false);
    rect.SetSiblingIndex(piece.GetSiblingIndex());
    rect.anchorMin = Vector2.zero;
    rect.anchorMax = Vector2.one;
    rect.pivot = new Vector2(.5f, .5f);
    rect.offsetMin = rect.offsetMax = Vector2.zero;
    rect.localScale = Vector3.one;
    rect.localRotation = Quaternion.identity;
    piece.SetParent(rect, false);
    return holder;
  }

  /// <summary>Moves the piece <paramref name="offset"/> (its canvas's units, down positive) and fades it.</summary>
  public void Set(Vector2 offset, float opacity)
  {
    if (_rect == null)
      return;
    Vector2 position = new(offset.x, -offset.y);
    if (_rect.anchoredPosition != position)
      _rect.anchoredPosition = position;
    if (!Mathf.Approximately(_group.alpha, opacity))
      _group.alpha = opacity;
    // A hidden piece takes no clicks, as the game's buttons in it would.
    bool shown = opacity > 0;
    _group.blocksRaycasts = shown;
    _group.interactable = shown;
  }

  /// <summary>Where the holder has moved the piece, in screen pixels (up positive).</summary>
  public Vector2 ScreenShift
  {
    get
    {
      if (_rect == null || _rect.parent == null)
        return Vector2.zero;
      Vector3 scale = _rect.parent.lossyScale;
      return new Vector2(_rect.anchoredPosition.x * scale.x, _rect.anchoredPosition.y * scale.y);
    }
  }

  /// <summary>Puts the piece back in its old parent, where the holder stood, and goes.</summary>
  public void Release()
  {
    if (_rect == null)
      return;
    Transform parent = _rect.parent;
    int index = _rect.GetSiblingIndex();
    for (int i = _rect.childCount - 1; i >= 0; i--)
    {
      Transform child = _rect.GetChild(i);
      child.SetParent(parent, false);
      child.SetSiblingIndex(index);
    }
    Destroy(gameObject);
    _rect = null;
  }
}
