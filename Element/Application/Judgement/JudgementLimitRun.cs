using System;
using Element.Configuration.Gameplay;
using Element.Domain.Judgement;

namespace Element.Application.Judgement;

/// <summary>
/// The judgment limit the play on screen is held to. A play keeps the limit it started with, so
/// the one saved with a TUFReplay run is the one it was played under; a change in the settings
/// waits for the next start. While TUFReplay replays or renders a run, that run's limit holds
/// instead of the player's: under another one its presses would pass or fail other tiles.
/// Main thread only.
/// </summary>
internal sealed class JudgementLimitRun
{
  private readonly Func<JudgementLimitOptions> _options;
  private JudgementLimitRule _replayed;

  /// <param name="options">The player's limit now; null when the game can't be held to one.</param>
  public JudgementLimitRun(Func<JudgementLimitOptions> options) => _options = options;

  /// <summary>The limit the player's own play started with.</summary>
  public JudgementLimitRule Played { get; private set; }

  public bool Replaying { get; private set; }

  /// <summary>The limit that holds now.</summary>
  public JudgementLimitRule Rule => Replaying ? _replayed : Played;

  /// <summary>A level starts, from its first tile or a checkpoint.</summary>
  public void Begin() => Played = JudgementLimitPolicy.RuleOf(_options());

  /// <summary>A replay begins. Until <see cref="ShowRecorded"/> says otherwise it has no limit.</summary>
  public void BeginReplay()
  {
    Replaying = true;
    _replayed = default;
  }

  /// <summary>The limit the replayed run was played under.</summary>
  public void ShowRecorded(JudgementLimitRule rule)
  {
    if (Replaying)
      _replayed = rule;
  }

  public void EndReplay()
  {
    Replaying = false;
    _replayed = default;
  }
}
