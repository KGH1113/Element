using Element.Domain.Layout;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Infrastructure.Game.Hud;

/// <summary>"Alpha Build" at the top right: the game shows it on its test branches only.</summary>
internal sealed class BuildLabelPiece : HudPiece
{
  public BuildLabelPiece()
    : base(GameParts.BuildLabel) { }

  protected override RectTransform FindRoot()
  {
    // Scene objects only; FindObjectsOfTypeAll would give the prefab assets too.
    foreach (
      scrEnableIfBeta label in Object.FindObjectsByType<scrEnableIfBeta>(
        FindObjectsInactive.Include,
        FindObjectsSortMode.None
      )
    )
      if (label != null && label.GetComponent<TMP_Text>() != null)
        return label.transform as RectTransform;
    return null;
  }

  // The game switches it on for test branches as it wakes; on others it stays off.
  protected override bool Shows(RectTransform root) => root.gameObject.activeSelf;

  protected override bool DrawnNow(RectTransform root)
  {
    TMP_Text text = root.GetComponent<TMP_Text>();
    return text != null && text.enabled && !string.IsNullOrEmpty(text.text);
  }

  protected override bool TryGetContent(RectTransform root, out Rect world)
  {
    TMP_Text text = root.GetComponent<TMP_Text>();
    world = WorldRect(root);
    if (text == null || string.IsNullOrEmpty(text.text))
      return true;
    // Its box is far wider than its words: the words are what is picked.
    Bounds bounds = text.textBounds;
    if (bounds.size.x > 0 && bounds.size.y > 0)
      world = WorldRect(root, new Rect(bounds.min.x, bounds.min.y, bounds.size.x, bounds.size.y));
    return true;
  }

  protected override Graphic CopySource(RectTransform root) => root.GetComponent<TMP_Text>();
}
