using Element.Domain.Layout;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Infrastructure.Game.Hud;

/// <summary>
/// The marks at the top right for what changes a play: No Fail, and the
/// key limiter's when it is turned off. They stand in one row and move together.
/// </summary>
internal sealed class NoFailPiece : HudPiece
{
  public NoFailPiece()
    : base(GameParts.NoFail) { }

  private static scrUIController Ui => scrUIController.instance != null ? scrUIController.instance : null;

  protected override RectTransform FindRoot()
  {
    scrUIController ui = Ui;
    return ui != null && ui.modifiersContainer != null ? ui.modifiersContainer : null;
  }

  // The game has the row in levels and the custom level menu only.
  protected override bool Shows(RectTransform root) => root.gameObject.activeSelf;

  protected override bool DrawnNow(RectTransform root) => Shown(Ui?.noFailImage) || Shown(Ui?.unlockKeyLimiterImage);

  protected override bool TryGetContent(RectTransform root, out Rect world)
  {
    scrUIController ui = Ui;
    world = default;
    if (ui == null || ui.noFailImage == null)
      return false;
    bool any = false;
    foreach (Image mark in new[] { ui.noFailImage, ui.unlockKeyLimiterImage })
    {
      if (!Shown(mark))
        continue;
      Rect rect = WorldRect(mark.rectTransform);
      world = any ? Union(world, rect) : rect;
      any = true;
    }
    // Neither shows: No Fail's place stands for the row.
    if (!any)
      world = WorldRect(ui.noFailImage.rectTransform);
    return true;
  }

  protected override Graphic CopySource(RectTransform root) => Ui?.noFailImage;

  // The copy is No Fail's mark alone, where it stands.
  protected override bool TryGetCopyArea(RectTransform root, out Rect world)
  {
    Image mark = Ui?.noFailImage;
    world = mark != null ? WorldRect(mark.rectTransform) : default;
    return mark != null;
  }

  private static bool Shown(Image mark) => mark != null && mark.gameObject.activeSelf;
}
