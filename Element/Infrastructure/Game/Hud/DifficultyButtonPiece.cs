using Element.Domain.Layout;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Infrastructure.Game.Hud;

/// <summary>
/// The level editor's difficulty button, left of No Fail: a bullseye on a
/// box that changes it. While the level plays the box slides down out of
/// sight and only the bullseye stays.
/// </summary>
internal sealed class DifficultyButtonPiece : HudPiece
{
  public DifficultyButtonPiece()
    : base(GameParts.DifficultyButton) { }

  private static EditorDifficultySelector Selector(RectTransform root) =>
    root != null ? root.GetComponent<EditorDifficultySelector>() : null;

  protected override RectTransform FindRoot()
  {
    scnEditor editor = scnEditor.instance;
    EditorDifficultySelector selector = editor != null ? editor.editorDifficultySelector : null;
    return selector != null ? selector.transform as RectTransform : null;
  }

  protected override bool Shows(RectTransform root) => root.gameObject.activeSelf;

  protected override bool DrawnNow(RectTransform root)
  {
    Image bullseye = Selector(root)?.bullseyeImage;
    return bullseye != null && bullseye.enabled;
  }

  protected override bool TryGetContent(RectTransform root, out Rect world)
  {
    EditorDifficultySelector selector = Selector(root);
    world = WorldRect(root);
    if (selector == null || selector.bullseyeImage == null)
      return true;
    world = WorldRect(selector.bullseyeImage.rectTransform);
    // The box counts while it is up, not while it is slid away for playing.
    RectTransform box = selector.selectorRectTransform;
    if (box != null && box.anchoredPosition.y > -box.rect.height * .5f)
      world = Union(world, WorldRect(box));
    return true;
  }

  protected override Graphic CopySource(RectTransform root) => Selector(root)?.bullseyeImage;

  // The copy is the bullseye alone, where it stands.
  protected override bool TryGetCopyArea(RectTransform root, out Rect world)
  {
    Image bullseye = Selector(root)?.bullseyeImage;
    world = bullseye != null ? WorldRect(bullseye.rectTransform) : default;
    return bullseye != null;
  }
}
