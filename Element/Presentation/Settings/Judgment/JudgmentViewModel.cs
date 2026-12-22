using System;
using System.Linq.Expressions;
using Element.Configuration.Gameplay;
using Element.Domain.Judgement;
using Element.Presentation.Localization;
using Element.Presentation.Settings.Window;
using ElementUI;
using UnityEngine;
using T = Element.Presentation.Localization.Strings.Gameplay;

namespace Element.Presentation.Settings.Judgment;

/// <summary>Tweaks → Judgment visuals: a tile for each judgment popup and each mark on the track, shown or hidden.</summary>
internal sealed class JudgmentViewModel : SettingsPageViewModel
{
  private static readonly Color PerfectTint = new(.7f, .9f, .35f),
    XPerfectTint = new(.5f, .9f, .4f),
    TooEarlyOrLateTint = new(1, .36f, .3f),
    EarlyOrLateTint = new(1, .6f, .4f),
    FailureTint = new(.85f, .5f, 1);

  /// <summary>The ten popups, then the two marks, in the order the tiles show them.</summary>
  public readonly JudgmentChoice[] Choices;

  /// <summary>
  /// True while ADOFAI's Competitive Mode ties its Hide Judgment Text to this
  /// page. It changes in the game's pause menu, so it is read when the window opens.
  /// </summary>
  public bool TextLinked;

  public Command ShowAll { get; }
  public Command HideAll { get; }

  public JudgmentViewModel(SettingsWindowViewModel window, SettingsPageViewModel parent)
    : base(window, parent, T.Judgment.Title)
  {
    ShowAll = Command(() => SetAll(false));
    HideAll = Command(() => SetAll(true));
    Choices = new[]
    {
      Choice(
        () => Strings.Judgments.NameById("early-perfect"),
        PerfectTint,
        () => Settings.Gameplay.Judgement.HideEarlyPerfect,
        hidden => Settings.Gameplay.Judgement.HideEarlyPerfect = hidden
      ),
      Choice(
        () => T.Judgment.PerfectPair,
        PerfectTint,
        () => Settings.Gameplay.Judgement.HidePerfect,
        hidden => Settings.Gameplay.Judgement.HidePerfect = hidden
      ),
      Choice(
        () => Strings.Judgments.NameById("pure-perfect"),
        XPerfectTint,
        () => Settings.Gameplay.Judgement.HideXPerfect,
        hidden => Settings.Gameplay.Judgement.HideXPerfect = hidden
      ),
      Choice(
        () => Strings.Judgments.NameById("late-perfect"),
        PerfectTint,
        () => Settings.Gameplay.Judgement.HideLatePerfect,
        hidden => Settings.Gameplay.Judgement.HideLatePerfect = hidden
      ),
      Choice(
        () => Strings.Judgments.NameById("too-early"),
        TooEarlyOrLateTint,
        () => Settings.Gameplay.Judgement.HideTooEarly,
        hidden => Settings.Gameplay.Judgement.HideTooEarly = hidden
      ),
      Choice(
        () => Strings.Judgments.NameById("very-early"),
        EarlyOrLateTint,
        () => Settings.Gameplay.Judgement.HideEarly,
        hidden => Settings.Gameplay.Judgement.HideEarly = hidden
      ),
      Choice(
        () => Strings.Judgments.NameById("very-late"),
        EarlyOrLateTint,
        () => Settings.Gameplay.Judgement.HideLate,
        hidden => Settings.Gameplay.Judgement.HideLate = hidden
      ),
      Choice(
        () => Strings.Judgments.NameById("too-late"),
        TooEarlyOrLateTint,
        () => Settings.Gameplay.Judgement.HideTooLate,
        hidden => Settings.Gameplay.Judgement.HideTooLate = hidden
      ),
      Choice(
        () => Strings.Judgments.NameById("miss"),
        FailureTint,
        () => Settings.Gameplay.Judgement.HideMiss,
        hidden => Settings.Gameplay.Judgement.HideMiss = hidden
      ),
      Choice(
        () => Strings.Judgments.NameById("overload"),
        FailureTint,
        () => Settings.Gameplay.Judgement.HideOverload,
        hidden => Settings.Gameplay.Judgement.HideOverload = hidden
      ),
      Choice(
        () => T.Judgment.TooEarlyMark,
        JudgementMark.TooEarly,
        () => Settings.Gameplay.Judgement.HideTooEarlyMark,
        hidden => Settings.Gameplay.Judgement.HideTooEarlyMark = hidden
      ),
      Choice(
        () => T.Judgment.DeathMark,
        JudgementMark.Death,
        () => Settings.Gameplay.Judgement.HideDeathMark,
        hidden => Settings.Gameplay.Judgement.HideDeathMark = hidden
      ),
    };
  }

  private JudgmentChoice Choice(Func<string> name, Color tint, Expression<Func<bool>> hidden, Action<bool> write) =>
    Choice(name, tint, null, hidden, write);

  private JudgmentChoice Choice(
    Func<string> name,
    JudgementMark mark,
    Expression<Func<bool>> hidden,
    Action<bool> write
  ) => Choice(name, default, mark, hidden, write);

  private JudgmentChoice Choice(
    Func<string> name,
    Color tint,
    JudgementMark? mark,
    Expression<Func<bool>> hidden,
    Action<bool> write
  )
  {
    Computed<bool> isHidden = Computed(hidden);
    return new JudgmentChoice(name, tint, mark, isHidden, Command(() => write(!isHidden.Value)));
  }

  private void SetAll(bool hidden)
  {
    JudgementVisualOptions j = Settings.Gameplay.Judgement;
    j.HidePerfect =
      j.HideXPerfect =
      j.HideEarlyPerfect =
      j.HideLatePerfect =
      j.HideTooEarly =
      j.HideEarly =
      j.HideLate =
      j.HideTooLate =
      j.HideMiss =
      j.HideOverload =
      j.HideTooEarlyMark =
      j.HideDeathMark =
        hidden;
  }

  public override void Opened() => ReadTextLink();

  public override void Shown() => ReadTextLink();

  private void ReadTextLink() => TextLinked = Window.Features.JudgementTextLinked?.Invoke() == true;
}
