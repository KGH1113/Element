using Element.Domain.Layout;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Infrastructure.Game.Hud;

/// <summary>
/// The green "Autoplay" at the top left, and the other words the game writes
/// there (the orange auto tile). Empty while nobody plays for the player.
/// </summary>
internal sealed class AutoplayPiece : HudPiece
{
  // The game's own green for it.
  private static readonly Color Green = new(.106f, 1f, 0f, 1f);

  public AutoplayPiece()
    : base(GameParts.Autoplay) { }

  private static Text Words(RectTransform root) => root != null ? root.GetComponent<Text>() : null;

  protected override RectTransform FindRoot()
  {
    scrUIController ui = scrUIController.instance;
    return ui != null && ui.txtDebug != null ? ui.txtDebug.rectTransform : null;
  }

  protected override bool DrawnNow(RectTransform root)
  {
    Text text = Words(root);
    return text != null && text.enabled && !string.IsNullOrEmpty(text.text);
  }

  protected override bool TryGetContent(RectTransform root, out Rect world)
  {
    world = default;
    Text text = Words(root);
    if (text == null)
      return false;
    // Empty, it is measured with the words it shows when the game plays itself.
    string words = DrawnNow(root) ? text.text : Sample;
    world = WorldRect(root, Extent(text, words));
    return true;
  }

  protected override Graphic CopySource(RectTransform root) => Words(root);

  protected override void Dress(Graphic copy)
  {
    if (copy is not Text text)
      return;
    text.text = Sample;
    text.color = Green;
  }

  private static string Sample => RDString.Get("status.autoplay");

  // Where words of this text land in its box, by its alignment, in its own space.
  private static Rect Extent(Text text, string words)
  {
    Rect box = text.rectTransform.rect;
    float pixels = text.pixelsPerUnit > 0 ? text.pixelsPerUnit : 1;
    TextGenerator generator = text.cachedTextGeneratorForLayout;
    float width = generator.GetPreferredWidth(words, text.GetGenerationSettings(Vector2.zero)) / pixels;
    float height =
      generator.GetPreferredHeight(words, text.GetGenerationSettings(new Vector2(Mathf.Max(width, box.width), 0)))
      / pixels;
    int column = (int)text.alignment % 3,
      row = (int)text.alignment / 3;
    float x =
      column == 0 ? box.xMin
      : column == 1 ? box.center.x - width * .5f
      : box.xMax - width;
    float y =
      row == 0 ? box.yMax - height
      : row == 1 ? box.center.y - height * .5f
      : box.yMin;
    return new Rect(x, y, width, height);
  }
}
