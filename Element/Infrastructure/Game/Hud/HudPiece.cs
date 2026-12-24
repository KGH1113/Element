using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Infrastructure.Game.Hud;

/// <summary>
/// One of the game's HUD pieces: which object of the game it is on this
/// screen, what of it is seen, and what is set on it. The object is found
/// again after a scene loads; a holder around it moves and fades it.
/// </summary>
internal abstract class HudPiece
{
  private readonly Vector3[] _corners = new Vector3[4];
  private RectTransform _root;
  private HudHolder _holder;
  private bool _found;
  private Vector2 _offset;
  private float _opacity = 1;

  protected HudPiece(string id) => Id = id;

  /// <summary>Its <see cref="Domain.Layout.GameParts"/> id.</summary>
  public string Id { get; }

  /// <summary>The game's object this piece moves on this screen; null when the screen has none.</summary>
  protected abstract RectTransform FindRoot();

  /// <summary>Whether the game would draw <paramref name="root"/> on this screen at all.</summary>
  protected virtual bool Shows(RectTransform root) => true;

  /// <summary>Whether the game draws <paramref name="root"/> at the moment.</summary>
  protected abstract bool DrawnNow(RectTransform root);

  /// <summary>What of <paramref name="root"/> is seen, in world space: as the game draws it, or would.</summary>
  protected abstract bool TryGetContent(RectTransform root, out Rect world);

  /// <summary>The graphic a copy is made of; it may be changed after copying to look as it would.</summary>
  protected abstract Graphic CopySource(RectTransform root);

  /// <summary>Where the copy stands, in world space: what is seen of the piece, unless it shows more than its source.</summary>
  protected virtual bool TryGetCopyArea(RectTransform root, out Rect world) => TryGetContent(root, out world);

  /// <summary>Makes a copy of a piece the game isn't drawing now look as it would.</summary>
  protected virtual void Dress(Graphic copy) { }

  /// <summary>The screen changed: the old objects are gone; they are found when next asked for.</summary>
  public void Forget()
  {
    _root = null;
    _holder = null;
    _found = false;
  }

  public bool Has
  {
    get
    {
      RectTransform root = Root;
      return root != null && Shows(root);
    }
  }

  public bool Drawn
  {
    get
    {
      RectTransform root = Root;
      return root != null && Shows(root) && root.gameObject.activeInHierarchy && DrawnNow(root) && _opacity > 0;
    }
  }

  public float PixelsPerUnit
  {
    get
    {
      RectTransform root = Root;
      Transform parent =
        _holder != null ? _holder.Rect
        : root != null ? root.parent
        : null;
      return parent != null ? Mathf.Max(.0001f, parent.lossyScale.x) : 1;
    }
  }

  /// <summary>Screen pixels from the top left, moved as set.</summary>
  public bool TryGetBounds(out Rect bounds)
  {
    bounds = default;
    RectTransform root = Root;
    if (root == null || !Shows(root) || !TryGetContent(root, out Rect world))
      return false;
    if (world.width <= 0 || world.height <= 0)
      return false;
    bounds = new Rect(world.xMin, Screen.height - world.yMax, world.width, world.height);
    return true;
  }

  public void Place(Vector2 offset, float opacity)
  {
    _offset = offset;
    _opacity = opacity;
    Apply();
  }

  /// <summary>Sets on the object what was set on the piece, once it is found; a holder is made only when needed.</summary>
  public void Apply()
  {
    RectTransform root = Root;
    if (root != null)
      _holder = SetOn(root, _holder);
  }

  /// <summary>
  /// Sets the same on <paramref name="other"/>, an object that draws the piece in
  /// place of the screen's own for a while. The piece stays the screen's own.
  /// </summary>
  public void ApplyTo(RectTransform other)
  {
    if (other != null && other != _root)
      SetOn(other, null);
  }

  private HudHolder SetOn(RectTransform root, HudHolder holder)
  {
    bool untouched = _offset == Vector2.zero && Mathf.Approximately(_opacity, 1);
    if (holder == null && !untouched)
      holder = HudHolder.Around(root);
    if (holder != null)
      holder.Set(_offset, _opacity);
    return holder;
  }

