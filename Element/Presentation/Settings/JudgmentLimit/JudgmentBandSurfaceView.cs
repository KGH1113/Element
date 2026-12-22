using ElementUI;
using ElementUI.Ugui;
using UnityEngine;
using UnityEngine.UI;
using Motion = ElementUI.Motion;

namespace Element.Presentation.Settings.JudgmentLimit;

/// <summary>What a band's words stand on: its color, and the pointer and keyboard that turn it.</summary>
internal sealed class JudgmentBandSurfaceView : NativeView
{
  /// <summary>How a band changes sides; its words follow with the same motion.</summary>
  public static readonly Motion Turning = Motion.EaseInOut(.16f);

  private readonly JudgmentLimitViewModel _page;
  private readonly JudgmentBandViewModel _vm;
  private readonly int _index;
  private readonly float _left,
    _right;
  private AnimatedColor _fill;
  private JudgmentBandInput _input;

  // As last shown: a press can turn a band and turn it back before the page is drawn again.
  private bool _limited;
  private bool _hovered;

  /// <param name="left">How round its left corners are; <paramref name="right"/> its right ones.</param>
  public JudgmentBandSurfaceView(JudgmentLimitViewModel page, int index, float left, float right)
  {
    _page = page;
    _vm = page.Bands[index];
    _index = index;
    _left = left;
    _right = right;
  }

  protected override void Build(RectTransform rect)
  {
    RectTransform area = RectPeer.Child(rect, "Band " + _vm.Judgment);
    RectPeer.Stretch(area, 0, 0, 0, 0);
    JudgmentBandGraphic band = area.gameObject.AddComponent<JudgmentBandGraphic>();
    band.raycastTarget = true;
    band.Round(_left, _right);
    _fill = new AnimatedColor(color => band.color = color);
    _input = area.gameObject.AddComponent<JudgmentBandInput>();
    _input.transition = Selectable.Transition.None;
    _input.targetGraphic = band;
    _input.interactable = IsEnabled;
    _input.Pressed = () => _page.Press(_index);
    _input.Entered = () => _page.Cross(_index);
    _input.Released = _page.Release;
    _input.Submitted = () =>
    {
      _page.Press(_index);
      _page.Release();
    };
    _input.Hovered = hovered =>
    {
      _hovered = hovered && _input.IsInteractable();
      Paint(null);
    };
    Watch(
      () => _vm.Limited.Value,
      limited =>
      {
        _limited = limited;
        Paint(UguiTheme.ReduceMotion ? null : Turning);
      }
    );
  }

  private void Paint(Motion? motion) => _fill.Set(JudgmentBandLook.Fill(_vm.Tint, _limited, _hovered), motion);

  protected override void EnabledChanged(bool enabled) => _input.interactable = enabled;

  protected override ElementUI.Size PreferredSize(Proposal proposal) =>
    new(
      proposal.HasWidth && !float.IsInfinity(proposal.Width) ? proposal.Width : 0,
      proposal.HasHeight && !float.IsInfinity(proposal.Height) ? proposal.Height : 0
    );

  protected override void Teardown() => _fill?.Dispose();
}
