using Element.Presentation.Ui.Input;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementUI;
using ElementUI.Ugui;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.Ui.ColorPicker
{

/// <summary>
/// The color square: saturation across, brightness up, in the picked hue,
/// with a ring at the color. Dragging on it picks there; the crosshair says so.
/// </summary>
internal sealed class ColorPlaneView : NativeView
{
  public const float Height = 156;

  private readonly ColorPickerViewModel _vm;
  private readonly float _height;
  private UiColorPlane _plane;
  private UiCapsuleGraphic _ring,
    _picked;

  /// <param name="height">How tall the square is drawn.</param>
  public ColorPlaneView(ColorPickerViewModel vm, float height = Height)
  {
    _vm = vm;
    _height = height;
  }

  protected override void Build(RectTransform rect)
  {
    RectTransform area = RectPeer.Child(rect, "Saturation and brightness");
    // A drawn stencil keeps the square's corners round without stretching a
    // sprite over it. The ring stays out of the stencil: in a corner it shows whole.
    RectTransform square = RectPeer.Child(area, "Color square");
    UiColorMask mask = square.gameObject.AddComponent<UiColorMask>();
    mask.color = Color.white;
    mask.raycastTarget = true;
    square.gameObject.AddComponent<Mask>().showMaskGraphic = true;
    _plane = area.gameObject.AddComponent<UiColorPlane>();
    _plane.navigation = new Navigation { mode = Navigation.Mode.None };
    _plane.transition = Selectable.Transition.None;
    _plane.targetGraphic = mask;
    UiCursor.Attach(area.gameObject, UiCursorKind.Crosshair);
    RectTransform gradient = RectPeer.Child(square, "HSV gradient");
    _plane.Gradient = gradient.gameObject.AddComponent<UiGradientGraphic>();
    _plane.Gradient.raycastTarget = false;
    // The ring takes its edge from the color it holds, over a hairline.
    RectTransform marker = Capsule(area, "Color position", 20, UiPalette.HandleHairline).rectTransform;
    marker.pivot = new Vector2(.5f, .5f);
    _plane.Marker = marker;
    _ring = Capsule(marker, "Color position ring", 18, Color.white);
    _ring.rectTransform.anchoredPosition = new Vector2(1, -1);
    _picked = Capsule(marker, "Selected color", 12, Color.white);
    _picked.rectTransform.anchoredPosition = new Vector2(4, -4);
    _plane.Changed = (saturation, value) =>
    {
      _vm.PickSaturationValue(saturation, value);
      NotifyEdited();
    };
    Watch(() => _vm.Hsv.Value, hsv => _plane.Set(hsv.x, hsv.y, hsv.z));
    Watch(
      () => _vm.Swatch.Value,
      color =>
      {
        _picked.color = color;
        _ring.color = UiPalette.HandleEdge(color);
      }
    );
  }

  private static UiCapsuleGraphic Capsule(Transform parent, string name, float size, Color color)
  {
    RectTransform rect = RectPeer.Child(parent, name);
    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
    rect.sizeDelta = new Vector2(size, size);
    UiCapsuleGraphic capsule = rect.gameObject.AddComponent<UiCapsuleGraphic>();
    capsule.color = color;
    capsule.raycastTarget = false;
    return capsule;
  }

  protected override Size PreferredSize(Proposal proposal) =>
    new(proposal.HasWidth && !float.IsInfinity(proposal.Width) ? proposal.Width : 256, _height);
}

}
