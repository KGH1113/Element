using System;
using System.Linq.Expressions;
using Element.Domain.Judgement;
using ElementUI;
using ElementUI.Ugui;
using UnityEngine;

namespace Element.Presentation.Settings.Judgment;

/// <summary>The picture of a mark on its tile, faded while the mark is hidden in the game.</summary>
internal sealed class JudgmentMarkView : NativeView
{
  private const float Side = 18;
  private readonly JudgementMark _mark;
  private readonly Expression<Func<bool>> _hidden;

  public JudgmentMarkView(JudgementMark mark, Expression<Func<bool>> hidden)
  {
    _mark = mark;
    _hidden = hidden;
  }

  protected override void Build(RectTransform rect)
  {
    JudgmentMarkGraphic picture = RectPeer.Child(rect, "Mark").gameObject.AddComponent<JudgmentMarkGraphic>();
    RectPeer.Stretch(picture.rectTransform, 0, 0, 0, 0);
    picture.raycastTarget = false;
    Watch(_hidden, hidden => picture.Show(_mark, hidden));
  }

  protected override ElementUI.Size PreferredSize(Proposal proposal) => new(Side, Side);
}
