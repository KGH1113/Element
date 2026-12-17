using System;
using System.Linq.Expressions;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using ElementUI.Ugui;
using UnityEngine;

namespace Element.Presentation.ElementNoteMod;

/// <summary>A row's mark at its start: the row's own icon, a check when done, a cross where it stopped.</summary>
internal sealed class MoveStatusIcon : NativeView
{
  private const float Side = 20;
  private readonly Expression<Func<UiIconKind>> _icon;
  private readonly Expression<Func<MoveRowState>> _state;

  public MoveStatusIcon(Expression<Func<UiIconKind>> icon, Expression<Func<MoveRowState>> state)
  {
    _icon = icon;
    _state = state;
  }

  protected override void Build(RectTransform rect)
  {
    UiIcon icon = RectPeer.Child(rect, "Icon").gameObject.AddComponent<UiIcon>();
    RectPeer.Stretch(icon.rectTransform, 0, 0, 0, 0);
    icon.raycastTarget = false;
    Watch(
      _icon,
      kind =>
      {
        icon.Kind = kind;
        icon.SetVerticesDirty();
      }
    );
    Watch(_state, state => icon.color = ColorOf(state));
  }

  protected override Size PreferredSize(Proposal proposal) => new(Side, Side);

  private static Color ColorOf(MoveRowState state) =>
    state switch
    {
      MoveRowState.Active or MoveRowState.Done => MovePalette.Light,
      MoveRowState.Bad => UiPalette.Error,
      _ => UiPalette.Muted,
    };
}
