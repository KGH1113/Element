using System;
using System.Linq.Expressions;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using ElementUI.Ugui;
using UnityEngine;

namespace Element.Presentation.ElementNoteMod;

/// <summary>
/// The route GitHub → the internet → this computer as three round stops on a
/// line. The line fills with the highlight color as the package comes in,
/// its head moving along; where the install broke, a cross sits on the stop
/// or on the line and shakes once.
/// </summary>
internal sealed class MoveRouteView : NativeView
{
  public const float Height = 34;
  private const float Stop = 34,
    Inset = Stop / 2,
    Line = 2,
    Head = 8,
    Cross = 18,
    Badge = 16,
    Icon = 17;

  private readonly Expression<Func<MoveRoutePicture>> _picture;
  private readonly Expression<Func<float>> _pulse;
  private readonly Expression<Func<float>> _shake;
  private readonly RectTransform[] _stops = new RectTransform[3];
  private readonly RoundedRect[] _discs = new RoundedRect[3];
  private readonly UiIcon[] _icons = new UiIcon[3];
  private readonly RectTransform[] _badges = new RectTransform[3];
  private RectTransform _fill,
    _head,
    _cut;
  private RoundedRect _headDot;
  private MoveRoutePicture _shown;
  private float _pulseNow = 1,
    _shakeNow;

  public MoveRouteView(
    Expression<Func<MoveRoutePicture>> picture,
    Expression<Func<float>> pulse,
    Expression<Func<float>> shake
  )
  {
    _picture = picture;
    _pulse = pulse;
    _shake = shake;
  }

  protected override void Build(RectTransform rect)
  {
    RoundedRect track = Bar(rect, "Track", MovePalette.Track);
    Along(track.rectTransform, 0, 1);
    RoundedRect fill = Bar(rect, "Fill", UiPalette.Accent);
    _fill = fill.rectTransform;
    _headDot = Disc(rect, "Head", Head, MovePalette.Light);
    _head = _headDot.rectTransform;
    for (int stop = 0; stop < 3; stop++)
      BuildStop(rect, stop);
    _cut = Mark(rect, "Cut", Cross, 12);
    Watch(_picture, Show);
    Watch(
      _pulse,
      pulse =>
      {
        _pulseNow = pulse;
        Paint();
      }
    );
    Watch(
      _shake,
      shake =>
      {
        _shakeNow = shake;
        Place();
      }
    );
  }

  protected override Size PreferredSize(Proposal proposal) =>
    new(proposal.HasWidth && !float.IsInfinity(proposal.Width) ? proposal.Width : 342, Height);

  private void BuildStop(RectTransform rect, int stop)
  {
    RectTransform place = RectPeer.Child(rect, "Stop " + stop);
    place.sizeDelta = new Vector2(Stop, Stop);
    At(place, stop / 2f);
    _stops[stop] = place;
    RoundedRect disc = place.gameObject.AddComponent<RoundedRect>();
    disc.Radius = Stop / 2;
    disc.raycastTarget = false;
    _discs[stop] = disc;
    UiIcon icon = RectPeer.Child(place, "Icon").gameObject.AddComponent<UiIcon>();
    icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(.5f, .5f);
    icon.rectTransform.sizeDelta = new Vector2(Icon, Icon);
    icon.raycastTarget = false;
    _icons[stop] = icon;
    RectTransform badge = Mark(place, "Cross", Badge, 12);
    badge.anchorMin = badge.anchorMax = new Vector2(1, 1);
    badge.anchoredPosition = new Vector2(-2, -2);
    _badges[stop] = badge;
  }

  private void Show(MoveRoutePicture picture)
  {
    _shown = picture;
    float fill = Mathf.Clamp01(picture.Fill);
    // The fill runs from the first stop's middle to as far as the package came.
    _fill.anchorMin = new Vector2(0, .5f);
    _fill.anchorMax = new Vector2(fill, .5f);
    _fill.offsetMin = new Vector2(Inset, -Line / 2);
    _fill.offsetMax = new Vector2(Inset - Stop * fill, Line / 2);
    _fill.gameObject.SetActive(fill > 0);
    _head.gameObject.SetActive(picture.Head);
    At(_head, fill);
    _cut.gameObject.SetActive(!float.IsNaN(picture.Cut));
    for (int stop = 0; stop < 3; stop++)
    {
      UiIcon icon = _icons[stop];
      if (icon.Kind != picture.Icon(stop))
      {
        icon.Kind = picture.Icon(stop);
        icon.SetVerticesDirty();
      }
      _badges[stop].gameObject.SetActive(picture.State(stop) == MoveNodeState.Bad);
    }
    Place();
    Paint();
  }

