using Element.Configuration.Gameplay;
using Element.Domain.Judgement;
using Element.Presentation.Localization;
using Element.Presentation.Settings.Window;
using ElementUI;
using UnityEngine;
using T = Element.Presentation.Localization.Strings.Gameplay;

namespace Element.Presentation.Settings.JudgmentLimit;

/// <summary>
/// Tweaks → Judgment limit: the judgments on a meter like the game's, each allowed or limited,
/// and what a limited one does. A press turns a band at once; held, it does the same to every
/// band it crosses.
/// </summary>
internal sealed class JudgmentLimitViewModel : SettingsPageViewModel
{
  // The game's meter colors, softened as on the judgment visuals page.
  private static readonly Color TooEarlyOrLateTint = new(1, .36f, .3f),
    VeryEarlyOrLateTint = new(1, .6f, .4f),
    EarlyOrLatePerfectTint = new(.89f, .88f, .353f),
    PerfectTint = new(.5f, .9f, .4f),
    XPerfectTint = new(.925f, .925f, .925f);

  private readonly JudgementLimitOptions _options;

  // While a press is held: what it does to the bands it crosses, and the last one it reached.
  private bool? _stroke;
  private int _reached;

  /// <summary>The nine judgments from the earliest to the latest.</summary>
  public readonly JudgmentBandViewModel[] Bands;

  /// <summary>What the picked action does.</summary>
  public Computed<string> ActionDetail { get; }

  public JudgmentLimitViewModel(SettingsWindowViewModel window, SettingsPageViewModel parent)
    : base(window, parent, T.JudgmentLimit.Title)
  {
    _options = Settings.Gameplay.JudgementLimit;
    Bands = new[]
    {
      Band(HitMargin.TooEarly, "too-early", TooEarlyOrLateTint),
      Band(HitMargin.VeryEarly, "very-early", VeryEarlyOrLateTint),
      Band(HitMargin.EarlyPerfect, "early-perfect", EarlyOrLatePerfectTint),
      Band(HitMargin.PerfectMinus, "perfect-early", PerfectTint),
      Band(HitMargin.XPerfect, "pure-perfect", XPerfectTint),
      Band(HitMargin.PerfectPlus, "perfect-late", PerfectTint),
      Band(HitMargin.LatePerfect, "late-perfect", EarlyOrLatePerfectTint),
      Band(HitMargin.VeryLate, "very-late", VeryEarlyOrLateTint),
      Band(HitMargin.TooLate, "too-late", TooEarlyOrLateTint),
    };
    ActionDetail = Computed(() =>
      Action == (int)JudgementLimitAction.Fail ? T.JudgmentLimit.FailDetail
      : Action == (int)JudgementLimitAction.Restart ? T.JudgmentLimit.RestartDetail
      : T.JudgmentLimit.IgnoreDetail
    );
  }

  /// <summary>What a limited judgment does, as the picker counts its choices.</summary>
  [Pure]
  public int Action
  {
    get => (int)_options.Action;
    set
    {
      _options.Action = (JudgementLimitAction)value;
      // The bands show it too: ignoring presses fixes the two ends.
      Runtime.Probe();
    }
  }

  /// <summary>The pointer went down on band <paramref name="index"/>: it turns, and so do the bands the press crosses.</summary>
  public void Press(int index)
  {
    _reached = index;
    bool limit = !Bands[index].Limited.Value;
    _stroke = Turn(index, limit) ? limit : null;
  }

  /// <summary>The held press reached band <paramref name="index"/>. A fast one can have skipped some on the way.</summary>
  public void Cross(int index)
  {
    if (_stroke is not bool limit)
      return;
    int step = index > _reached ? 1 : -1;
    while (_reached != index)
    {
      _reached += step;
      if (Turn(_reached, limit))
        continue;
      _stroke = null;
      return;
    }
  }

  public void Release() => _stroke = null;

  public override void Closed() => Release();

  private bool Turn(int index, bool limit)
  {
    JudgmentBandViewModel band = Bands[index];
    if (!JudgementLimitPolicy.TryLimit(_options, band.Judgment, limit))
    {
      band.Shake.Play(Settings.ReduceUiMotion);
      return false;
    }
    // A press on the meter is neither a binding nor a command: apply it, then show it.
    Window.Changed();
    Runtime.Probe();
    return true;
  }

  private JudgmentBandViewModel Band(HitMargin judgment, string id, Color tint) =>
    Own(new JudgmentBandViewModel(_options, judgment, () => Strings.Judgments.NameById(id), tint));
}
