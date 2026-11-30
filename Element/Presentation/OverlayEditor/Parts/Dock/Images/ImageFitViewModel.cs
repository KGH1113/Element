using System;
using Element.Configuration.Overlay;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Images;

/// <summary>An image's fit as an input method: three keys, each drawing the picture in a wide frame as that fit would.</summary>
internal sealed class ImageFitViewModel : ViewModel
{
  private readonly Action<OverlayImageFit> _pick;

  public ImageFitViewModel(Action<OverlayImageFit> pick)
  {
    _pick = pick;
    PickFit = Command(() => _pick(OverlayImageFit.Fit));
    PickFill = Command(() => _pick(OverlayImageFit.Fill));
    PickStretch = Command(() => _pick(OverlayImageFit.Stretch));
  }

  /// <summary>The fit it has.</summary>
  public readonly State<OverlayImageFit> Picked = new(OverlayImageFit.Fit);

  /// <summary>The picture the keys draw; null while it is being read.</summary>
  public readonly State<Texture> Picture = new(null);

  public Command PickFit { get; }

  public Command PickFill { get; }

  public Command PickStretch { get; }

  public void Show(OverlayImageFit fit, Texture picture)
  {
    Picked.Value = fit;
    Picture.Value = picture;
  }
}
