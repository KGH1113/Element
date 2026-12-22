using Element.Domain.Overlay.Values;

namespace Element.Presentation.Overlay.Values;

/// <summary>
/// The judgment just made, by its word (<see cref="OverlayHitWords"/>), so a
/// condition can compare it.
/// </summary>
internal sealed class HitValues
{
  private readonly OverlayValues _values;

  public HitValues(OverlayValues values) => _values = values;

  public void Register(HitMargin hit)
  {
    string word = hit switch
    {
      HitMargin.FailOverload => OverlayHitWords.Overload,
      HitMargin.TooEarly => OverlayHitWords.TooEarly,
      HitMargin.VeryEarly => OverlayHitWords.VeryEarly,
      HitMargin.EarlyPerfect => OverlayHitWords.EarlyPerfect,
      HitMargin.PerfectMinus => OverlayHitWords.PerfectMinus,
      HitMargin.XPerfect or HitMargin.Auto => OverlayHitWords.XPerfect,
      HitMargin.PerfectPlus => OverlayHitWords.PerfectPlus,
      HitMargin.LatePerfect => OverlayHitWords.LatePerfect,
      HitMargin.VeryLate => OverlayHitWords.VeryLate,
      HitMargin.TooLate => OverlayHitWords.TooLate,
      HitMargin.FailMiss => OverlayHitWords.Miss,
      _ => null,
    };
    if (word != null)
      _values.Set(OverlayValueId.LastHit, word);
  }

  /// <summary>A level starts again: no judgment has been made yet.</summary>
  public void Clear() => _values.Clear(OverlayValueId.LastHit);
}