  public RectTransform Copy(Transform parent, out Rect screen)
  {
    screen = default;
    RectTransform root = Root;
    Graphic source = root == null || !Shows(root) ? null : CopySource(root);
    if (source == null || !TryGetCopyArea(root, out Rect area) || area.width <= 0 || area.height <= 0)
      return null;
    screen = area;
    // Made under a switched-off holder, the game's behaviours on the copy never
    // wake: they are taken off before it is shown.
    GameObject shelf = new("Element copy shelf");
    shelf.SetActive(false);
    shelf.transform.SetParent(parent, false);
    GameObject copy = Object.Instantiate(source.gameObject, shelf.transform, false);
    copy.name = "Copy: " + Id;
    copy.SetActive(true);
    for (int i = copy.transform.childCount - 1; i >= 0; i--)
      Object.DestroyImmediate(copy.transform.GetChild(i).gameObject);
    foreach (MonoBehaviour behaviour in copy.GetComponents<MonoBehaviour>())
      if (behaviour is not Graphic)
        Object.DestroyImmediate(behaviour);
    Graphic graphic = copy.GetComponent<Graphic>();
    graphic.enabled = true;
    graphic.raycastTarget = false;
    if (!DrawnNow(root))
      Dress(graphic);
    // As large as what is seen of it, in its own units: words stay on one line in it.
    RectTransform rect = (RectTransform)copy.transform;
    Vector3 scale = source.rectTransform.lossyScale;
    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
    rect.sizeDelta = new Vector2(area.width / Mathf.Max(.0001f, scale.x), area.height / Mathf.Max(.0001f, scale.y));
    rect.localRotation = Quaternion.identity;
    if (graphic is Text text)
    {
      text.horizontalOverflow = HorizontalWrapMode.Overflow;
      text.verticalOverflow = VerticalWrapMode.Overflow;
    }
    else if (graphic is TMP_Text words)
    {
      words.textWrappingMode = TextWrappingModes.NoWrap;
      words.overflowMode = TextOverflowModes.Overflow;
    }
    copy.transform.SetParent(parent, false);
    Object.Destroy(shelf);
    return rect;
  }

  /// <summary>Gives the piece back to the game as it was.</summary>
  public void Release()
  {
    if (_holder != null)
      _holder.Release();
    _holder = null;
    _offset = Vector2.zero;
    _opacity = 1;
  }

  /// <summary>The object, found once per screen; after a scene loads, the new screen's.</summary>
  protected RectTransform Root
  {
    get
    {
      // Unity's destroyed objects compare equal to null: a piece gone with its scene is found again.
      if (_found && _root != null)
        return _root;
      _root = FindRoot();
      _found = _root != null;
      _holder = _root != null && _root.parent != null ? _root.parent.GetComponent<HudHolder>() : null;
      if (_found)
        Apply();
      return _root;
    }
  }

  /// <summary>The world rectangle of <paramref name="rect"/>.</summary>
  protected Rect WorldRect(RectTransform rect)
  {
    rect.GetWorldCorners(_corners);
    return Rect.MinMaxRect(_corners[0].x, _corners[0].y, _corners[2].x, _corners[2].y);
  }

  /// <summary>The world rectangle of <paramref name="local"/>, in <paramref name="rect"/>'s own space.</summary>
  protected static Rect WorldRect(RectTransform rect, Rect local)
  {
    Vector3 min = rect.TransformPoint(new Vector3(local.xMin, local.yMin, 0));
    Vector3 max = rect.TransformPoint(new Vector3(local.xMax, local.yMax, 0));
    return Rect.MinMaxRect(
      Mathf.Min(min.x, max.x),
      Mathf.Min(min.y, max.y),
      Mathf.Max(min.x, max.x),
      Mathf.Max(min.y, max.y)
    );
  }

  protected static Rect Union(Rect a, Rect b) =>
    Rect.MinMaxRect(
      Mathf.Min(a.xMin, b.xMin),
      Mathf.Min(a.yMin, b.yMin),
      Mathf.Max(a.xMax, b.xMax),
      Mathf.Max(a.yMax, b.yMax)
    );
}
