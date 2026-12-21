using Element.Domain.Layout;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Infrastructure.Game.Hud;

/// <summary>The hit error meter, bottom middle, while a level plays, when the game's settings show it.</summary>
internal sealed class ErrorMeterPiece : HudPiece
{
  public ErrorMeterPiece()
    : base(GameParts.ErrorMeter) { }

  private static scrHitErrorMeter Meter
  {
    get
    {
      scrController controller = scrController.instance;
      return controller != null && controller.errorMeter != null ? controller.errorMeter : null;
    }
  }

  // The meter's frame inside the meter's canvas: the game sets its size and place, the holder moves it.
  protected override RectTransform FindRoot() => Meter?.wrapperRectTransform;

  protected override bool Shows(RectTransform root) => Persistence.hitErrorMeterSize != ErrorMeterSize.Off;

  protected override bool DrawnNow(RectTransform root)
  {
    scrHitErrorMeter meter = Meter;
    return meter != null && meter.gameObject.activeInHierarchy;
  }

  protected override bool TryGetContent(RectTransform root, out Rect world)
  {
    Image scale = Scale(root);
    world = scale != null ? WorldRect(scale.rectTransform) : WorldRect(root);
    return true;
  }

  protected override Graphic CopySource(RectTransform root) => Scale(root);

  // The straight or the curved scale, whichever the game's settings show.
  private static Image Scale(RectTransform root)
  {
    scrHitErrorMeter meter = Meter;
    if (meter == null)
      return null;
    if (meter.curvedMeter != null && meter.curvedMeter.gameObject.activeSelf)
      return meter.curvedMeter;
    return meter.straightMeter;
  }
}
