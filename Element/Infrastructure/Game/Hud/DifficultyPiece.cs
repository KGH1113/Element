using Element.Domain.Layout;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Infrastructure.Game.Hud;

/// <summary>
/// The difficulty at the bottom right. Before a level starts it slides in with
/// arrows to change it; while playing only its mark stays. The mark is the piece.
/// </summary>
internal sealed class DifficultyPiece : HudPiece
{
  // Where the game keeps the box: out of sight until it first shows, its mark only while playing.
  private const float ParkedX = 600,
    PlayingX = 335;

  public DifficultyPiece()
    : base(GameParts.Difficulty) { }

  private static Image Mark
  {
    get
    {
      scrUIController ui = scrUIController.instance;
      return ui != null && ui.difficultyImage != null ? ui.difficultyImage : null;
    }
  }

  protected override RectTransform FindRoot()
  {
    scrUIController ui = scrUIController.instance;
    return ui != null && ui.difficultyContainer != null ? ui.difficultyContainer : null;
  }

  protected override bool DrawnNow(RectTransform root)
  {
    Image mark = Mark;
    return mark != null && mark.enabled && root.anchoredPosition.x < ParkedX - 1;
  }

  protected override bool TryGetContent(RectTransform root, out Rect world)
  {
    Image mark = Mark;
    world = mark != null ? WorldRect(mark.rectTransform) : WorldRect(root);
    // Not shown yet, it is where its mark stays while a level plays.
    if (root.anchoredPosition.x >= ParkedX - 1 || !root.gameObject.activeSelf)
    {
      float scale = root.parent != null ? root.parent.lossyScale.x : 1;
      world.x += (PlayingX - root.anchoredPosition.x) * scale;
    }
    return true;
  }

  protected override Graphic CopySource(RectTransform root) => Mark;
}
