using System;
using System.Linq.Expressions;
using Element.Presentation.Ui.Theme;
using ElementUI;
using ElementUI.Ugui;
using UnityEngine;

namespace Element.Presentation.ElementNoteMod;

/// <summary>A thin rounded bar across the card, filled in the highlight color as far as the install got.</summary>
internal sealed class MoveProgressBar : NativeView
{
  private const float Height = 6;
  private readonly Expression<Func<float>> _fraction;

  public MoveProgressBar(Expression<Func<float>> fraction) => _fraction = fraction;

  protected override void Build(RectTransform rect)
  {
    RoundedRect track = RectPeer.Child(rect, "Track").gameObject.AddComponent<RoundedRect>();
    RectPeer.Stretch(track.rectTransform, 0, 0, 0, 0);
    track.Radius = Height / 2;
    track.color = new Color(1, 1, 1, .1f);
    track.raycastTarget = false;
    RoundedRect fill = RectPeer.Child(rect, "Fill").gameObject.AddComponent<RoundedRect>();
    RectTransform fillRect = fill.rectTransform;
    fillRect.anchorMin = Vector2.zero;
    fillRect.anchorMax = new Vector2(0, 1);
    fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
    fill.Radius = Height / 2;
    fill.color = UiPalette.Accent;
    fill.raycastTarget = false;
    Watch(
      _fraction,
      fraction =>
      {
        float shown = Mathf.Clamp01(fraction);
        fillRect.anchorMax = new Vector2(shown, 1);
        fill.enabled = shown > 0;
      }
    );
  }

  protected override Size PreferredSize(Proposal proposal) =>
    new(proposal.HasWidth && !float.IsInfinity(proposal.Width) ? proposal.Width : MoveView.Width, Height);
}