  // Where the cross on the line sits, and the shake of whatever cross shows.
  private void Place()
  {
    if (!float.IsNaN(_shown.Cut))
    {
      At(_cut, Mathf.Clamp01(_shown.Cut));
      _cut.anchoredPosition += new Vector2(_shakeNow, 0);
    }
    for (int stop = 0; stop < 3; stop++)
      _stops[stop].anchoredPosition = new Vector2(
        Inset - Stop * (stop / 2f) + (_shown.State(stop) == MoveNodeState.Bad ? _shakeNow : 0),
        0
      );
  }

  // Each stop in its state's colors; what waits pulses.
  private void Paint()
  {
    Color light = MovePalette.Light;
    for (int stop = 0; stop < 3; stop++)
    {
      RoundedRect disc = _discs[stop];
      UiIcon icon = _icons[stop];
      switch (_shown.State(stop))
      {
        case MoveNodeState.Active:
          disc.color = MovePalette.Node;
          disc.SetStroke(Faded(light, _pulseNow), 1.5f);
          icon.color = Faded(light, _pulseNow);
          break;
        case MoveNodeState.Ok:
          disc.color = MovePalette.Node;
          disc.SetStroke(MovePalette.NodeRing, 1);
          icon.color = light;
          break;
        case MoveNodeState.Bad:
          disc.color = MovePalette.BadNode;
          disc.SetStroke(UiPalette.Error, 1.5f);
          icon.color = Faded(UiPalette.Error, Waits(stop) ? _pulseNow : 1);
          break;
        default:
          disc.color = MovePalette.Node;
          disc.SetStroke(MovePalette.NodeRing, 1);
          icon.color = UiPalette.Muted;
          break;
      }
    }
    _headDot.color = Faded(light, _shown.HeadWaits ? _pulseNow : 1);
  }

  // Only the network's stop waits: offline, the install goes on by itself once it is back.
  private bool Waits(int stop) => stop == MoveLook.Internet && _shown.InternetIcon == UiIconKind.WifiOff;

  private static Color Faded(Color color, float alpha)
  {
    color.a *= alpha;
    return color;
  }

  // A point on the line: from the first stop's middle (0) to the last one's (1).
  private static void At(RectTransform rect, float along)
  {
    rect.anchorMin = rect.anchorMax = new Vector2(along, .5f);
    rect.anchoredPosition = new Vector2(Inset - Stop * along, 0);
  }

  private static void Along(RectTransform rect, float from, float to)
  {
    rect.anchorMin = new Vector2(from, .5f);
    rect.anchorMax = new Vector2(to, .5f);
    rect.offsetMin = new Vector2(Inset - Stop * from, -Line / 2);
    rect.offsetMax = new Vector2(Inset - Stop * to, Line / 2);
  }

  private static RoundedRect Bar(RectTransform parent, string name, Color color)
  {
    RoundedRect bar = RectPeer.Child(parent, name).gameObject.AddComponent<RoundedRect>();
    bar.Radius = Line / 2;
    bar.color = color;
    bar.raycastTarget = false;
    return bar;
  }

  private static RoundedRect Disc(RectTransform parent, string name, float side, Color color)
  {
    RoundedRect disc = RectPeer.Child(parent, name).gameObject.AddComponent<RoundedRect>();
    disc.rectTransform.sizeDelta = new Vector2(side, side);
    disc.Radius = side / 2;
    disc.color = color;
    disc.raycastTarget = false;
    return disc;
  }

  // A round cross in the error color: where the install broke.
  private static RectTransform Mark(RectTransform parent, string name, float side, float cross)
  {
    RoundedRect disc = Disc(parent, name, side, UiPalette.Error);
    UiIcon icon = RectPeer.Child(disc.rectTransform, "X").gameObject.AddComponent<UiIcon>();
    icon.Kind = UiIconKind.Cross;
    icon.color = MovePalette.BadMark;
    icon.raycastTarget = false;
    icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(.5f, .5f);
    icon.rectTransform.sizeDelta = new Vector2(cross, cross);
    disc.gameObject.SetActive(false);
    return disc.rectTransform;
  }
}
