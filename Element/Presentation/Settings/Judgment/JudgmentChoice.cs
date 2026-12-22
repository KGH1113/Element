using System;
using Element.Domain.Judgement;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.Settings.Judgment;

/// <summary>
/// One tile on the judgment page, for a judgment popup or a mark on the track: its
/// name, its color or picture, whether it is hidden, and the click that flips it.
/// </summary>
internal sealed class JudgmentChoice
{
  private readonly Func<string> _name;

  /// <summary>The popup's color. A mark is told by its picture instead.</summary>
  public readonly Color Tint;

  /// <summary>The mark this tile is for; null on a popup's tile.</summary>
  public readonly JudgementMark? Mark;
  public readonly Computed<bool> Hidden;
  public readonly Command Toggle;

  public string Name => _name();

  public JudgmentChoice(Func<string> name, Color tint, JudgementMark? mark, Computed<bool> hidden, Command toggle)
  {
    _name = name;
    Tint = tint;
    Mark = mark;
    Hidden = hidden;
    Toggle = toggle;
  }
}
