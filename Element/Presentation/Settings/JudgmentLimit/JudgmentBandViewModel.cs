using System;
using Element.Configuration.Gameplay;
using Element.Domain.Judgement;
using Element.Presentation.Ui.Declarative;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.Settings.JudgmentLimit;

/// <summary>One judgment on the meter of the judgment limit page: its name, its color, and whether it is limited.</summary>
internal sealed class JudgmentBandViewModel : ViewModel
{
  private readonly JudgementLimitOptions _options;
  private readonly Func<string> _name;

  public readonly HitMargin Judgment;
  public readonly Color Tint;

  /// <summary>Shakes the band when it can't be turned.</summary>
  public readonly RefusalShake Shake;

  public string Name => _name();

  public Computed<bool> Limited { get; }

  public JudgmentBandViewModel(JudgementLimitOptions options, HitMargin judgment, Func<string> name, Color tint)
  {
    _options = options;
    _name = name;
    Judgment = judgment;
    Tint = tint;
    Shake = Own(new RefusalShake());
    Limited = Computed(() => IsLimited);
  }

  // Reads only the saved limit; what changes it probes the page.
  [Pure]
  private bool IsLimited => JudgementLimitPolicy.IsLimited(_options, Judgment);
}
